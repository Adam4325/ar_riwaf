using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/JumatPetugas")]
public class AdminJumatPetugasController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Petugas Jumat";
        ViewData["Subtitle"] = "Jumat: semua petugas di Mode TV · Hari biasa: hanya catatan baris teratas";
        ViewBag.CanEdit = CanEdit;

        var items = await db.JumatPetugas.AsNoTracking()
            .OrderByDescending(x => x.Tanggal)
            .Take(52)
            .ToListAsync();
        return View("~/Views/Admin/JumatPetugas/Index.cshtml", items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create()
    {
        ViewData["Title"] = "Tambah Petugas Jumat";
        ViewBag.CanEdit = true;
        return View("~/Views/Admin/JumatPetugas/Form.cshtml", new JumatPetugas
        {
            Tanggal = NextFriday(DateOnly.FromDateTime(DateTime.Now))
        });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(JumatPetugas model)
    {
        if (model.Tanggal.DayOfWeek != DayOfWeek.Friday)
            ModelState.AddModelError(nameof(model.Tanggal), "Tanggal harus hari Jumat.");

        if (await db.JumatPetugas.AnyAsync(x => x.Tanggal == model.Tanggal))
            ModelState.AddModelError(nameof(model.Tanggal), "Jadwal untuk Jumat ini sudah ada. Edit saja.");

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Tambah Petugas Jumat";
            ViewBag.CanEdit = true;
            return View("~/Views/Admin/JumatPetugas/Form.cshtml", model);
        }

        var now = DateTimeOffset.UtcNow;
        model.Imam = model.Imam.Trim();
        model.Bilal = model.Bilal.Trim();
        model.Muadzin = model.Muadzin.Trim();
        model.Catatan = string.IsNullOrWhiteSpace(model.Catatan) ? null : model.Catatan.Trim();
        model.CreatedAt = now;
        model.UpdatedAt = now;
        db.JumatPetugas.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Jadwal petugas Jumat ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit Petugas Jumat";
        ViewBag.CanEdit = CanEdit;
        var item = await db.JumatPetugas.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/JumatPetugas/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, JumatPetugas model)
    {
        var item = await db.JumatPetugas.FindAsync(id);
        if (item is null) return NotFound();

        if (model.Tanggal.DayOfWeek != DayOfWeek.Friday)
            ModelState.AddModelError(nameof(model.Tanggal), "Tanggal harus hari Jumat.");

        if (await db.JumatPetugas.AnyAsync(x => x.Tanggal == model.Tanggal && x.Id != id))
            ModelState.AddModelError(nameof(model.Tanggal), "Sudah ada jadwal lain di tanggal itu.");

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Edit Petugas Jumat";
            ViewBag.CanEdit = true;
            model.Id = id;
            return View("~/Views/Admin/JumatPetugas/Form.cshtml", model);
        }

        item.Tanggal = model.Tanggal;
        item.Imam = model.Imam.Trim();
        item.Bilal = model.Bilal.Trim();
        item.Muadzin = model.Muadzin.Trim();
        item.Catatan = string.IsNullOrWhiteSpace(model.Catatan) ? null : model.Catatan.Trim();
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Jadwal petugas Jumat diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.JumatPetugas.FindAsync(id);
        if (item is null) return NotFound();
        db.JumatPetugas.Remove(item);
        await db.SaveChangesAsync();
        TempData["Success"] = "Jadwal petugas dihapus.";
        return RedirectToAction(nameof(Index));
    }

    private static DateOnly NextFriday(DateOnly from)
    {
        var d = from;
        while (d.DayOfWeek != DayOfWeek.Friday)
            d = d.AddDays(1);
        return d;
    }
}
