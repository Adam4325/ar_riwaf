using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Donasi")]
public class AdminDonasiController(AppDbContext db, FileUploadService uploads) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewBag.CanEdit = CanEdit;
        var setting = await db.DonasiSettings.FirstOrDefaultAsync() ?? new DonasiSetting();
        return View("~/Views/Admin/Donasi/Index.cshtml", setting);
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Index(DonasiSetting model, IFormFile? qrisFile)
    {
        var setting = await db.DonasiSettings.FirstOrDefaultAsync();
        if (setting is null)
        {
            setting = model;
            db.DonasiSettings.Add(setting);
        }
        else
        {
            setting.Judul = model.Judul;
            setting.Deskripsi = model.Deskripsi;
        }

        var saved = await uploads.SaveAsync(qrisFile, "qris");
        if (saved is not null) setting.QrisFile = saved;

        setting.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Pengaturan donasi disimpan.";
        return RedirectToAction(nameof(Index));
    }
}
