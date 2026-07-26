using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RekeningController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<RekeningDonasi>>> GetAll() =>
        await db.RekeningDonasi.AsNoTracking().Where(r => r.IsActive).OrderBy(r => r.Urutan).ToListAsync();

    [HttpPost]
    [Authorize(Policy = "CanEdit")]
    public async Task<ActionResult<RekeningDonasi>> Create(RekeningDonasi model)
    {
        db.RekeningDonasi.Add(model);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), model);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Update(int id, RekeningDonasi model)
    {
        var item = await db.RekeningDonasi.FindAsync(id);
        if (item is null) return NotFound();
        item.NamaBank = model.NamaBank;
        item.NoRekening = model.NoRekening;
        item.AtasNama = model.AtasNama;
        item.Urutan = model.Urutan;
        item.IsActive = model.IsActive;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.RekeningDonasi.FindAsync(id);
        if (item is null) return NotFound();
        db.RekeningDonasi.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
