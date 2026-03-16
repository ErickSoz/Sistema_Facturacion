using System.ComponentModel.DataAnnotations;

namespace Sistema_Facturacion.Models
{
    public class Proveedor
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Contacto { get; set; }

        [StringLength(100)]
        public string? Telefono { get; set; }

        [StringLength(200)]
        [EmailAddress]
        public string? Email { get; set; }

        public bool Activo { get; set; } = true;
    }
}
