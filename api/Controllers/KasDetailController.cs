using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class KasDetailController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetByPeriod([FromQuery] DateOnly? start, [FromQuery] DateOnly? end)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var startDate = start ?? new DateOnly(today.Year, today.Month, 1);
        var endDate = end ?? today;
        if (endDate < startDate) (startDate, endDate) = (endDate, startDate);

        var rows = await db.KasDetails.AsNoTracking()
            .Where(k => k.IsPublished && k.Tanggal >= startDate && k.Tanggal <= endDate)
            .OrderByDescending(k => k.Tanggal)
            .ToListAsync();

        var masuk = rows.Where(r => r.Tipe == KasTipe.Masuk).ToList();
        var keluar = rows.Where(r => r.Tipe == KasTipe.Keluar).ToList();

        return Ok(new
        {
            start = startDate,
            end = endDate,
            totalMasuk = masuk.Sum(x => x.Total),
            totalKeluar = keluar.Sum(x => x.Total),
            pemasukan = masuk,
            pengeluaran = keluar
        });
    }

    [HttpPost]
    [Authorize(Policy = "CanEdit")]
    public async Task<ActionResult<KasDetail>> Create(KasDetail model)
    {
        var now = DateTimeOffset.UtcNow;
        model.CreatedAt = now;
        model.UpdatedAt = now;
        db.KasDetails.Add(model);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetByPeriod), model);
    }
}
