using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using SQLite;
using SQLApp.Model;

namespace SQLApp.ModelView
{
    public class CItemCompraService
    {
        // Controlar o acesso ao banco de dados SQLite
        private SQLiteAsyncConnection _db;

        // Tarefa que termina quando o banco estiver pronto
        private readonly Task _init;

        public ObservableCollection<CItemCompra> ItensFiltrados { get; private set; } = new();

        // Construtor
        public CItemCompraService()
        {
            _init = InitAsync();
        }

        // Inicializa a conexão com o banco de dados SQLite
        private async Task InitAsync()
        {
            // Mesmo arquivo usado pelos outros serviços
            const string DatabaseFilename = "pessoas.db3";

            const SQLiteOpenFlags Flags =
                SQLiteOpenFlags.ReadWrite |
                SQLiteOpenFlags.Create |
                SQLiteOpenFlags.SharedCache;

            string DatabasePath = Path.Combine(FileSystem.AppDataDirectory,
                 DatabaseFilename);

            _db = new SQLiteAsyncConnection(DatabasePath, Flags);

            await _db.CreateTableAsync<CItemCompra>();
        }

        // Valida o item antes de acessar o banco de dados
        private static void Validar(CItemCompra item)
        {
            if (item.CodigoCompra <= 0)
                throw new ArgumentException("Compra é obrigatória.");
            if (item.CodigoProduto <= 0)
                throw new ArgumentException("Produto é obrigatório.");
            if (item.Quantidade <= 0)
                throw new ArgumentException("Quantidade deve ser maior que zero.");
        }

        // Recalcula o ValorTotal da compra somando os itens dela
        private static void RecalcularTotal(SQLiteConnection conn, int codigoCompra)
        {
            var compra = conn.Find<CCompra>(codigoCompra);
            if (compra == null)
                throw new InvalidOperationException("Compra não encontrada.");

            compra.ValorTotal = conn.Table<CItemCompra>()
                                    .Where(i => i.CodigoCompra == codigoCompra)
                                    .ToList()
                                    .Sum(i => i.ValorParcial);

            conn.Update(compra);
        }

        // Método para inserir um item na compra, descontando o estoque
        public async Task<int> InsertItem(CItemCompra item)
        {
            Validar(item);
            await _init;

            await _db.RunInTransactionAsync(conn =>
            {
                var produto = conn.Find<CProduto>(item.CodigoProduto);
                if (produto == null)
                    throw new InvalidOperationException("Produto não encontrado.");

                if (produto.QtdEstoque < item.Quantidade)
                    throw new InvalidOperationException(
                        $"Estoque insuficiente para {produto.NomeProduto}.");

                item.ValorParcial = produto.Preco * item.Quantidade;
                produto.QtdEstoque -= item.Quantidade;
                conn.Update(produto);

                conn.Insert(item);
                RecalcularTotal(conn, item.CodigoCompra);
            });

            return item.CodigoItem;
        }

        // Método para atualizar um item: devolve o estoque antigo e aplica o novo
        public async Task<int> UpdateItem(CItemCompra item)
        {
            Validar(item);
            await _init;

            int linhas = 0;

            await _db.RunInTransactionAsync(conn =>
            {
                var antigo = conn.Find<CItemCompra>(item.CodigoItem);
                if (antigo == null)
                    throw new InvalidOperationException("Item não encontrado.");

                var produtoAntigo = conn.Find<CProduto>(antigo.CodigoProduto);
                if (produtoAntigo != null)
                {
                    produtoAntigo.QtdEstoque += antigo.Quantidade;
                    conn.Update(produtoAntigo);
                }

                var produto = conn.Find<CProduto>(item.CodigoProduto);
                if (produto == null)
                    throw new InvalidOperationException("Produto não encontrado.");

                if (produto.QtdEstoque < item.Quantidade)
                    throw new InvalidOperationException(
                        $"Estoque insuficiente para {produto.NomeProduto}.");

                item.ValorParcial = produto.Preco * item.Quantidade;
                produto.QtdEstoque -= item.Quantidade;
                conn.Update(produto);

                linhas = conn.Update(item);
                RecalcularTotal(conn, item.CodigoCompra);
            });

            return linhas;
        }

        // Método para excluir um item, devolvendo o estoque
        public async Task<int> DeleteItem(CItemCompra item)
        {
            await _init;

            int linhas = 0;

            await _db.RunInTransactionAsync(conn =>
            {
                var produto = conn.Find<CProduto>(item.CodigoProduto);
                if (produto != null)
                {
                    produto.QtdEstoque += item.Quantidade;
                    conn.Update(produto);
                }

                linhas = conn.Delete(item);
                RecalcularTotal(conn, item.CodigoCompra);
            });

            return linhas;
        }

        // Método para obter todos os itens de uma compra
        public async Task<List<CItemCompra>> GetItensDaCompra(int codigoCompra)
        {
            await _init;
            return await _db.Table<CItemCompra>()
                            .Where(i => i.CodigoCompra == codigoCompra)
                            .ToListAsync();
        }
    }
}