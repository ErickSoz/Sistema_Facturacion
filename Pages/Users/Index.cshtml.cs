using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Pages.Users
{
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public IndexModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public record UserListItem(string Id, string? NombreCompleto, string? Email, string Roles);
        public List<UserListItem> Users { get; set; } = new();

        public async Task OnGet()
        {
            var users = await _userManager.Users.ToListAsync();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                Users.Add(new UserListItem(user.Id, user.NombreCompleto, user.Email, string.Join(", ", roles)));
            }
        }

        public async Task<IActionResult> OnPostDelete(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["StatusMessage"] = "Id inválido.";
                return RedirectToPage();
            }
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["StatusMessage"] = "Usuario no encontrado.";
                return RedirectToPage();
            }
            var result = await _userManager.DeleteAsync(user);
            TempData["StatusMessage"] = result.Succeeded ? "Usuario eliminado." : string.Join("; ", result.Errors.Select(e => e.Description));
            return RedirectToPage();
        }
    }
}
