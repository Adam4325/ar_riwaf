using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/LaporanKas")]
public class AdminLaporanKasController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        var paged = await db.LaporanKas
            .OrderByDescending(k => k.PeriodeTahun)
            .ThenByDescending(k => k.PeriodeBulan)
            .ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/LaporanKas/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create() =>
        View("~/Views/Admin/LaporanKas/Form.cshtml", new LaporanKas
        {
            PeriodeBulan = DateTime.UtcNow.Month,
            PeriodeTahun = DateTime.UtcNow.Year,
            IsPublished = true
        });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(LaporanKas model)
    {
        model.Saldo = model.TotalMasuk - model.TotalKeluar;
        model.CreatedAt = DateTimeOffset.UtcNow;
        model.UpdatedAt = DateTimeOffset.UtcNow;
        db.LaporanKas.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Laporan kas ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var item = await db.LaporanKas.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/LaporanKas/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, LaporanKas model)
    {
        var item = await db.LaporanKas.FindAsync(id);
        if (item is null) return NotFound();

        item.PeriodeBulan = model.PeriodeBulan;
        item.PeriodeTahun = model.PeriodeTahun;
        item.TotalMasuk = model.TotalMasuk;
        item.TotalKeluar = model.TotalKeluar;
        item.Saldo = model.TotalMasuk - model.TotalKeluar;
        item.KetMasuk = model.KetMasuk;
        item.KetKeluar = model.KetKeluar;
        item.KetSaldo = model.KetSaldo;
        item.IsPublished = model.IsPublished;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync();
        TempData["Success"] = "Laporan kas diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.LaporanKas.FindAsync(id);
        if (item is not null)
        {
            db.LaporanKas.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"] = "Laporan kas dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
