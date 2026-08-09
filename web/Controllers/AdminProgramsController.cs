using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Programs")]
public class AdminProgramsController(AppDbContext db, FileUploadService uploads) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        var paged = await db.Programs.OrderBy(p => p.Urutan).ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/Programs/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create() =>
        View("~/Views/Admin/Programs/Form.cshtml", new ProgramItem { IsActive = true, Urutan = 1 });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(ProgramItem model, IFormFile? iconFile)
    {
        var now = DateTimeOffset.UtcNow;
        model.CreatedAt = now;
        model.UpdatedAt = now;
        var saved = await uploads.SaveAsync(iconFile, "programs");
        if (saved is not null) model.IconFile = saved;
        db.Programs.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Program berhasil ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var item = await db.Programs.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/Programs/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, ProgramItem model, IFormFile? iconFile)
    {
        var item = await db.Programs.FindAsync(id);
        if (item is null) return NotFound();

        item.Kategori = model.Kategori;
        item.Judul = model.Judul;
        item.Deskripsi = model.Deskripsi;
        item.Jadwal = model.Jadwal;
        item.Lokasi = model.Lokasi;
        item.Urutan = model.Urutan;
        item.IsActive = model.IsActive;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        var saved = await uploads.SaveAsync(iconFile, "programs");
        if (saved is not null) item.IconFile = saved;

        await db.SaveChangesAsync();
        TempData["Success"] = "Program berhasil diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Programs.FindAsync(id);
        if (item is not null)
        {
            db.Programs.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"] = "Program dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
