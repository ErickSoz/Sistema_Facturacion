using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Pages.Users
{
    public class EditRolesModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public EditRolesModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [BindProperty]
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;

        public record RoleItem(string Name, bool IsAssigned);
        public List<RoleItem> AllRoles { get; set; } = new();

        public async Task<IActionResult> OnGet(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            UserId = user.Id;
            UserEmail = user.Email ?? string.Empty;

            var roles = _roleManager.Roles.Select(r => r.Name!).ToList();
            var userRoles = await _userManager.GetRolesAsync(user);

            AllRoles = roles.Select(r => new RoleItem(r, userRoles.Contains(r))).ToList();
            return Page();
        }

        [BindProperty]
        public List<string> SelectedRoles { get; set; } = new();

        public async Task<IActionResult> OnPost()
        {
            var user = await _userManager.FindByIdAsync(UserId);
            if (user == null) return NotFound();

            var currentRoles = await _userManager.GetRolesAsync(user);
            var toAdd = SelectedRoles.Except(currentRoles);
            var toRemove = currentRoles.Except(SelectedRoles);

            if (toAdd.Any())
                await _userManager.AddToRolesAsync(user, toAdd);
            if (toRemove.Any())
                await _userManager.RemoveFromRolesAsync(user, toRemove);

            return RedirectToPage("Index");
        }
    }
}
