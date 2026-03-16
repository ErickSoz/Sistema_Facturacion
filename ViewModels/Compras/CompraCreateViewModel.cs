using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Sistema_Facturacion.ViewModels.Compras
{
    public class CompraItemVM
    {
        [Required]
        public int ProductoId { get; set; }
        [Range(1, 999999)]
        public int Cantidad { get; set; } = 1;
        [Range(typeof(decimal), "0.01", "9999999999")]
        public decimal PrecioUnitario { get; set; }
    }

    public class CompraCreateViewModel
    {
        [Required]
        public int ProveedorId { get; set; }
        public SelectList? Proveedores { get; set; }
        public SelectList? Productos { get; set; }
        public List<CompraItemVM> Items { get; set; } = new();
    }
}
