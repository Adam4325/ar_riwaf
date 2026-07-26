using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HeroController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<HeroSection>>> GetAll() =>
        await db.HeroSections.AsNoTracking().Where(h => h.IsActive).OrderBy(h => h.Urutan).ToListAsync();

    [HttpPost]
    [Authorize(Policy = "CanEdit")]
    public async Task<ActionResult<HeroSection>> Create(HeroSection model)
    {
        db.HeroSections.Add(model);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), model);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Update(int id, HeroSection model)
    {
        var item = await db.HeroSections.FindAsync(id);
        if (item is null) return NotFound();
        item.BadgeText = model.BadgeText;
        item.TeksArab = model.TeksArab;
        item.Judul = model.Judul;
        item.Deskripsi = model.Deskripsi;
        item.Cta1Teks = model.Cta1Teks;
        item.Cta1Url = model.Cta1Url;
        item.Cta2Teks = model.Cta2Teks;
        item.Cta2Url = model.Cta2Url;
        item.BackgroundFile = model.BackgroundFile;
        item.IsActive = model.IsActive;
        item.Urutan = model.Urutan;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.HeroSections.FindAsync(id);
        if (item is null) return NotFound();
        db.HeroSections.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
