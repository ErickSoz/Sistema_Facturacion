using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Pages.Users
{
    public class CreateModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        public CreateModel(UserManager<ApplicationUser> userManager) => _userManager = userManager;

        [BindProperty, Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
        [BindProperty, Required, StringLength(200)]
        public string NombreCompleto { get; set; } = string.Empty;
        [BindProperty, Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
        [BindProperty, Required, DataType(DataType.Password), Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;

        public void OnGet() { }

        public async Task<IActionResult> OnPost()
        {
            if (!ModelState.IsValid) return Page();
            var user = new ApplicationUser { UserName = Email, Email = Email, NombreCompleto = NombreCompleto, EmailConfirmed = true };
            var result = await _userManager.CreateAsync(user, Password);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return Page();
            }
            return RedirectToPage("Index");
        }
    }
}
