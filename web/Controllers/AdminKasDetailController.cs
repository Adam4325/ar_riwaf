using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/KasDetail")]
public class AdminKasDetailController(AppDbContext db, FileUploadService uploads) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? tipe = null)
    {
        ViewBag.CanEdit = CanEdit;
        ViewBag.Tipe = tipe;
        var q = db.KasDetails.AsQueryable();
        if (!string.IsNullOrWhiteSpace(tipe))
            q = q.Where(k => k.Tipe == tipe);

        var items = await q.OrderByDescending(k => k.Tanggal).ThenByDescending(k => k.Id).ToListAsync();
        return View("~/Views/Admin/KasDetail/Index.cshtml", items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create(string? tipe = null) =>
        View("~/Views/Admin/KasDetail/Form.cshtml", new KasDetail
        {
            Tipe = string.IsNullOrWhiteSpace(tipe) ? KasTipe.Masuk : tipe,
            Tanggal = DateOnly.FromDateTime(DateTime.Today),
            IsPublished = true
        });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(KasDetail model, IFormFile? lampiranFile)
    {
        var now = DateTimeOffset.UtcNow;
        model.CreatedAt = now;
        model.UpdatedAt = now;
        if (model.Tipe != KasTipe.Masuk && model.Tipe != KasTipe.Keluar)
            model.Tipe = KasTipe.Masuk;

        var saved = await uploads.SaveAsync(lampiranFile, "kas");
        if (saved is not null) model.FileName = saved;

        db.KasDetails.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Detail kas ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var item = await db.KasDetails.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/KasDetail/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, KasDetail model, IFormFile? lampiranFile)
    {
        var item = await db.KasDetails.FindAsync(id);
        if (item is null) return NotFound();

        item.Tipe = model.Tipe is KasTipe.Masuk or KasTipe.Keluar ? model.Tipe : item.Tipe;
        item.Nama = model.Nama;
        item.Tanggal = model.Tanggal;
        item.Total = model.Total;
        item.Note = model.Note;
        item.IsPublished = model.IsPublished;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        var saved = await uploads.SaveAsync(lampiranFile, "kas");
        if (saved is not null) item.FileName = saved;

        await db.SaveChangesAsync();
        TempData["Success"] = "Detail kas diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.KasDetails.FindAsync(id);
        if (item is not null)
        {
            db.KasDetails.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"] = "Detail kas dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
