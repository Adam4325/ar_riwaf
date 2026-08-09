using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

public class KeuanganController(AppDbContext db) : Controller
{
    [HttpGet("/Keuangan/Detail")]
    public async Task<IActionResult> Detail(DateOnly? start, DateOnly? end)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var startDate = start ?? new DateOnly(today.Year, today.Month, 1);
        var endDate = end ?? today;
        if (endDate < startDate)
            (startDate, endDate) = (endDate, startDate);

        var setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                      ?? new SiteSetting { NamaMasjid = "Jami Royyuf", Tagline = "Masjid Jami Ciomas Hills" };

        var rows = await db.KasDetails.AsNoTracking()
            .Where(k => k.IsPublished && k.Tanggal >= startDate && k.Tanggal <= endDate)
            .OrderByDescending(k => k.Tanggal)
            .ThenByDescending(k => k.Id)
            .ToListAsync();

        var model = new KasDetailPublicViewModel
        {
            Setting = setting,
            PublicMenus = await db.Menus.AsNoTracking()
                .Where(m => m.IsActive && m.Tipe == MenuTypes.Public)
                .OrderBy(m => m.Urutan)
                .ToListAsync(),
            Start = startDate,
            End = endDate,
            Pemasukan = rows.Where(r => r.Tipe == KasTipe.Masuk).ToList(),
            Pengeluaran = rows.Where(r => r.Tipe == KasTipe.Keluar).ToList(),
            HasFilter = start.HasValue || end.HasValue
        };

        return View(model);
    }
}
