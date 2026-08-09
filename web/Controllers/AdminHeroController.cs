using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Hero")]
public class AdminHeroController(AppDbContext db, FileUploadService uploads) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        var paged = await db.HeroSections.OrderBy(h => h.Urutan).ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/Hero/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create() => View("~/Views/Admin/Hero/Form.cshtml", new HeroSection { IsActive = true, Urutan = 1 });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(HeroSection model, IFormFile? backgroundFile)
    {
        var saved = await uploads.SaveAsync(backgroundFile, "hero");
        if (saved is not null) model.BackgroundFile = saved;
        db.HeroSections.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Hero berhasil ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var item = await db.HeroSections.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/Hero/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, HeroSection model, IFormFile? backgroundFile)
    {
        var item = await db.HeroSections.FindAsync(id);
        if (item is null) return NotFound();

        item.BadgeText = model.BadgeText;
        item.TeksArab = model.TeksArab;
        item.Judul = model.Judul;
        item.Deskripsi = model.Deskripsi;
        item.Cta1Teks = model.Cta1Teks;
        item.Cta1Url = model.Cta1Url;
        item.Cta2Teks = model.Cta2Teks;
        item.Cta2Url = model.Cta2Url;
        item.IsActive = model.IsActive;
        item.Urutan = model.Urutan;

        var saved = await uploads.SaveAsync(backgroundFile, "hero");
        if (saved is not null) item.BackgroundFile = saved;

        await db.SaveChangesAsync();
        TempData["Success"] = "Hero berhasil diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.HeroSections.FindAsync(id);
        if (item is not null)
        {
            db.HeroSections.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"] = "Hero dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
