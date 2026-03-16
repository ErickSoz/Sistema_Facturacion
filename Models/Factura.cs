using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Sistema_Facturacion.Models
{
    public enum FacturaEstado
    {
        Borrador = 0,
        Emitida = 1,
        Anulada = 2
    }

    public class Factura
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        // Código legible de la factura (opcional para filas antiguas). Único.
        [MaxLength(32)]
        public string? Codigo { get; set; }

        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        // Subtotal antes de impuestos / descuentos
        [Column(TypeName = "decimal(18,2)")]
        public decimal Subtotal { get; set; }

        // Impuesto aplicado
        [Column(TypeName = "decimal(18,2)")]
        public decimal Impuesto { get; set; }

        // Descuento aplicado (valor)
        [Column(TypeName = "decimal(18,2)")]
        public decimal Descuento { get; set; }

        // Total final (Subtotal + Impuesto - Descuento)
        [Column(TypeName = "decimal(18,2)")]
        public decimal Total { get; set; }

        public FacturaEstado Estado { get; set; } = FacturaEstado.Emitida;

        public List<FacturaDetalle> Detalles { get; set; } = new();

        // Concurrencia optimista
        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}
