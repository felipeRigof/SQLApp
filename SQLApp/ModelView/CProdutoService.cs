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
    public class CProdutoService
    {
        // Controlar o acesso ao banco de dados SQLite
        private SQLiteAsyncConnection _db;

        // Tarefa que termina quando o banco estiver pronto
        private readonly Task _init;

        public ObservableCollection<CProduto> ProdutosFiltrados { get; private set; } = new();

        // Construtor
        public CProdutoService()
        {
            _init = InitAsync();
        }

        // Inicializa a conexão com o banco de dados SQLite
        private async Task InitAsync()
        {
            // Mesmo arquivo usado pelo CPessoaService
            const string DatabaseFilename = "pessoas.db3";

            const SQLiteOpenFlags Flags =
                SQLiteOpenFlags.ReadWrite |
                SQLiteOpenFlags.Create |
                SQLiteOpenFlags.SharedCache;

            string DatabasePath = Path.Combine(FileSystem.AppDataDirectory,
                 DatabaseFilename);

            _db = new SQLiteAsyncConnection(DatabasePath, Flags);

            await _db.CreateTableAsync<CProduto>();
        }

        // Valida os dados do produto antes de acessar o banco de dados
        private static void Validar(CProduto p)
        {
            if (string.IsNullOrWhiteSpace(p.NomeProduto))
                throw new ArgumentException("Nome do produto é obrigatório.");
            if (p.NomeProduto.Length > 50)
                throw new ArgumentException("Nome do produto deve ter no máximo 50 caracteres.");
            if (string.IsNullOrWhiteSpace(p.Tipo) || p.Tipo.Length > 50)
                throw new ArgumentException("Tipo é obrigatório (até 50 caracteres).");
            if (p.Preco <= 0)
                throw new ArgumentException("Preço deve ser maior que zero.");
            if (p.QtdEstoque < 0)
                throw new ArgumentException("Estoque não pode ser negativo.");
        }

        // Método para inserir um produto no banco de dados SQLite
        public async Task<int> InsertProduto(CProduto p)
        {
            Validar(p);
            await _init;
            return await _db.InsertAsync(p);
        }

        // Método para atualizar um produto no banco de dados SQLite
        public async Task<int> UpdateProduto(CProduto p)
        {
            Validar(p);
            await _init;
            return await _db.UpdateAsync(p);
        }

        // Método para excluir um produto do banco de dados SQLite
        public async Task<int> DeleteProduto(CProduto p)
        {
            await _init;
            return await _db.DeleteAsync(p);
        }

        // Método para obter todos os produtos do banco de dados SQLite
        public async Task<List<CProduto>> GetProdutos()
        {
            await _init;
            return await _db.Table<CProduto>().ToListAsync();
        }

        // Método para consultar produtos por Nome no banco de dados SQLite
        // Usando no componente SearchBar do .NET MAUI
        public async Task<List<CProduto>> ConsultarNome(string query)
        {
            await _init;
            return await _db.QueryAsync<CProduto>(
                "SELECT * FROM Produto WHERE NomeProduto LIKE ?", $"%{query}%");
        }

        // Ordena a lista de produtos por nome e atualiza ProdutosFiltrados
        public async Task OrdenarPorNome(bool crescente = true)
        {
            var lista = await GetProdutos();

            var ordenados = crescente
                ? lista.OrderBy(p => p.NomeProduto).ToList()
                : lista.OrderByDescending(p => p.NomeProduto).ToList();

            ProdutosFiltrados = new ObservableCollection<CProduto>(ordenados);
        }
    }
}