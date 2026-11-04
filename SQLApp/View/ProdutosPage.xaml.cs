using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

using SQLApp.Model;
using SQLApp.ModelView;

namespace SQLApp.View
{
    public partial class ProdutosPage : ContentPage
    {
        // Serviço de acesso ao banco de dados
        private readonly CProdutoService _servico = new();

        // Produto selecionado na lista
        private CProduto _selecionado;

        public ProdutosPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CarregarAsync();
        }

        // Carrega a lista, aplicando o filtro de nome se houver
        private async Task CarregarAsync(string filtro = "")
        {
            var lista = string.IsNullOrWhiteSpace(filtro)
                ? await _servico.GetProdutos()
                : await _servico.ConsultarNome(filtro);

            lvProdutos.ItemsSource = lista;
        }

        // Copia os dados da tela para o objeto
        private CProduto LerCampos(CProduto p)
        {
            p.NomeProduto = txNome.Text ?? string.Empty;
            p.Tipo = txTipo.Text ?? string.Empty;

            // Texto inválido vira 0, que a validação do serviço rejeita
            p.Preco = decimal.TryParse(txPreco.Text, NumberStyles.Any,
                                       new CultureInfo("pt-BR"), out decimal preco)
                ? preco : 0;

            p.QtdEstoque = int.TryParse(txQtdEstoque.Text, out int qtd) ? qtd : -1;

            return p;
        }

        // Preenche a tela com os dados do produto selecionado
        private void PreencherCampos(CProduto p)
        {
            txCodigo.Text = p.CodigoProduto.ToString();
            txNome.Text = p.NomeProduto;
            txTipo.Text = p.Tipo;
            txPreco.Text = p.Preco.ToString("N2", new CultureInfo("pt-BR"));
            txQtdEstoque.Text = p.QtdEstoque.ToString();
        }

        private void LimparCampos()
        {
            txCodigo.Text = string.Empty;
            txNome.Text = string.Empty;
            txTipo.Text = string.Empty;
            txPreco.Text = string.Empty;
            txQtdEstoque.Text = string.Empty;

            _selecionado = null;
            lvProdutos.SelectedItem = null;
        }

        private async void btIncluir_Clicked(object sender, EventArgs e)
        {
            try
            {
                await _servico.InsertProduto(LerCampos(new CProduto()));
                LimparCampos();
                await CarregarAsync(sbBusca.Text);
            }
            catch (ArgumentException ex)
            {
                await DisplayAlert("Atenção", ex.Message, "OK");
            }
        }

        private async void btAlterar_Clicked(object sender, EventArgs e)
        {
            if (_selecionado == null)
            {
                await DisplayAlert("Atenção", "Selecione um produto na lista.", "OK");
                return;
            }

            try
            {
                await _servico.UpdateProduto(LerCampos(_selecionado));
                LimparCampos();
                await CarregarAsync(sbBusca.Text);
            }
            catch (ArgumentException ex)
            {
                await DisplayAlert("Atenção", ex.Message, "OK");
            }
        }

        private async void btExcluir_Clicked(object sender, EventArgs e)
        {
            if (_selecionado == null)
            {
                await DisplayAlert("Atenção", "Selecione um produto na lista.", "OK");
                return;
            }

            bool confirmar = await DisplayAlert("Excluir",
                $"Excluir o produto {_selecionado.NomeProduto}?", "Sim", "Não");

            if (!confirmar)
                return;

            await _servico.DeleteProduto(_selecionado);
            LimparCampos();
            await CarregarAsync(sbBusca.Text);
        }

        private void btLimpar_Clicked(object sender, EventArgs e) => LimparCampos();

        private async void sbBusca_TextChanged(object sender, TextChangedEventArgs e) =>
            await CarregarAsync(e.NewTextValue);

        private void lvProdutos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selecionado = e.CurrentSelection.FirstOrDefault() as CProduto;

            if (_selecionado != null)
                PreencherCampos(_selecionado);
        }
    }
}