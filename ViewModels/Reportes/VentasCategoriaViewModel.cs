namespace Sistema_Facturacion.ViewModels.Reportes
{
    public class VentasCategoriaRow
    {
        public int CategoriaId { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal Importe { get; set; }
    }

    public class VentasCategoriaViewModel
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }

        public List<VentasCategoriaRow> Rows { get; set; } = new();
        public decimal Total => Rows.Sum(r => r.Importe);

        public List<string> Labels { get; set; } = new();
        public List<decimal> Data { get; set; } = new();
    }
}
