using Microsoft.AspNetCore.Identity;

namespace Sistema_Facturacion.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Propiedad personalizada para mostrar un nombre amigable
        public string? NombreCompleto { get; set; }
    }
}
