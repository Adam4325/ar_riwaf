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
    public async Task<IActionResult> Display([FromQuery] bool auto = false)
    {
        SiteSetting setting;
        JumatPetugas? petugas = null;
        var today = DateOnly.FromDateTime(DateTime.Now);
        var isJumat = today.DayOfWeek == DayOfWeek.Friday;

        try
        {
            setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                      ?? new SiteSetting { NamaMasjid = "AL-IKHLAS", Tagline = "Masjid Raya", KotaShalat = "Jakarta", NegaraShalat = "Indonesia" };
            if (isJumat)
            {
                petugas = await db.JumatPetugas.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Tanggal == today);
            }
            else
            {
                // Hari biasa: ambil catatan terbaru yang terisi (bukan sekadar baris atas kosong)
                petugas = await db.JumatPetugas.AsNoTracking()
                    .Where(x => x.Catatan != null && x.Catatan != "")
                    .OrderByDescending(x => x.Tanggal)
                    .FirstOrDefaultAsync();
            }
        }
        catch
        {
            setting = new SiteSetting { NamaMasjid = "AL-IKHLAS", Tagline = "Masjid Raya", KotaShalat = "Jakarta", NegaraShalat = "Indonesia" };
        }

        return View(new DisplayTvVm
        {
            Setting = setting,
            PetugasJumat = petugas,
            IsJumat = isJumat,
            AutoStart = auto
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
