namespace Sistema_Facturacion.ViewModels.Facturas
{
    public class FacturaListItemViewModel
    {
        public int Id { get; set; }
        public string? Codigo { get; set; }
        public DateTime Fecha { get; set; }
        public string? Cliente { get; set; }
        public decimal Total { get; set; }
        public int Items { get; set; }
        public Models.FacturaEstado Estado { get; set; }
    }
}
