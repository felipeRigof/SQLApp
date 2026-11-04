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
    public class CCompraService
    {
        // Controlar o acesso ao banco de dados SQLite
        private SQLiteAsyncConnection _db;

        // Tarefa que termina quando o banco estiver pronto
        private readonly Task _init;

        public ObservableCollection<CCompra> ComprasFiltradas { get; private set; } = new();

        // Construtor
        public CCompraService()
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

            await _db.CreateTableAsync<CCompra>();
            await _db.CreateTableAsync<CItemCompra>();
        }

        // Valida a compra antes de acessar o banco de dados
        private static void Validar(CCompra c)
        {
            if (c.CodigoCliente <= 0)
                throw new ArgumentException("Cliente é obrigatório.");
            if (c.Itens == null || c.Itens.Count == 0)
                throw new ArgumentException("A compra precisa ter pelo menos um item.");
            if (c.Itens.Any(i => i.Quantidade <= 0))
                throw new ArgumentException("Quantidade deve ser maior que zero.");
        }

        // Calcula os itens com preço e estoque lidos do banco, dentro da transação
        private static void AplicarItens(SQLiteConnection conn, CCompra compra)
        {
            decimal total = 0;

            foreach (var item in compra.Itens)
            {
                var produto = conn.Find<CProduto>(item.CodigoProduto);

                if (produto == null)
                    throw new InvalidOperationException("Produto não encontrado.");

                if (produto.QtdEstoque < item.Quantidade)
                    throw new InvalidOperationException(
                        $"Estoque insuficiente para {produto.NomeProduto}.");

                item.ValorParcial = produto.Preco * item.Quantidade;
                total += item.ValorParcial;

                produto.QtdEstoque -= item.Quantidade;
                conn.Update(produto);
            }

            compra.ValorTotal = total;
        }

        // Método para registrar uma compra com seus itens e descontar o estoque
        public async Task<int> InsertCompra(CCompra compra)
        {
            Validar(compra);
            await _init;

            await _db.RunInTransactionAsync(conn =>
            {
                compra.DataCompra = DateTime.Now;
                AplicarItens(conn, compra);
                conn.Insert(compra);

                foreach (var item in compra.Itens)
                {
                    item.CodigoCompra = compra.CodigoCompra;
                    conn.Insert(item);
                }
            });

            return compra.CodigoCompra;
        }

        // Método para atualizar uma compra: devolve o estoque dos itens antigos e aplica os novos
        public async Task<int> UpdateCompra(CCompra compra)
        {
            Validar(compra);
            await _init;

            int linhas = 0;

            await _db.RunInTransactionAsync(conn =>
            {
                var antigos = conn.Table<CItemCompra>()
                                  .Where(i => i.CodigoCompra == compra.CodigoCompra)
                                  .ToList();

                foreach (var antigo in antigos)
                {
                    var produto = conn.Find<CProduto>(antigo.CodigoProduto);
                    if (produto != null)
                    {
                        produto.QtdEstoque += antigo.Quantidade;
                        conn.Update(produto);
                    }
                    conn.Delete(antigo);
                }

                AplicarItens(conn, compra);

                foreach (var item in compra.Itens)
                {
                    item.CodigoCompra = compra.CodigoCompra;
                    conn.Insert(item);
                }

                linhas = conn.Update(compra);
            });

            return linhas;
        }

        // Método para obter todas as compras do banco de dados SQLite
        public async Task<List<CCompra>> GetCompras()
        {
            await _init;
            return await _db.Table<CCompra>().ToListAsync();
        }

        // Método para excluir uma compra e seus itens, devolvendo o estoque
        public async Task<int> DeleteCompra(CCompra compra)
        {
            await _init;

            int linhas = 0;

            await _db.RunInTransactionAsync(conn =>
            {
                var itens = conn.Table<CItemCompra>()
                                .Where(i => i.CodigoCompra == compra.CodigoCompra)
                                .ToList();

                foreach (var item in itens)
                {
                    var produto = conn.Find<CProduto>(item.CodigoProduto);
                    if (produto != null)
                    {
                        produto.QtdEstoque += item.Quantidade;
                        conn.Update(produto);
                    }
                    conn.Delete(item);
                }

                linhas = conn.Delete(compra);
            });

            return linhas;
        }
    }
}