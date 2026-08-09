using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

public class PortalController(AppDbContext db) : Controller
{
    private const int DefaultPageSize = 6;

    [HttpGet("/Portal")]
    public async Task<IActionResult> Index(int page = 1)
    {
        if (page < 1) page = 1;

        var setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                      ?? new SiteSetting { NamaMasjid = "Jami Royyuf", Tagline = "Masjid Jami Ciomas Hills" };

        var query = db.Berita.AsNoTracking()
            .Where(b => b.IsPublished)
            .OrderByDescending(b => b.CreatedAt);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * DefaultPageSize)
            .Take(DefaultPageSize)
            .ToListAsync();

        var model = new PortalListViewModel
        {
            Setting = setting,
            PublicMenus = await db.Menus.AsNoTracking()
                .Where(m => m.IsActive && m.Tipe == MenuTypes.Public)
                .OrderBy(m => m.Urutan)
                .ToListAsync(),
            Items = items,
            Page = page,
            PageSize = DefaultPageSize,
            TotalItems = total
        };

        return View(model);
    }

    [HttpGet("/Portal/{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var berita = await db.Berita.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id && b.IsPublished);
        if (berita is null) return NotFound();

        ViewBag.Setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                          ?? new SiteSetting { NamaMasjid = "Jami Royyuf", Tagline = "Masjid Jami Ciomas Hills" };
        ViewBag.PublicMenus = await db.Menus.AsNoTracking()
            .Where(m => m.IsActive && m.Tipe == MenuTypes.Public)
            .OrderBy(m => m.Urutan)
            .ToListAsync();

        return View(berita);
    }
}
