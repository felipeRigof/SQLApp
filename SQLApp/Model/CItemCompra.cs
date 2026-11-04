using SQLite;
using SQLiteNetExtensions.Attributes;

namespace SQLApp.Model
{
    [Table("ItemCompra")]
    public class CItemCompra
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoItem { get; set; }

        [ForeignKey(typeof(CProduto))]
        public int CodigoProduto { get; set; }

        [ForeignKey(typeof(CCompra))]
        public int CodigoCompra { get; set; }

        public int Quantidade { get; set; }

        public decimal ValorParcial { get; set; }

        [ManyToOne(CascadeOperations = CascadeOperation.CascadeRead)]
        public CProduto? Produto { get; set; }

        [ManyToOne]
        public CCompra? Compra { get; set; }
    }
}