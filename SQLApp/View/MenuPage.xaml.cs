namespace SQLApp.View
{
    public partial class MenuPage : ContentPage
    {
        public MenuPage()
        {
            InitializeComponent();
        }

        private async void OnClientesClicked(object sender, EventArgs e) =>
            await Shell.Current.GoToAsync("clientes");

        private async void OnProdutosClicked(object sender, EventArgs e) =>
            await Shell.Current.GoToAsync("produtos");

        private async void OnCompraClicked(object sender, EventArgs e) =>
            await Shell.Current.GoToAsync("compra");
    }
}