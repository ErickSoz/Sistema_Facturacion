namespace Sistema_Facturacion.ViewModels.Reportes
{
    public class UtilidadProductoRow
    {
        public int ProductoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal Ventas { get; set; }
        public decimal Costo { get; set; }
        public decimal Utilidad => Ventas - Costo;
        public decimal Margen => Ventas > 0 ? decimal.Round(Utilidad / Ventas * 100m, 2) : 0m;
    }

    public class UtilidadProductosViewModel
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }

        public List<UtilidadProductoRow> Rows { get; set; } = new();
        public decimal TotalVentas => Rows.Sum(r => r.Ventas);
        public decimal TotalCosto => Rows.Sum(r => r.Costo);
        public decimal TotalUtilidad => TotalVentas - TotalCosto;
        public decimal MargenGlobal => TotalVentas > 0 ? decimal.Round(TotalUtilidad / TotalVentas * 100m, 2) : 0m;

        public List<string> Labels { get; set; } = new();
        public List<decimal> Utilidades { get; set; } = new();
    }
}
