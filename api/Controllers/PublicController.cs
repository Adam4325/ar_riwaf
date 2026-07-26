using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/public")]
public class PublicController(AppDbContext db) : ControllerBase
{
    [HttpGet("home")]
    public async Task<IActionResult> Home()
    {
        var setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync();
        var hero = await db.HeroSections.AsNoTracking()
            .Where(h => h.IsActive).OrderBy(h => h.Urutan).FirstOrDefaultAsync();
        var menus = await db.Menus.AsNoTracking()
            .Where(m => m.IsActive && m.Tipe == MenuTypes.Public)
            .OrderBy(m => m.Urutan).ToListAsync();
        var programs = await db.Programs.AsNoTracking()
            .Where(p => p.IsActive).OrderBy(p => p.Urutan).ToListAsync();
        var kas = await db.LaporanKas.AsNoTracking()
            .Where(k => k.IsPublished)
            .OrderByDescending(k => k.PeriodeTahun).ThenByDescending(k => k.PeriodeBulan)
            .FirstOrDefaultAsync();
        var rekening = await db.RekeningDonasi.AsNoTracking()
            .Where(r => r.IsActive).OrderBy(r => r.Urutan).ToListAsync();
        var donasi = await db.DonasiSettings.AsNoTracking().FirstOrDefaultAsync();

        return Ok(new
        {
            setting,
            hero,
            menus,
            programs,
            laporanKas = kas,
            rekening,
            donasi
        });
    }
}
