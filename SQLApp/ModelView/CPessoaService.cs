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
    public class CPessoaService
    {
        // Controlar o acesso ao banco de dados SQLite
        private SQLiteAsyncConnection _db;

        // Tarefa que termina quando o banco estiver pronto
        private readonly Task _init;

        public ObservableCollection<CPessoa> PessoasFiltradas { get; private set; } = new();

        // Construtor
        public CPessoaService()
        {
            _init = InitAsync();
        }

        // Inicializa a conexão com o banco de dados SQLite
        private async Task InitAsync()
        {
            // Definir o nome do arquivo do banco de dados SQLite
            const string DatabaseFilename = "pessoas.db3";

            // Define Flags para o SQLite
            const SQLiteOpenFlags Flags =
                // Abre o banco de dados para leitura e escrita
                SQLite.SQLiteOpenFlags.ReadWrite |
                // Cria o banco de dados se ele não existir
                SQLite.SQLiteOpenFlags.Create |
                // Permite acesso compartilhado ao banco de dados
                SQLite.SQLiteOpenFlags.SharedCache;

            // Cria a conexão com o banco de dados SQLite no ANDROID
            string DatabasePath = Path.Combine(FileSystem.AppDataDirectory,
                 DatabaseFilename);

            // Cria a conexão com o banco de dados SQLite
            _db = new SQLiteAsyncConnection(DatabasePath, Flags);

            // Cria a(s) tabela(s) no banco de dados SQLite
            await _db.CreateTableAsync<CPessoa>();
            await _db.CreateTableAsync<CProduto>();
            await _db.CreateTableAsync<CCompra>();
            await _db.CreateTableAsync<CItemCompra>();
        }

        // Valida os dados da pessoa antes de acessar o banco de dados
        private static void Validar(CPessoa p)
        {
            if (string.IsNullOrWhiteSpace(p.Nome))
                throw new ArgumentException("Nome é obrigatório.");
            if (p.Nome.Length > 50)
                throw new ArgumentException("Nome deve ter no máximo 50 caracteres.");
            if (p.RG <= 0)
                throw new ArgumentException("RG inválido.");
            if (string.IsNullOrWhiteSpace(p.Telefone) || p.Telefone.Length > 14)
                throw new ArgumentException("Telefone é obrigatório (até 14 caracteres).");
            if (!string.IsNullOrWhiteSpace(p.Email) && !p.Email.Contains('@'))
                throw new ArgumentException("E-mail inválido.");
        }

        // Método para inserir uma pessoa no banco de dados SQLite
        public async Task<int> InsertPessoa(CPessoa p)
        {
            Validar(p);
            await _init;
            return await _db.InsertAsync(p);
        }

        // Método para atualizar uma pessoa no banco de dados SQLite
        public async Task<int> UpdatePessoa(CPessoa p)
        {
            Validar(p);
            await _init;
            return await _db.UpdateAsync(p);
        }

        // Método para excluir uma pessoa do banco de dados SQLite
        public async Task<int> DeletePessoa(CPessoa p)
        {
            await _init;
            return await _db.DeleteAsync(p);
        }

        // Método para obter todas as pessoas do banco de dados SQLite
        public async Task<List<CPessoa>> GetPessoas()
        {
            await _init;
            return await _db.Table<CPessoa>().ToListAsync();
        }

        // Método para consultar pessoas no banco de dados SQLite
        // com base em um filtro (ID)
        public async Task<List<CPessoa>> ConsultarID(string query)
        {
            await _init;
            return await _db.QueryAsync<CPessoa>(
                "SELECT * FROM Cliente WHERE CodigoCliente LIKE ?", $"%{query}%");
        }

        // Método para consultar pessoas por Nome no banco de dados SQLite
        // Usando no componente SearchBar do .NET MAUI
        public async Task<List<CPessoa>> ConsultarNome(string query)
        {
            await _init;
            return await _db.QueryAsync<CPessoa>(
                "SELECT * FROM Cliente WHERE Nome LIKE ?", $"%{query}%");
        }

        // Ordena a lista de pessoas por nome e atualiza PessoasFiltradas
        public async Task OrdenarPorNome(bool crescente = true)
        {
            var lista = await GetPessoas();

            // Ordena a lista de pessoas por nome, em ordem crescente ou decrescente
            var ordenadas = crescente
                ? lista.OrderBy(p => p.Nome).ToList()
                : lista.OrderByDescending(p => p.Nome).ToList();

            // Atualiza a lista de pessoas filtradas
            PessoasFiltradas = new ObservableCollection<CPessoa>(ordenadas);
        }
    }
}