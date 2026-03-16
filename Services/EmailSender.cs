using Microsoft.AspNetCore.Identity.UI.Services;
using System.Threading.Tasks;

namespace Sistema_Facturacion.Services
{
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // Lógica para enviar correo (puede dejarse vacía para desarrollo)
            return Task.CompletedTask;
        }
    }
}
