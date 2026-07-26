using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProgramsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<ProgramItem>>> GetAll() =>
        await db.Programs.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Urutan).ToListAsync();

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ProgramItem>> Get(int id)
    {
        var item = await db.Programs.FindAsync(id);
        return item is null ? NotFound() : item;
    }

    [HttpPost]
    [Authorize(Policy = "CanEdit")]
    public async Task<ActionResult<ProgramItem>> Create(ProgramItem model)
    {
        model.CreatedAt = DateTimeOffset.UtcNow;
        model.UpdatedAt = DateTimeOffset.UtcNow;
        db.Programs.Add(model);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = model.Id }, model);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Update(int id, ProgramItem model)
    {
        var item = await db.Programs.FindAsync(id);
        if (item is null) return NotFound();

        item.Kategori = model.Kategori;
        item.Judul = model.Judul;
        item.Deskripsi = model.Deskripsi;
        item.IconFile = model.IconFile;
        item.Jadwal = model.Jadwal;
        item.Lokasi = model.Lokasi;
        item.Urutan = model.Urutan;
        item.IsActive = model.IsActive;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Programs.FindAsync(id);
        if (item is null) return NotFound();
        db.Programs.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
