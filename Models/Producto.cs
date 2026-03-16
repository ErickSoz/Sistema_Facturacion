using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sistema_Facturacion.Models
{
    public class Producto
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;

        [Range(0, 999999)]
        public int Stock { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "9999999999")]
        public decimal PrecioCompra { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(typeof(decimal), "0.01", "9999999999")]
        public decimal PrecioVenta { get; set; }

        public int CategoriaId { get; set; }
        public Categoria? Categoria { get; set; }

        public int MarcaId { get; set; }
        public Marca? Marca { get; set; }

        public bool Activo { get; set; } = true;

        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}
