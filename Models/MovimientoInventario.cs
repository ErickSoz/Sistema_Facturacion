namespace Sistema_Facturacion.Models
{
    public class MovimientoInventario
    {
        public int Id { get; set; }
        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;
        public int Cantidad { get; set; }
        public string Tipo { get; set; } = "Entrada"; // Entrada/Salida/Ajuste
        public string? Observacion { get; set; }
    }
}
