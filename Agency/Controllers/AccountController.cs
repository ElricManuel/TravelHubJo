using Domain;
using Domain.DTO.AdminDtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

public class AccountController : Controller
{
    private readonly VODContext _context;
    private readonly IPasswordHasher<Domain.Entities.Agency> _passwordHasher;

    public AccountController(VODContext context, IPasswordHasher<Domain.Entities.Agency> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginDto input)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "الرجاء ادخال البريد الالكتروني و كلمة المرور");
                return View();
            }

            var Agency = await _context.Agencies.FirstOrDefaultAsync(d => d.Email == input.Email);

            if (Agency == null)
            {
                ModelState.AddModelError("", "الرجاء التأكد من البريد الالكتروني و كلمة المرور");
                return View();
            }

            var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(
                Agency,
                Agency.Password,
                input.Password
            );

            if (passwordVerificationResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "الرجاء التأكد من البريد الالكتروني و كلمة المرور");
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, Agency.Id.ToString()),
                new Claim(ClaimTypes.Name, Agency.Name),
                new Claim(ClaimTypes.Email, Agency.Email),
                new Claim("AgencyId", Agency.Id.ToString())
            };

            // IMPORTANT: Identity uses IdentityConstants.ApplicationScheme
            var claimsIdentity = new ClaimsIdentity(claims, IdentityConstants.ApplicationScheme);
            var authProperties = new AuthenticationProperties { IsPersistent = true };

            await HttpContext.SignInAsync(
                IdentityConstants.ApplicationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties
            );

            return RedirectToAction("Index", "Home");
        }
        catch (Exception ex)
        {
            throw;
        }
    }

    [HttpGet]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return RedirectToAction("Login");
    }
}
