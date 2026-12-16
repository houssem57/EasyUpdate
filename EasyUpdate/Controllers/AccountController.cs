using System.Text;
using EasyUpdate.Data;
using EasyUpdate.Data.Entities; 
using EasyUpdate.Services;
using EasyUpdate.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace EasyUpdate.Controllers
{
    public class AccountController(
        SignInManager<Users> signInManager,
        UserManager<Users> userManager,
        PasswordResetMailer mailer,
        IConfiguration config,
        IWebHostEnvironment environment,
        ILogger<AccountController> logger) : Controller
    {
        private readonly SignInManager<Users> signInManager = signInManager;
        private readonly UserManager<Users> userManager = userManager;

        public IActionResult Login()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (!(await signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, false)).Succeeded)
                {
                    ModelState.AddModelError("", "Invalid Login Attempt");
                    return View(model);
                }
                else
                {
                    return RedirectToAction("Index", "Home");
                }
            }
            return View(model);
        }
        public IActionResult Register()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                Users user = new()
                {
                    FullName = model.Name,
                    Email = model.Email,
                    UserName = model.Email,
                };
                IdentityResult result = await userManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    return RedirectToAction("Login", "Account");
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError("", error.Description);
                    }
                    return View(model);
                }

            }
            return View(model);


        }
        public IActionResult VerifyEmail()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyEmail(VerifyEmailModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await userManager.FindByEmailAsync(model.Email);
            if (user != null)
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);
                var link = ResetLink(user.Id, token);
                if (link != null)
                    mailer.SendInBackground(user.Email!, user.FullName, link);
            }

            // Same answer either way, so this page can't be used to find out who has an account
            return RedirectToAction(nameof(ResetLinkSent));
        }

        public IActionResult ResetLinkSent()
        {
            return View();
        }

        // Opened from the emailed link
        public IActionResult ChangePassword(string? userId, string? token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
                return RedirectToAction(nameof(VerifyEmail));

            return View(new ChangePasswordViewModel { UserId = userId, Token = token });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await userManager.FindByIdAsync(model.UserId ?? "");
            var token = DecodeToken(model.Token);

            if (user != null && token != null)
            {
                var result = await userManager.ResetPasswordAsync(user, token, model.NewPassword!);
                if (result.Succeeded)
                {
                    TempData["Message"] = "Your password was changed. Log in with the new one.";
                    return RedirectToAction(nameof(Login));
                }

                // A valid link with a password that breaks the rules: say which rule
                if (!result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)))
                {
                    foreach (var error in result.Errors)
                        ModelState.AddModelError("", error.Description);
                    return View(model);
                }
            }

            ModelState.AddModelError("", "This link is invalid or has expired. Request a new one.");
            return View(model);
        }

        // The address must come from configuration: the request's Host header can be forged,
        // which would email the user a link that hands their token to someone else's site.
        private string? ResetLink(string userId, string token)
        {
            var path = Url.Action(nameof(ChangePassword), "Account",
                new { userId, token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)) })!;

            if (Uri.TryCreate(config["App:PublicUrl"], UriKind.Absolute, out var publicUrl))
                return publicUrl.GetLeftPart(UriPartial.Authority) + path;

            if (environment.IsDevelopment())
                return $"{Request.Scheme}://{Request.Host}{path}";

            logger.LogError("Password reset email not sent: set App:PublicUrl to the address people use to open EasyUpdate.");
            return null;
        }

        private static string? DecodeToken(string? token)
        {
            try
            {
                return token == null ? null : Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }
    }
}
