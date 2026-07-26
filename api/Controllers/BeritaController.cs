using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BeritaController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublished([FromQuery] int page = 1, [FromQuery] int pageSize = 6)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 50) pageSize = 6;

        var query = db.Berita.AsNoTracking()
            .Where(b => b.IsPublished)
            .OrderByDescending(b => b.CreatedAt);

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return Ok(new
        {
            page,
            pageSize,
            totalItems = total,
            totalPages = (int)Math.Ceiling(total / (double)pageSize),
            items
        });
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<Berita>> Get(int id)
    {
        var item = await db.Berita.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id && b.IsPublished);
        return item is null ? NotFound() : item;
    }

    [HttpPost]
    [Authorize(Policy = "CanEdit")]
    public async Task<ActionResult<Berita>> Create(Berita model)
    {
        var now = DateTimeOffset.UtcNow;
        model.CreatedAt = now;
        model.UpdatedAt = now;
        db.Berita.Add(model);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = model.Id }, model);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Update(int id, Berita model)
    {
        var item = await db.Berita.FindAsync(id);
        if (item is null) return NotFound();
        item.Judul = model.Judul;
        item.Ringkasan = model.Ringkasan;
        item.Isi = model.Isi;
        item.GambarFile = model.GambarFile;
        item.IsPublished = model.IsPublished;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Berita.FindAsync(id);
        if (item is null) return NotFound();
        db.Berita.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
