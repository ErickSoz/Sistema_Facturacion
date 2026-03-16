using Microsoft.AspNetCore.Mvc.Rendering;

namespace Sistema_Facturacion.ViewModels.Reportes
{
    public class VentasRow
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }

    public class VentasViewModel
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public int? ClienteId { get; set; }

        public SelectList? Clientes { get; set; }

        public List<VentasRow> Rows { get; set; } = new();

        public decimal TotalVentas { get; set; }
        public int CantFacturas { get; set; }
        public decimal TicketPromedio => CantFacturas > 0 ? Math.Round(TotalVentas / CantFacturas, 2) : 0m;

        public List<string> Labels { get; set; } = new();
        public List<decimal> Data { get; set; } = new();
    }
}
