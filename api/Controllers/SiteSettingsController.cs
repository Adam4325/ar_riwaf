using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SiteSettingsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<SiteSetting>> Get()
    {
        var setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync();
        return setting is null ? NotFound() : setting;
    }

    [HttpPut]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Update(SiteSetting model)
    {
        var setting = await db.SiteSettings.FirstOrDefaultAsync();
        if (setting is null)
        {
            model.UpdatedAt = DateTimeOffset.UtcNow;
            db.SiteSettings.Add(model);
        }
        else
        {
            setting.NamaMasjid = model.NamaMasjid;
            setting.Tagline = model.Tagline;
            setting.Alamat = model.Alamat;
            setting.Telepon = model.Telepon;
            setting.LogoFile = model.LogoFile;
            setting.DeskripsiFooter = model.DeskripsiFooter;
            setting.LayananPengurus = model.LayananPengurus;
            setting.CopyrightText = model.CopyrightText;
            setting.KotaShalat = model.KotaShalat;
            setting.NegaraShalat = model.NegaraShalat;
            setting.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync();
        return NoContent();
    }
}
