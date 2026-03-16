using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Sistema_Facturacion.Pages.Roles
{
    public class CreateModel : PageModel
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public CreateModel(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        public IActionResult OnGet()
        {
            return Page();
        }

        [BindProperty]
        public IdentityRole Role { get; set; } = new();

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var roleExists = await _roleManager.RoleExistsAsync(Role.Name!);
            if (roleExists)
            {
                ModelState.AddModelError(string.Empty, "Role already exists.");
                return Page();
            }

            await _roleManager.CreateAsync(new IdentityRole(Role.Name));

            return RedirectToPage("./Index");
        }
    }
}
