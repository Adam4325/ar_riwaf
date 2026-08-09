using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace AlRiwaf.Web.Controllers;

public class HomeController(AppDbContext db, PrayerTimesService prayerTimes) : Controller
{
    public async Task<IActionResult> Index()
    {
        try
        {
            var setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                          ?? new SiteSetting { NamaMasjid = "Jami Royyuf", Tagline = "Masjid Jami Ciomas Hills" };

            var sound = await db.AdzanSounds.AsNoTracking()
                .Where(x => x.IsEnabled)
                .OrderBy(x => x.Id)
                .FirstOrDefaultAsync();

            var today = DateOnly.FromDateTime(DateTime.Now);
            var isJumat = today.DayOfWeek == DayOfWeek.Friday;
            var runningCatatan = await db.JumatPetugas.AsNoTracking()
                .Where(x => x.Catatan != null && x.Catatan != "")
                .OrderBy(x => x.Tanggal)
                .Select(x => x.Catatan)
                .FirstOrDefaultAsync();
            JumatPetugas? petugasJumat = null;
            if (isJumat)
            {
                petugasJumat = await db.JumatPetugas.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Tanggal == today);
            }

            var times = await prayerTimes.GetTodayAsync(setting.KotaShalat, setting.NegaraShalat);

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
                Donasi = await db.DonasiSettings.AsNoTracking().FirstOrDefaultAsync(),
                AdzanUrl = !string.IsNullOrWhiteSpace(sound?.SourcePath)
                    ? sound!.SourcePath.Trim()
                    : "/sounds/alarm_adzan.mp3",
                SoundEnabled = sound is not null,
                PetugasJumat = petugasJumat,
                RunningCatatan = runningCatatan,
                IsJumat = isJumat,
                PrayerTimes = times
            };

            return View(model);
        }
        catch
        {
            return View(new HomeViewModel
            {
                Setting = new SiteSetting
                {
                    NamaMasjid = "Jami Royyuf",
                    Tagline = "Masjid Jami Ciomas Hills",
                    Alamat = "Database belum terhubung",
                    Telepon = "-",
                    KotaShalat = "Bogor",
                    NegaraShalat = "Indonesia",
                    DeskripsiFooter = "Hubungkan PostgreSQL lalu restart aplikasi.",
                    CopyrightText = "© Jami Royyuf"
                },
                PublicMenus =
                [
                    new Menu { Judul = "Beranda", Url = "#beranda" },
                    new Menu { Judul = "Jadwal Shalat", Url = "#jadwal" }
                ],
                AdzanUrl = "/sounds/alarm_adzan.mp3",
                SoundEnabled = false
            });
        }
    }

    [HttpGet("/display")]
    [HttpGet("/Home/Display")]
    public async Task<IActionResult> Display()
    {
        SiteSetting setting;
            JumatPetugas? petugas = null;
            string? runningCatatan = null;
            AdzanSound? sound = null;
            var today = DateOnly.FromDateTime(DateTime.Now);
            var isJumat = today.DayOfWeek == DayOfWeek.Friday;

            try
            {
                setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                          ?? new SiteSetting { NamaMasjid = "Jami Royyuf", Tagline = "Masjid Jami Ciomas Hills", KotaShalat = "Bogor", NegaraShalat = "Indonesia" };

                // Catatan Mode TV: selalu dari baris paling atas (Tanggal ASC) yang punya catatan
                runningCatatan = await db.JumatPetugas.AsNoTracking()
                    .Where(x => x.Catatan != null && x.Catatan != "")
                    .OrderBy(x => x.Tanggal)
                    .Select(x => x.Catatan)
                    .FirstOrDefaultAsync();

                if (isJumat)
                {
                    petugas = await db.JumatPetugas.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.Tanggal == today);
                }

                sound = await db.AdzanSounds.AsNoTracking()
                    .Where(x => x.IsEnabled)
                    .OrderBy(x => x.Id)
                    .FirstOrDefaultAsync();
            }
            catch
            {
                setting = new SiteSetting { NamaMasjid = "Jami Royyuf", Tagline = "Masjid Jami Ciomas Hills", KotaShalat = "Bogor", NegaraShalat = "Indonesia" };
            }

            var adzanUrl = !string.IsNullOrWhiteSpace(sound?.SourcePath)
                ? sound!.SourcePath.Trim()
                : "/sounds/alarm_adzan.mp3";

            return View(new DisplayTvVm
            {
                Setting = setting,
                PetugasJumat = petugas,
                RunningCatatan = runningCatatan,
                IsJumat = isJumat,
                AdzanUrl = adzanUrl,
                SoundEnabled = sound is not null
            });
        }

    /// <summary>Polling Mode TV: catatan (ASC) + petugas Jumat hari ini.</summary>
    [HttpGet("/api/tv-status")]
    [ResponseCache(NoStore = true, Duration = 0)]
    public async Task<IActionResult> TvStatus()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var isJumat = today.DayOfWeek == DayOfWeek.Friday;

        string? catatan = null;
        JumatPetugas? petugas = null;
        try
        {
            catatan = await db.JumatPetugas.AsNoTracking()
                .Where(x => x.Catatan != null && x.Catatan != "")
                .OrderBy(x => x.Tanggal)
                .Select(x => x.Catatan)
                .FirstOrDefaultAsync();

            if (isJumat)
            {
                petugas = await db.JumatPetugas.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Tanggal == today);
            }
        }
        catch
        {
            // ignore — client keeps last known
        }

        var catatanTrim = catatan?.Trim();
        var hasCatatan = !string.IsNullOrWhiteSpace(catatanTrim);
        string label;
        string? ticker;
        if (isJumat)
        {
            label = "Jumat";
            ticker = petugas is null
                ? "Hari Jumat · Petugas belum diatur di Admin · Petugas Jumat"
                : $"Petugas Jumat · Imam: {petugas.Imam} · Bilal: {petugas.Bilal} · Muadzin: {petugas.Muadzin}"
                  + (hasCatatan ? $" · {catatanTrim}" : "");
        }
        else if (hasCatatan)
        {
            label = "Catatan";
            ticker = catatanTrim;
        }
        else
        {
            label = "Info";
            ticker = null;
        }

        var seconds = string.IsNullOrEmpty(ticker)
            ? 20
            : Math.Clamp(10 + (ticker.Length * 0.28), 16, 48);

        return Json(new
        {
            isJumat,
            catatan = catatanTrim,
            ticker,
            label,
            tickerSeconds = Math.Round(seconds, 2),
            petugas = petugas is null
                ? null
                : new { petugas.Imam, petugas.Bilal, petugas.Muadzin }
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
