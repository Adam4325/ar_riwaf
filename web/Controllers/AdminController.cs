using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin")]
public class AdminController(AppDbContext db) : Controller
{
    protected bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    protected void SetCanEdit() => ViewBag.CanEdit = CanEdit;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        SetCanEdit();
        ViewBag.UserCount = await db.Users.CountAsync();
        ViewBag.ProgramCount = await db.Programs.CountAsync(p => p.IsActive);
        ViewBag.MenuCount = await db.Menus.CountAsync(m => m.IsActive);
        ViewBag.KasCount = await db.LaporanKas.CountAsync();
        ViewBag.Setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync();
        return View();
    }
}
