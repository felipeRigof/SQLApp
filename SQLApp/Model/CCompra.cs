using System;
using System.Collections.Generic;
using SQLite;
using SQLiteNetExtensions.Attributes;

namespace SQLApp.Model
{
    [Table("Compra")]
    public class CCompra
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoCompra { get; set; }

        public DateTime DataCompra { get; set; }

        public decimal ValorTotal { get; set; }

        [ForeignKey(typeof(CPessoa))]
        public int CodigoCliente { get; set; }

        [ManyToOne(CascadeOperations = CascadeOperation.CascadeRead)]
        public CPessoa? Cliente { get; set; }

        [OneToMany(CascadeOperations = CascadeOperation.All)]
        public List<CItemCompra> Itens { get; set; } = new();
    }
}