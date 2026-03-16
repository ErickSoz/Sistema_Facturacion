using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Pages.Dev
{
    public class SeedAdminModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public SeedAdminModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public string ResultMessage { get; set; } = string.Empty;

        public async Task OnGet()
        {
            const string email = "ericksoza19@gmail.com";
            const string password = "123Root*";
            const string nombre = "Erick José Parajon Soza";
            const string telefono = "82256552";
            const string adminRole = "Administrador";

            if (!await _roleManager.RoleExistsAsync(adminRole))
                await _roleManager.CreateAsync(new IdentityRole(adminRole));

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    NombreCompleto = nombre,
                    PhoneNumber = telefono
                };
                var createRes = await _userManager.CreateAsync(user, password);
                if (!createRes.Succeeded)
                {
                    ResultMessage = $"Error creando usuario: {string.Join(", ", createRes.Errors.Select(e => e.Description))}";
                    return;
                }
            }
            else
            {
                // Reset password to provided value
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var resetRes = await _userManager.ResetPasswordAsync(user, token, password);
                if (!resetRes.Succeeded)
                {
                    ResultMessage = $"Error reseteando contraseña: {string.Join(", ", resetRes.Errors.Select(e => e.Description))}";
                    return;
                }
            }

            if (!await _userManager.IsInRoleAsync(user, adminRole))
            {
                await _userManager.AddToRoleAsync(user, adminRole);
            }

            ResultMessage = "Usuario admin creado/actualizado y rol asignado correctamente.";
        }
    }
}
