using System.ComponentModel.DataAnnotations.Schema;

namespace Sistema_Facturacion.Models
{
    public class Compra
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        public int ProveedorId { get; set; }
        public Proveedor? Proveedor { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Total { get; set; }

        public List<CompraDetalle> Detalles { get; set; } = new();
    }
}
