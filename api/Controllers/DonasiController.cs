using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DonasiController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<DonasiSetting>> Get()
    {
        var setting = await db.DonasiSettings.AsNoTracking().FirstOrDefaultAsync();
        return setting is null ? NotFound() : setting;
    }

    [HttpPut]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Update(DonasiSetting model)
    {
        var setting = await db.DonasiSettings.FirstOrDefaultAsync();
        if (setting is null)
        {
            model.UpdatedAt = DateTimeOffset.UtcNow;
            db.DonasiSettings.Add(model);
        }
        else
        {
            setting.Judul = model.Judul;
            setting.Deskripsi = model.Deskripsi;
            setting.QrisFile = model.QrisFile;
            setting.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync();
        return NoContent();
    }
}
