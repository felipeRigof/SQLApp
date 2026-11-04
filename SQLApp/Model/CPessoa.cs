using System;
using System.Collections.Generic;
using SQLite;
using SQLiteNetExtensions.Attributes;

namespace SQLApp.Model
{
    [Table("Cliente")]
    public class CPessoa
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoCliente{ get; set; }

        public string Nome { get; set; } = string.Empty;

        public int RG { get; set; }

        public string Telefone { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;


        [OneToMany(CascadeOperations = CascadeOperation.CascadeRead)]
        public List<CCompra> Compras { get; set; } = new();
    }
}