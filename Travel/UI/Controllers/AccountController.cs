using Domain.Entities;
using Domain.Services.UIServices.AccountService;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QRCoder; // Requires NuGet Package: QRCoder
using System.Drawing;
using System.Drawing.Imaging;
using UI.Models; // Ensure this matches your ViewModel namespace

namespace UI.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountService _accountService;
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;

        public AccountController(
            IAccountService accountService,
            UserManager<User> userManager,
            SignInManager<User> signInManager)
        {
            _accountService = accountService;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // ============================================================
        // 1. REGISTER
        // ============================================================
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // 1. Create the user using your service
            if (await _accountService.RegisterUserAsync(model))
            {
                // 2. Retrieve the user object so we can sign them in
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user != null)
                {
                    // 3. Auto-Login the user immediately
                    await _signInManager.SignInAsync(user, isPersistent: false);

                    // 4. Redirect STRAIGHT to the QR Code Setup page
                    return RedirectToAction("EnableAuthenticator");
                }
            }

            ModelState.AddModelError("", "Registration failed");
            return View(model);
        }

        // ============================================================
        // 2. LOGIN (With Forced 2FA Check)
        // ============================================================
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid login attempt.");
                return View(model);
            }

            // Attempt to sign in
            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {

                if (!user.TwoFactorEnabled)
                {
                    
                    return RedirectToAction("EnableAuthenticator");
                }

                // If 2FA is already enabled, go to Home
                return RedirectToAction("Index", "Home");
            }

            // If the user HAS 2FA enabled, PasswordSignInAsync fails with RequiresTwoFactor = true
            if (result.RequiresTwoFactor)
            {
                return RedirectToAction("LoginWith2fa", new { RememberMe = model.RememberMe });
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", "Account is locked out.");
                return View(model);
            }

            ModelState.AddModelError("", "Invalid login attempt.");
            return View(model);
        }

        // ============================================================
        // 3. LOGIN WITH 2FA (Enter Code)
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> LoginWith2fa(bool rememberMe, string? returnUrl = null)
        {
            // Ensure the user has passed the password check
            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var model = new LoginWith2faViewModel
            {
                RememberMe = rememberMe,
                ReturnUrl = returnUrl
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> LoginWith2fa(LoginWith2faViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            // Clean the code (remove spaces/dashes)
            var authenticatorCode = model.TwoFactorCode.Replace(" ", string.Empty).Replace("-", string.Empty);

            var result = await _signInManager.TwoFactorAuthenticatorSignInAsync(authenticatorCode, model.RememberMe, model.RememberMachine);

            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Invalid authenticator code.");
            return View(model);
        }

        // ============================================================
        // 4. ENABLE AUTHENTICATOR (Setup QR Code)
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> EnableAuthenticator()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            // Load data for the view (QR Code image and Manual Key)
            await LoadSharedKeyAndQrCodeUriAsync(user);

            return View(new EnableAuthenticatorViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> EnableAuthenticator(EnableAuthenticatorViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            if (!ModelState.IsValid)
            {
                await LoadSharedKeyAndQrCodeUriAsync(user);
                return View(model);
            }

            // Verify the code entered by the user matches the key
            var verificationCode = model.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
            var is2faTokenValid = await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, verificationCode);

            if (!is2faTokenValid)
            {
                ModelState.AddModelError("Code", "Verification code is invalid.");
                await LoadSharedKeyAndQrCodeUriAsync(user);
                return View(model);
            }

            // Success: Enable 2FA on the user account
            await _userManager.SetTwoFactorEnabledAsync(user, true);

            TempData["StatusMessage"] = "Your authenticator app has been verified.";

            // Now that setup is complete, send them Home
            return RedirectToAction("Index", "Home");
        }

        // ============================================================
        // 5. HELPER METHODS
        // ============================================================
        private async Task LoadSharedKeyAndQrCodeUriAsync(User user)
        {
            // Load the key
            var unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
            if (string.IsNullOrEmpty(unformattedKey))
            {
                await _userManager.ResetAuthenticatorKeyAsync(user);
                unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
            }

            var email = await _userManager.GetEmailAsync(user);

            // Format Key for display
            ViewBag.SharedKey = FormatKey(unformattedKey);

            // Generate URI for QR Code
            var authenticatorUri = string.Format(
                "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6",
                "TravelHubJO", // App Name
                email,
                unformattedKey);

            // Render QR Code to Bitmap -> Base64
            using (var qrGenerator = new QRCodeGenerator())
            using (var qrCodeData = qrGenerator.CreateQrCode(authenticatorUri, QRCodeGenerator.ECCLevel.Q))
            using (var qrCode = new PngByteQRCode(qrCodeData))
            {
                var qrCodeImage = qrCode.GetGraphic(20);
                string base64Image = Convert.ToBase64String(qrCodeImage);
                ViewBag.QrCodeImage = $"data:image/png;base64,{base64Image}";
            }
        }

        private string FormatKey(string unformattedKey)
        {
            var result = new System.Text.StringBuilder();
            int currentPosition = 0;
            while (currentPosition + 4 < unformattedKey.Length)
            {
                result.Append(unformattedKey.Substring(currentPosition, 4)).Append(" ");
                currentPosition += 4;
            }
            if (currentPosition < unformattedKey.Length)
            {
                result.Append(unformattedKey.Substring(currentPosition));
            }
            return result.ToString().ToLowerInvariant();
        }

       
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        public IActionResult DashboardChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View("DashboardChangePassword", model);

            var userId = _userManager.GetUserId(User);
            var result = await _accountService.ChangePasswordAsync(userId, model.CurrentPassword, model.NewPassword);

            if (result.Success)
            {
                ViewBag.Message = "Password changed successfully.";
                return RedirectToAction("DashboardChangePassword");
            }

            ModelState.AddModelError("", result.Message);
            return View("DashboardChangePassword", model);
        }

        public IActionResult DashboardMyAuctions()
        {
            return View();
        }
    }
}