namespace SQLApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute("clientes", typeof(View.ClientesPage));
            Routing.RegisterRoute("produtos", typeof(View.ProdutosPage));
            Routing.RegisterRoute("compra", typeof(View.CompraPage));
        }
    }
}