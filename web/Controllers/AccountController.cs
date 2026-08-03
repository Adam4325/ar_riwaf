using System.Security.Claims;
using AlRiwaf.Data;
using AlRiwaf.Web.Models;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

public class AccountController(AppDbContext db, ITurnstileService turnstile) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Admin");

        ViewBag.TurnstileEnabled = turnstile.IsEnabled;
        ViewBag.TurnstileSiteKey = turnstile.SiteKey;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        ViewBag.TurnstileEnabled = turnstile.IsEnabled;
        ViewBag.TurnstileSiteKey = turnstile.SiteKey;

        if (!ModelState.IsValid)
            return View(model);

        var (ok, err) = await turnstile.VerifyAsync(
            model.CfTurnstileResponse,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            ct);
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, err ?? "Verifikasi keamanan gagal.");
            return View(model);
        }

        var user = await db.Users.FirstOrDefaultAsync(u =>
            u.Username == model.Username && u.IsActive, ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Username atau password salah.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.GivenName, user.NamaLengkap),
            new("level_akses", user.LevelAkses)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction("Index", "Admin");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
