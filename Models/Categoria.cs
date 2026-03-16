using System.ComponentModel.DataAnnotations;

namespace Sistema_Facturacion.Models
{
    public class Categoria
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;
    }
}
