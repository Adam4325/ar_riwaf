using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LaporanKasController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<LaporanKas>>> GetPublished() =>
        await db.LaporanKas.AsNoTracking()
            .Where(k => k.IsPublished)
            .OrderByDescending(k => k.PeriodeTahun)
            .ThenByDescending(k => k.PeriodeBulan)
            .ToListAsync();

    [HttpGet("all")]
    [Authorize]
    public async Task<ActionResult<List<LaporanKas>>> GetAll() =>
        await db.LaporanKas.AsNoTracking()
            .OrderByDescending(k => k.PeriodeTahun)
            .ThenByDescending(k => k.PeriodeBulan)
            .ToListAsync();

    [HttpPost]
    [Authorize(Policy = "CanEdit")]
    public async Task<ActionResult<LaporanKas>> Create(LaporanKas model)
    {
        model.Saldo = model.TotalMasuk - model.TotalKeluar;
        model.CreatedAt = DateTimeOffset.UtcNow;
        model.UpdatedAt = DateTimeOffset.UtcNow;
        db.LaporanKas.Add(model);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPublished), model);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Update(int id, LaporanKas model)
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
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.LaporanKas.FindAsync(id);
        if (item is null) return NotFound();
        db.LaporanKas.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
