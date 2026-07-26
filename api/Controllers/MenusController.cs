using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MenusController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<Menu>>> GetAll([FromQuery] string? tipe = null)
    {
        var q = db.Menus.AsNoTracking().Where(m => m.IsActive);
        if (!string.IsNullOrWhiteSpace(tipe))
            q = q.Where(m => m.Tipe == tipe);
        return await q.OrderBy(m => m.Urutan).ToListAsync();
    }

    [HttpPost]
    [Authorize(Policy = "CanEdit")]
    public async Task<ActionResult<Menu>> Create(Menu model)
    {
        model.CreatedAt = DateTimeOffset.UtcNow;
        model.UpdatedAt = DateTimeOffset.UtcNow;
        db.Menus.Add(model);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetAll), new { id = model.Id }, model);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Update(int id, Menu model)
    {
        var item = await db.Menus.FindAsync(id);
        if (item is null) return NotFound();
        item.Judul = model.Judul;
        item.Url = model.Url;
        item.Tipe = model.Tipe;
        item.ParentId = model.ParentId;
        item.Urutan = model.Urutan;
        item.Icon = model.Icon;
        item.IsActive = model.IsActive;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Menus.FindAsync(id);
        if (item is null) return NotFound();
        db.Menus.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
