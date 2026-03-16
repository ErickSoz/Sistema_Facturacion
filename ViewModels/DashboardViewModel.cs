namespace Sistema_Facturacion.ViewModels
{
    public class DashboardViewModel
    {
        // KPIs
        public int TotalProductos { get; set; }
        public int StockTotal { get; set; }
        public int TotalClientes { get; set; }
        public int FacturasEsteMes { get; set; }
        public decimal VentasEsteMes { get; set; }
        public int ProductosBajoStock { get; set; }

        // KPIs del día
        public int FacturasHoy { get; set; }
        public decimal VentasHoy { get; set; }
        public decimal TicketPromedioHoy { get; set; }

        // Comparativos (mes vs mes anterior)
        public int FacturasMesAnterior { get; set; }
        public decimal VentasMesAnterior { get; set; }
        public decimal VarVentasMesPct { get; set; }
        public decimal VarFacturasMesPct { get; set; }

        // Comparativos (hoy vs ayer)
        public int FacturasAyer { get; set; }
        public decimal VentasAyer { get; set; }
        public decimal VarVentasHoyPct { get; set; }

        // Charts
        public List<string> VentasMesLabels { get; set; } = new();
        public List<decimal> VentasMesData { get; set; } = new();

        public List<string> StockCatLabels { get; set; } = new();
        public List<int> StockCatData { get; set; } = new();

        // Top productos del mes (por cantidad)
        public List<string> TopProdLabels { get; set; } = new();
        public List<int> TopProdData { get; set; } = new();

        // Listas rápidas
        public List<RecentFacturaVM> FacturasRecientes { get; set; } = new();
        public List<LowStockVM> BajoStockLista { get; set; } = new();
    }

    public class RecentFacturaVM
    {
        public int Id { get; set; }
        public string? Codigo { get; set; }
        public DateTime Fecha { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }

    public class LowStockVM
    {
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public int Stock { get; set; }
    }
}
