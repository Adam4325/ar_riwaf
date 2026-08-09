using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/AdzanSound")]
public class AdminAdzanSoundController(AppDbContext db, FileUploadService uploads) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewData["Title"] = "Suara Adzan";
        ViewData["Subtitle"] = "Pilih suara yang aktif untuk Mode TV & beranda. Hanya satu baris yang enable.";
        ViewBag.CanEdit = CanEdit;

        var paged = await db.AdzanSounds.AsNoTracking()
            .OrderByDescending(x => x.IsEnabled)
            .ThenBy(x => x.Nama)
            .ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/AdzanSound/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create()
    {
        ViewData["Title"] = "Tambah Suara Adzan";
        ViewBag.CanEdit = true;
        return View("~/Views/Admin/AdzanSound/Form.cshtml", new AdzanSound
        {
            SourcePath = "/sounds/alarm_adzan.mp3",
            IsEnabled = false
        });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(AdzanSound model, IFormFile? audioFile)
    {
        model.Nama = (model.Nama ?? "").Trim();
        model.SourcePath = (model.SourcePath ?? "").Trim();

        var saved = await uploads.SaveAsync(audioFile, "adzan");
        if (saved is not null)
            model.SourcePath = $"/uploads/adzan/{saved}";

        if (string.IsNullOrWhiteSpace(model.Nama))
            ModelState.AddModelError(nameof(model.Nama), "Nama wajib diisi.");
        if (string.IsNullOrWhiteSpace(model.SourcePath))
            ModelState.AddModelError(nameof(model.SourcePath), "Source path atau upload file wajib.");

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Tambah Suara Adzan";
            ViewBag.CanEdit = true;
            return View("~/Views/Admin/AdzanSound/Form.cshtml", model);
        }

        var now = DateTimeOffset.UtcNow;
        model.CreatedAt = now;
        model.UpdatedAt = now;

        if (model.IsEnabled)
            await DisableAllAsync();

        db.AdzanSounds.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Suara adzan ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.AdzanSounds.FindAsync(id);
        if (item is null) return NotFound();
        ViewData["Title"] = "Edit Suara Adzan";
        ViewBag.CanEdit = true;
        return View("~/Views/Admin/AdzanSound/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, AdzanSound model, IFormFile? audioFile)
    {
        var item = await db.AdzanSounds.FindAsync(id);
        if (item is null) return NotFound();

        item.Nama = (model.Nama ?? "").Trim();
        var path = (model.SourcePath ?? "").Trim();

        var saved = await uploads.SaveAsync(audioFile, "adzan");
        if (saved is not null)
            path = $"/uploads/adzan/{saved}";

        if (string.IsNullOrWhiteSpace(item.Nama))
            ModelState.AddModelError(nameof(model.Nama), "Nama wajib diisi.");
        if (string.IsNullOrWhiteSpace(path))
            ModelState.AddModelError(nameof(model.SourcePath), "Source path atau upload file wajib.");

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.SourcePath = path;
            ViewData["Title"] = "Edit Suara Adzan";
            ViewBag.CanEdit = true;
            return View("~/Views/Admin/AdzanSound/Form.cshtml", model);
        }

        item.SourcePath = path;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        if (model.IsEnabled && !item.IsEnabled)
        {
            await DisableAllAsync();
            item.IsEnabled = true;
        }
        else if (!model.IsEnabled)
        {
            item.IsEnabled = false;
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Suara adzan diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Enable/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Enable(int id)
    {
        var item = await db.AdzanSounds.FindAsync(id);
        if (item is null) return NotFound();

        await DisableAllAsync();
        item.IsEnabled = true;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Suara aktif: {item.Nama}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Disable/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Disable(int id)
    {
        var item = await db.AdzanSounds.FindAsync(id);
        if (item is null) return NotFound();

        item.IsEnabled = false;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Suara dinonaktifkan: {item.Nama}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.AdzanSounds.FindAsync(id);
        if (item is null) return NotFound();
        db.AdzanSounds.Remove(item);
        await db.SaveChangesAsync();
        TempData["Success"] = "Suara adzan dihapus.";
        return RedirectToAction(nameof(Index));
    }

    private async Task DisableAllAsync()
    {
        var enabled = await db.AdzanSounds.Where(x => x.IsEnabled).ToListAsync();
        foreach (var x in enabled)
        {
            x.IsEnabled = false;
            x.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }
}
