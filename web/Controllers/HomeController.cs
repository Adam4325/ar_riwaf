using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace AlRiwaf.Web.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        try
        {
            var setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                          ?? new SiteSetting { NamaMasjid = "AL-IKHLAS", Tagline = "Masjid Raya" };

            var model = new HomeViewModel
            {
                Setting = setting,
                Hero = await db.HeroSections.AsNoTracking()
                    .Where(h => h.IsActive)
                    .OrderBy(h => h.Urutan)
                    .FirstOrDefaultAsync(),
                PublicMenus = await db.Menus.AsNoTracking()
                    .Where(m => m.IsActive && m.Tipe == MenuTypes.Public)
                    .OrderBy(m => m.Urutan)
                    .ToListAsync(),
                Programs = await db.Programs.AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.Urutan)
                    .ToListAsync(),
                LaporanKas = await db.LaporanKas.AsNoTracking()
                    .Where(k => k.IsPublished)
                    .OrderByDescending(k => k.PeriodeTahun)
                    .ThenByDescending(k => k.PeriodeBulan)
                    .FirstOrDefaultAsync(),
                Rekening = await db.RekeningDonasi.AsNoTracking()
                    .Where(r => r.IsActive)
                    .OrderBy(r => r.Urutan)
                    .ToListAsync(),
                Donasi = await db.DonasiSettings.AsNoTracking().FirstOrDefaultAsync()
            };

            return View(model);
        }
        catch
        {
            return View(new HomeViewModel
            {
                Setting = new SiteSetting
                {
                    NamaMasjid = "AL-IKHLAS",
                    Tagline = "Masjid Raya",
                    Alamat = "Database belum terhubung",
                    Telepon = "-",
                    KotaShalat = "Jakarta",
                    NegaraShalat = "Indonesia",
                    DeskripsiFooter = "Hubungkan PostgreSQL lalu restart aplikasi.",
                    CopyrightText = "© Al-RIWAF"
                },
                PublicMenus =
                [
                    new Menu { Judul = "Beranda", Url = "#beranda" },
                    new Menu { Judul = "Jadwal Shalat", Url = "#jadwal" }
                ]
            });
        }
    }

    [HttpGet("/display")]
    [HttpGet("/Home/Display")]
    public async Task<IActionResult> Display()
    {
        SiteSetting setting;
        try
        {
            setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                      ?? new SiteSetting { NamaMasjid = "AL-IKHLAS", Tagline = "Masjid Raya", KotaShalat = "Jakarta", NegaraShalat = "Indonesia" };
        }
        catch
        {
            setting = new SiteSetting { NamaMasjid = "AL-IKHLAS", Tagline = "Masjid Raya", KotaShalat = "Jakarta", NegaraShalat = "Indonesia" };
        }

        return View(setting);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
