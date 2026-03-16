using System.ComponentModel.DataAnnotations;

namespace Sistema_Facturacion.ViewModels.Reportes
{
    public class TopProductoRow
    {
        public int ProductoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal Importe { get; set; }
    }

    public class TopProductosViewModel
    {
        [DataType(DataType.Date)]
        public DateTime? Desde { get; set; }
        [DataType(DataType.Date)]
        public DateTime? Hasta { get; set; }
        [Range(1, 1000)]
        public int TopN { get; set; } = 10;

        public List<TopProductoRow> Rows { get; set; } = new();

        public List<string> Labels { get; set; } = new();
        public List<int> Cantidades { get; set; } = new();
    }
}
