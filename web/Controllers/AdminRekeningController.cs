using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Rekening")]
public class AdminRekeningController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        var paged = await db.RekeningDonasi.OrderBy(r => r.Urutan).ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/Rekening/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create() =>
        View("~/Views/Admin/Rekening/Form.cshtml", new RekeningDonasi { IsActive = true, Urutan = 1 });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(RekeningDonasi model)
    {
        db.RekeningDonasi.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Rekening ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var item = await db.RekeningDonasi.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/Rekening/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, RekeningDonasi model)
    {
        var item = await db.RekeningDonasi.FindAsync(id);
        if (item is null) return NotFound();

        item.NamaBank = model.NamaBank;
        item.NoRekening = model.NoRekening;
        item.AtasNama = model.AtasNama;
        item.Urutan = model.Urutan;
        item.IsActive = model.IsActive;

        await db.SaveChangesAsync();
        TempData["Success"] = "Rekening diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.RekeningDonasi.FindAsync(id);
        if (item is not null)
        {
            db.RekeningDonasi.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"] = "Rekening dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
