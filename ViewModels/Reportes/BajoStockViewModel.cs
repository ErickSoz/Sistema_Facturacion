using Microsoft.AspNetCore.Mvc.Rendering;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.ViewModels.Reportes
{
    public class BajoStockRow
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public int Stock { get; set; }
        public decimal PrecioVenta { get; set; }
    }

    public class BajoStockViewModel
    {
        public int Umbral { get; set; } = 5;
        public int? CategoriaId { get; set; }
        public int? MarcaId { get; set; }

        public SelectList? Categorias { get; set; }
        public SelectList? Marcas { get; set; }

        public List<BajoStockRow> Rows { get; set; } = new();

        public int TotalProductos => Rows.Count;
    }
}
