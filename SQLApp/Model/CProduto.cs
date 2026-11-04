using System.Collections.Generic;
using SQLite;
using SQLiteNetExtensions.Attributes;

namespace SQLApp.Model
{
    [Table("Produto")]
    public class CProduto
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoProduto { get; set; }

        public string NomeProduto { get; set; } = string.Empty;

        public string Tipo { get; set; } = string.Empty;

        public decimal Preco { get; set; }

        public int QtdEstoque { get; set; }

        [OneToMany]
        public List<CItemCompra> Itens { get; set; } = new();
    }
}