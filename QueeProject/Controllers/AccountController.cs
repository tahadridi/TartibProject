using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QueeProject.Models.Entities;
using QueeProject.Models.ViewModels;
using QueeProject.Services;

namespace QueeProject.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditService _auditService;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            IAuditService auditService)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _auditService = auditService;
        }

        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _signInManager.PasswordSignInAsync(
                model.Email, model.Password, model.RememberMe, false);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                await _auditService.LogAsync(
                    "Connexion", "User",
                    $"Connexion de '{user?.FullName ?? model.Email}' ({user?.Role})",
                    severity: AuditSeverity.Info);

                if (user?.Role == UserRole.Admin)
                    return RedirectToAction("Dashboard", "Admin");
                else
                    return RedirectToAction("Dashboard", "Agent");
            }

            await _auditService.LogAsync(
                "Échec de connexion", "User",
                $"Tentative de connexion échouée pour '{model.Email}'",
                severity: AuditSeverity.Warning);

            ModelState.AddModelError("", "Email ou mot de passe incorrect.");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            var user = await _userManager.GetUserAsync(User);
            await _auditService.LogAsync(
                "Déconnexion", "User",
                $"Déconnexion de '{user?.FullName ?? "Inconnu"}'",
                severity: AuditSeverity.Info);

            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied() => View();
    }
}