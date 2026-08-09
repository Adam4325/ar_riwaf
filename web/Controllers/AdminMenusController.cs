using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Menus")]
public class AdminMenusController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        var paged = await db.Menus.OrderBy(m => m.Tipe).ThenBy(m => m.Urutan).ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/Menus/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create() =>
        View("~/Views/Admin/Menus/Form.cshtml", new Menu { IsActive = true, Tipe = MenuTypes.Public, Urutan = 1 });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(Menu model)
    {
        var now = DateTimeOffset.UtcNow;
        model.CreatedAt = now;
        model.UpdatedAt = now;
        db.Menus.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Menu ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var item = await db.Menus.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/Menus/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, Menu model)
    {
        var item = await db.Menus.FindAsync(id);
        if (item is null) return NotFound();

        item.Judul = model.Judul;
        item.Url = model.Url;
        item.Tipe = model.Tipe;
        item.ParentId = model.ParentId;
        item.Urutan = model.Urutan;
        item.Icon = model.Icon;
        item.IsActive = model.IsActive;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync();
        TempData["Success"] = "Menu diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Menus.FindAsync(id);
        if (item is not null)
        {
            db.Menus.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"] = "Menu dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
