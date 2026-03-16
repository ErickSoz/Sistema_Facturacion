using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Sistema_Facturacion.ViewModels
{
    public class FacturaItemVM
    {
        [Required]
        public int ProductoId { get; set; }
        [Range(1, 99999)]
        public int Cantidad { get; set; } = 1;
    }

    public class ProductOptionVM
    {
        public int Id { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public decimal PrecioVenta { get; set; }
    }

    public class FacturaCreateViewModel
    {
        // Opción 1: cliente existente
        public int? ClienteId { get; set; }

        // Opción 2: nuevo cliente en la venta (walk-in)
        public bool NuevoCliente { get; set; } = true;
        [StringLength(200)]
        public string? NuevoClienteNombre { get; set; }
        [StringLength(100)]
        public string? NuevoClienteTelefono { get; set; }
        [EmailAddress, StringLength(200)]
        public string? NuevoClienteEmail { get; set; }

        // Iniciar sin productos; el usuario agregará filas dinámicamente
        public List<FacturaItemVM> Items { get; set; } = new();

        public SelectList? Clientes { get; set; }
        public SelectList? Productos { get; set; }

        // Para generar opciones con precio en la vista
        public List<ProductOptionVM> ProductosOptions { get; set; } = new();

        // Fecha eliminada; siempre se usará DateTime.UtcNow al crear.
    }
}
