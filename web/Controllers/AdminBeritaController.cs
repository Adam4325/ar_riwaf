using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Berita")]
public class AdminBeritaController(AppDbContext db, FileUploadService uploads) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        var paged = await db.Berita.OrderByDescending(b => b.CreatedAt).ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/Berita/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create() =>
        View("~/Views/Admin/Berita/Form.cshtml", new Berita { IsPublished = true });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(Berita model, IFormFile? gambarFile)
    {
        var now = DateTimeOffset.UtcNow;
        model.CreatedAt = now;
        model.UpdatedAt = now;
        var saved = await uploads.SaveAsync(gambarFile, "berita");
        if (saved is not null) model.GambarFile = saved;
        db.Berita.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Berita berhasil ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var item = await db.Berita.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/Berita/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, Berita model, IFormFile? gambarFile)
    {
        var item = await db.Berita.FindAsync(id);
        if (item is null) return NotFound();

        item.Judul = model.Judul;
        item.Ringkasan = model.Ringkasan;
        item.Isi = model.Isi;
        item.IsPublished = model.IsPublished;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        var saved = await uploads.SaveAsync(gambarFile, "berita");
        if (saved is not null) item.GambarFile = saved;

        await db.SaveChangesAsync();
        TempData["Success"] = "Berita berhasil diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Berita.FindAsync(id);
        if (item is not null)
        {
            db.Berita.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"] = "Berita dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
