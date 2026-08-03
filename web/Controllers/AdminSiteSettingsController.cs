using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/SiteSettings")]
public class AdminSiteSettingsController(AppDbContext db, FileUploadService uploads) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewBag.CanEdit = CanEdit;
        var setting = await db.SiteSettings.FirstOrDefaultAsync() ?? new SiteSetting();
        return View("~/Views/Admin/SiteSettings/Index.cshtml", setting);
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Index(SiteSetting model, IFormFile? logoFile, IFormFile? adzanFile)
    {
        var setting = await db.SiteSettings.FirstOrDefaultAsync();
        if (setting is null)
        {
            setting = model;
            db.SiteSettings.Add(setting);
        }
        else
        {
            setting.NamaMasjid = model.NamaMasjid;
            setting.Tagline = model.Tagline;
            setting.Alamat = model.Alamat;
            setting.Telepon = model.Telepon;
            setting.DeskripsiFooter = model.DeskripsiFooter;
            setting.LayananPengurus = model.LayananPengurus;
            setting.CopyrightText = model.CopyrightText;
            setting.KotaShalat = model.KotaShalat;
            setting.NegaraShalat = model.NegaraShalat;
            setting.SeoTitle = string.IsNullOrWhiteSpace(model.SeoTitle) ? null : model.SeoTitle.Trim();
            setting.SeoDescription = string.IsNullOrWhiteSpace(model.SeoDescription) ? null : model.SeoDescription.Trim();
            setting.SeoKeywords = string.IsNullOrWhiteSpace(model.SeoKeywords) ? null : model.SeoKeywords.Trim();
            setting.CanonicalBaseUrl = string.IsNullOrWhiteSpace(model.CanonicalBaseUrl) ? null : model.CanonicalBaseUrl.Trim().TrimEnd('/');
        }

        var savedLogo = await uploads.SaveAsync(logoFile, "logo");
        if (savedLogo is not null)
            setting.LogoFile = savedLogo;

        var savedAdzan = await uploads.SaveAsync(adzanFile, "adzan");
        if (savedAdzan is not null)
            setting.AdzanFile = savedAdzan;

        setting.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Pengaturan situs berhasil disimpan.";
        return RedirectToAction(nameof(Index));
    }
}
