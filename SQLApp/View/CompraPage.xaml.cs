using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

using SQLApp.Model;
using SQLApp.ModelView;

namespace SQLApp.View
{
    public partial class CompraPage : ContentPage
    {
        // Serviços de acesso ao banco de dados
        private readonly CCompraService _servicoCompra = new();
        private readonly CItemCompraService _servicoItem = new();
        private readonly CPessoaService _servicoCliente = new();
        private readonly CProdutoService _servicoProduto = new();

        // Listas carregadas do banco para os pickers
        private List<CPessoa> _clientes = new();
        private List<CProduto> _produtos = new();

        // Itens da compra que está sendo montada na tela
        private readonly ObservableCollection<CItemCompra> _itens = new();

        // Compra e item selecionados nas listas
        private CCompra _compraSelecionada;
        private CItemCompra _itemSelecionado;

        public CompraPage()
        {
            InitializeComponent();
            lvItens.ItemsSource = _itens;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CarregarAsync();
        }

        // Carrega clientes, produtos e compras do banco de dados
        private async Task CarregarAsync()
        {
            _clientes = await _servicoCliente.GetPessoas();
            _produtos = await _servicoProduto.GetProdutos();

            pkCliente.ItemsSource = _clientes;
            pkProduto.ItemsSource = _produtos;
            lvCompras.ItemsSource = await _servicoCompra.GetCompras();
        }

        // Mostra a soma dos itens da tela antes de salvar
        private void AtualizarTotal()
        {
            lbTotal.Text = $"Total: {_itens.Sum(i => i.ValorParcial):C2}";
        }

        // Monta a compra com itens novos, sem CodigoItem, para evitar chave duplicada
        private CCompra MontarCompra()
        {
            return new CCompra
            {
                CodigoCliente = (pkCliente.SelectedItem as CPessoa)?.CodigoCliente ?? 0,
                Itens = _itens.Select(i => new CItemCompra
                {
                    CodigoProduto = i.CodigoProduto,
                    Quantidade = i.Quantidade
                }).ToList()
            };
        }

        private void LimparCampos()
        {
            txCodigo.Text = string.Empty;
            pkCliente.SelectedItem = null;
            pkProduto.SelectedItem = null;
            txQuantidade.Text = string.Empty;

            _itens.Clear();
            _compraSelecionada = null;
            _itemSelecionado = null;
            lvCompras.SelectedItem = null;
            lvItens.SelectedItem = null;

            AtualizarTotal();
        }

        // Adiciona um item à compra que está sendo montada
        private async void btAdicionarItem_Clicked(object sender, EventArgs e)
        {
            if (pkProduto.SelectedItem is not CProduto produto)
            {
                await DisplayAlert("Atenção", "Selecione um produto.", "OK");
                return;
            }

            if (!int.TryParse(txQuantidade.Text, out int qtd) || qtd <= 0)
            {
                await DisplayAlert("Atenção", "Quantidade deve ser maior que zero.", "OK");
                return;
            }

            // Valor mostrado na tela; o serviço recalcula ao salvar
            _itens.Add(new CItemCompra
            {
                CodigoProduto = produto.CodigoProduto,
                Quantidade = qtd,
                ValorParcial = produto.Preco * qtd
            });

            txQuantidade.Text = string.Empty;
            AtualizarTotal();
        }

        // Remove o item selecionado da lista da tela
        private async void btRemoverItem_Clicked(object sender, EventArgs e)
        {
            if (_itemSelecionado == null)
            {
                await DisplayAlert("Atenção", "Selecione um item na lista.", "OK");
                return;
            }

            _itens.Remove(_itemSelecionado);
            _itemSelecionado = null;
            lvItens.SelectedItem = null;
            AtualizarTotal();
        }

        private void lvItens_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _itemSelecionado = e.CurrentSelection.FirstOrDefault() as CItemCompra;
        }

        // Registra uma nova compra com seus itens
        private async void btIncluir_Clicked(object sender, EventArgs e)
        {
            try
            {
                var compra = MontarCompra();
                await _servicoCompra.InsertCompra(compra);

                await DisplayAlert("Sucesso", $"Compra {compra.CodigoCompra} registrada.", "OK");
                LimparCampos();
                await CarregarAsync();
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                await DisplayAlert("Atenção", ex.Message, "OK");
            }
        }

        // Altera a compra selecionada, substituindo os itens
        private async void btAlterar_Clicked(object sender, EventArgs e)
        {
            if (_compraSelecionada == null)
            {
                await DisplayAlert("Atenção", "Selecione uma compra na lista.", "OK");
                return;
            }

            try
            {
                var compra = MontarCompra();
                compra.CodigoCompra = _compraSelecionada.CodigoCompra;
                compra.DataCompra = _compraSelecionada.DataCompra;

                await _servicoCompra.UpdateCompra(compra);

                LimparCampos();
                await CarregarAsync();
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                await DisplayAlert("Atenção", ex.Message, "OK");
            }
        }

        // Exclui a compra selecionada e devolve o estoque
        private async void btExcluir_Clicked(object sender, EventArgs e)
        {
            if (_compraSelecionada == null)
            {
                await DisplayAlert("Atenção", "Selecione uma compra na lista.", "OK");
                return;
            }

            bool confirmar = await DisplayAlert("Excluir",
                $"Excluir a compra {_compraSelecionada.CodigoCompra}? O estoque será devolvido.",
                "Sim", "Não");

            if (!confirmar)
                return;

            await _servicoCompra.DeleteCompra(_compraSelecionada);
            LimparCampos();
            await CarregarAsync();
        }

        private void btLimpar_Clicked(object sender, EventArgs e) => LimparCampos();

        // Carrega a compra selecionada na tela para alteração
        private async void lvCompras_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _compraSelecionada = e.CurrentSelection.FirstOrDefault() as CCompra;

            if (_compraSelecionada == null)
                return;

            txCodigo.Text = _compraSelecionada.CodigoCompra.ToString();
            pkCliente.SelectedItem = _clientes.FirstOrDefault(
                c => c.CodigoCliente == _compraSelecionada.CodigoCliente);

            var itens = await _servicoItem.GetItensDaCompra(_compraSelecionada.CodigoCompra);

            _itens.Clear();
            foreach (var item in itens)
                _itens.Add(item);

            AtualizarTotal();
        }
    }
}