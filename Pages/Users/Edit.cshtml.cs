using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Sistema_Facturacion.Models;

namespace Sistema_Facturacion.Pages.Users
{
    public class EditModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        public EditModel(UserManager<ApplicationUser> userManager) => _userManager = userManager;

        [BindProperty]
        public string UserId { get; set; } = string.Empty;
        [BindProperty, Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
        [BindProperty, Required, StringLength(200)]
        public string NombreCompleto { get; set; } = string.Empty;
        [BindProperty, DataType(DataType.Password)]
        public string? Password { get; set; }
        [BindProperty, DataType(DataType.Password), Compare(nameof(Password))]
        public string? ConfirmPassword { get; set; }

        public async Task<IActionResult> OnGet(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            UserId = user.Id;
            Email = user.Email ?? string.Empty;
            NombreCompleto = user.NombreCompleto ?? string.Empty;
            return Page();
        }

        public async Task<IActionResult> OnPost()
        {
            if (!ModelState.IsValid) return Page();
            var user = await _userManager.FindByIdAsync(UserId);
            if (user == null) return NotFound();

            user.Email = Email;
            user.UserName = Email;
            user.NombreCompleto = NombreCompleto;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var e in updateResult.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return Page();
            }

            if (!string.IsNullOrWhiteSpace(Password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var passResult = await _userManager.ResetPasswordAsync(user, token, Password);
                if (!passResult.Succeeded)
                {
                    foreach (var e in passResult.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    return Page();
                }
            }

            TempData["StatusMessage"] = "Usuario actualizado.";
            return RedirectToPage("Index");
        }
    }
}
