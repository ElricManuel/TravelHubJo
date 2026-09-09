using Domain.Entities;
using Domain;
using Domain.Services.UIServices.AccountService;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder; // Requires NuGet Package: QRCoder
using UI.Models;
using ChangePasswordViewModel = UI.Models.ChangePasswordViewModel; // Ensure this matches your ViewModel namespace

namespace UI.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountService _accountService;
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly VODContext _db;

        public AccountController(
            IAccountService accountService,
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            VODContext db)
        {
            _accountService = accountService;
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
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

            // --- NEW: Check if email already exists ---
            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "This email address is already in use.");
                return View(model);
            }
            // ------------------------------------------

            // 1. Create the user using your service
            if (await _accountService.RegisterUserAsync(model))
            {
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user != null)
                {
                    await _signInManager.SignInAsync(user, isPersistent: false);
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

        [HttpGet]
        public async Task<IActionResult> DashboardChangePassword()
        {
            var userId = _userManager.GetUserId(User);
            var dashboardData = await _accountService.GetUserDashboardDataAsync(userId);

            // Load recent reservations (include user to access phone/name if needed)
            var recent = await _db.TripReservations
                .Where(r => r.UserId == userId)
                .Include(r => r.User)
                .OrderByDescending(r => r.ReservedOn)
                .Take(5)
                .Select(r => new TripReservationDto
                {
                    TripId = r.TripId,
                    PhoneNumber = r.User != null ? r.User.PhoneNumber : string.Empty,
                    UserName = r.User != null ? (r.User.FirstName + " " + r.User.LastName).Trim() : string.Empty,
                    UserId = r.UserId,
                    ReservedOn = r.ReservedOn
                })
                .ToListAsync();

            var model = new ChangePasswordViewModel
            {
                // Profile fields
                FirstName = (await _userManager.GetUserAsync(User))?.FirstName,
                LastName = (await _userManager.GetUserAsync(User))?.LastName,

                // Ensure these properties exist in your ChangePasswordViewModel
                UserFullName = dashboardData?.FullName ?? "User",
                ActiveReservationsCount = dashboardData?.ActiveReservationsCount ?? 0,
                RecentReservations = recent
            };

            return View(model);
        }

        // ============================================================
        // UPDATE PROFILE & PASSWORD (Unified Security)
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            var userId = user.Id;
            var dashboardData = await _accountService.GetUserDashboardDataAsync(userId);

            // Populate the model with current user data from Identity
            var model = new ChangePasswordViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber, // Ensure this is fetched
                UserFullName = dashboardData?.FullName ?? "User",
                ActiveReservationsCount = dashboardData?.ActiveReservationsCount ?? 0
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            // We check if the user actually typed something in the new password field
            bool isChangingPassword = !string.IsNullOrWhiteSpace(model.NewPassword);

            // 1. If they ARE changing the password, we validate the security fields
            if (isChangingPassword)
            {
                if (string.IsNullOrEmpty(model.OldPassword))
                {
                    ModelState.AddModelError("OldPassword", "Current password is required to set a new one.");
                }
                else if (!(await _userManager.CheckPasswordAsync(user, model.OldPassword)))
                {
                    ModelState.AddModelError("OldPassword", "Current password is incorrect.");
                }

                if (model.NewPassword != model.ConfirmPassword)
                {
                    ModelState.AddModelError("ConfirmPassword", "The new passwords do not match.");
                }
            }
            else
            {
                // 2. If they are NOT changing the password, we remove password errors 
                // from ModelState so it doesn't fail on [Required] attributes.
                ModelState.Remove("OldPassword");
                ModelState.Remove("NewPassword");
                ModelState.Remove("ConfirmPassword");
                ModelState.Remove("CurrentPassword");
            }

            if (!ModelState.IsValid)
            {
                // Reload Sidebar/Dashboard data so the view doesn't break
                var dashboardData = await _accountService.GetUserDashboardDataAsync(user.Id);
                model.UserFullName = dashboardData?.FullName;
                model.ActiveReservationsCount = dashboardData?.ActiveReservationsCount ?? 0;

                // Return to the correct view based on where the request came from
                return View(isChangingPassword ? "DashboardChangePassword" : "Dashboard", model);
            }

            // 3. Update the actual User properties
            user.FirstName = model.FirstName?.Trim();
            user.LastName = model.LastName?.Trim();
            user.PhoneNumber = model.PhoneNumber?.Trim();

            // Perform the Update
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                // 4. If Profile update worked AND they wanted a password change, do it now
                if (isChangingPassword)
                {
                    var passwordResult = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
                    if (!passwordResult.Succeeded)
                    {
                        foreach (var error in passwordResult.Errors)
                            ModelState.AddModelError("", error.Description);

                        return View("DashboardChangePassword", model);
                    }
                }

                TempData["StatusMessage"] = "Your profile has been updated successfully.";
            }
            else
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View("Dashboard", model);
            }

            return RedirectToAction(isChangingPassword ? "DashboardChangePassword" : "Dashboard");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            // Server side checks: new/confirm match and current password correctness
            if (!string.Equals(model.NewPassword, model.ConfirmPassword))
            {
                ModelState.AddModelError(nameof(model.ConfirmPassword), "New password and confirmation do not match.");
            }

            var isCurrentCorrect = await _userManager.CheckPasswordAsync(user, model.CurrentPassword);
            if (!isCurrentCorrect)
            {
                // Bind the error to the field the view renders (OldPassword)
                ModelState.AddModelError("OldPassword", "Current password is incorrect.");
            }

            if (!ModelState.IsValid)
            {
                // Re-fetch dashboard data to keep sidebar populated
                var userId = _userManager.GetUserId(User);
                var data = await _accountService.GetUserDashboardDataAsync(userId);
                model.UserFullName = data?.FullName;
                model.ActiveReservationsCount = data?.ActiveReservationsCount ?? 0;

                var recent = await _db.TripReservations
                    .Where(r => r.UserId == userId)
                    .Include(r => r.User)
                    .OrderByDescending(r => r.ReservedOn)
                    .Take(5)
                    .ToListAsync();

                model.RecentReservations = recent.Select(r => new TripReservationDto
                {
                    TripId = r.TripId,
                    PhoneNumber = r.User != null ? r.User.PhoneNumber : string.Empty,
                    UserName = r.User != null ? (r.User.FirstName + " " + r.User.LastName).Trim() : string.Empty,
                    UserId = r.UserId,
                    ReservedOn = r.ReservedOn
                }).ToList();

                return View("DashboardChangePassword", model);
            }

            var result = await _accountService.ChangePasswordAsync(user.Id, model.CurrentPassword, model.NewPassword);

            if (result.Success)
            {
                TempData["StatusMessage"] = "Success! Your password has been updated.";
                return RedirectToAction("DashboardChangePassword");
            }

            ModelState.AddModelError("", result.Message);
            return View("DashboardChangePassword", model);
        }
        //[HttpGet]
        //public async Task<IActionResult> Dashboard()
        //{
        //    var userId = _userManager.GetUserId(User);
        //    var dashboardData = await _accountService.GetUserDashboardDataAsync(userId);

        //    // FIX: You must fetch the recent reservations here so they show on the dashboard page
        //    var recent = await _db.TripReservations
        //        .Where(r => r.UserId == userId)
        //        .Include(r => r.User)
        //        .OrderByDescending(r => r.ReservedOn)
        //        .Take(5) // Only take top 5 for the dashboard overview
        //        .Select(r => new TripReservationDto
        //        {
        //            TripId = r.TripId,
        //            PhoneNumber = r.User != null ? r.User.PhoneNumber : string.Empty,
        //            UserName = r.User != null ? (r.User.FirstName + " " + r.User.LastName).Trim() : string.Empty,
        //            UserId = r.UserId,
        //            ReservedOn = r.ReservedOn
        //        })
        //        .ToListAsync();

        //    var model = new ChangePasswordViewModel
        //    {
        //        UserFullName = dashboardData?.FullName ?? "User",
        //        ActiveReservationsCount = dashboardData?.ActiveReservationsCount ?? 0,
        //        RecentReservations = recent // Now the Dashboard will see the data
        //    };

        //    return View(model);
        //}

        [HttpGet]
        public async Task<IActionResult> MyReservations()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login");

            var dashboardData = await _accountService.GetUserDashboardDataAsync(userId);

            var recent = await _db.TripReservations
                .Where(r => r.UserId == userId)
                .Include(r => r.User)
                .OrderByDescending(r => r.ReservedOn)
                .Select(r => new TripReservationDto
                {
                    TripId = r.TripId,
                    PhoneNumber = r.User != null ? r.User.PhoneNumber : string.Empty,
                    UserName = r.User != null ? (r.User.FirstName + " " + r.User.LastName).Trim() : string.Empty,
                    UserId = r.UserId,
                    ReservedOn = r.ReservedOn
                })
                .ToListAsync();

            var model = new ChangePasswordViewModel
            {
                UserFullName = dashboardData?.FullName ?? "User",
                ActiveReservationsCount = dashboardData?.ActiveReservationsCount ?? 0,
                RecentReservations = recent
            };

            return View("MyReservations", model);
        }
        public IActionResult DashboardMyAuctions()
        {
            return View();
        }


    }
}