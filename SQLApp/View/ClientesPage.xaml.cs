using SQLApp.Model;
using SQLApp.ModelView;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SQLApp.View
{
    public partial class ClientesPage : ContentPage
    {
        // Serviço de acesso ao banco de dados
        private readonly CPessoaService _servico = new();

        // Cliente selecionado na lista
        private CPessoa _selecionado;

        public ClientesPage()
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
                ? await _servico.GetPessoas()
                : await _servico.ConsultarNome(filtro);

            lvClientes.ItemsSource = lista;
        }

        // Copia os dados da tela para o objeto
        private CPessoa LerCampos(CPessoa p)
        {
            p.Nome = txNome.Text ?? string.Empty;
            p.Telefone = txTelefone.Text ?? string.Empty;
            p.Email = txEmail.Text ?? string.Empty;

            // Texto inválido vira 0, que a validação do serviço rejeita
            p.RG = int.TryParse(txRG.Text, out int rg) ? rg : 0;

            return p;
        }

        // Preenche a tela com os dados do cliente selecionado
        private void PreencherCampos(CPessoa p)
        {
            txCodigo.Text = p.CodigoCliente.ToString();
            txNome.Text = p.Nome;
            txRG.Text = p.RG.ToString();
            txTelefone.Text = p.Telefone;
            txEmail.Text = p.Email;
        }

        private void LimparCampos()
        {
            txCodigo.Text = string.Empty;
            txNome.Text = string.Empty;
            txRG.Text = string.Empty;
            txTelefone.Text = string.Empty;
            txEmail.Text = string.Empty;

            _selecionado = null;
            lvClientes.SelectedItem = null;
        }

        private async void btIncluir_Clicked(object sender, EventArgs e)
        {
            try
            {
                await _servico.InsertPessoa(LerCampos(new CPessoa()));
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
                await DisplayAlert("Atenção", "Selecione um cliente na lista.", "OK");
                return;
            }

            try
            {
                await _servico.UpdatePessoa(LerCampos(_selecionado));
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
                await DisplayAlert("Atenção", "Selecione um cliente na lista.", "OK");
                return;
            }

            bool confirmar = await DisplayAlert("Excluir",
                $"Excluir o cliente {_selecionado.Nome}?", "Sim", "Não");

            if (!confirmar)
                return;

            await _servico.DeletePessoa(_selecionado);
            LimparCampos();
            await CarregarAsync(sbBusca.Text);
        }

        private void btLimpar_Clicked(object sender, EventArgs e) => LimparCampos();

        private async void sbBusca_TextChanged(object sender, TextChangedEventArgs e) =>
            await CarregarAsync(e.NewTextValue);

        private void lvClientes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selecionado = e.CurrentSelection.FirstOrDefault() as CPessoa;

            if (_selecionado != null)
                PreencherCampos(_selecionado);
        }
    }
}