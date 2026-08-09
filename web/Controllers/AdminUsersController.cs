using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Users")]
public class AdminUsersController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        var paged = await db.Users.OrderBy(u => u.Username).ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/Users/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create() =>
        View("~/Views/Admin/Users/Form.cshtml", new UserFormViewModel { LevelAkses = AccessLevels.View, IsActive = true });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (await db.Users.AnyAsync(u => u.Username == model.Username))
        {
            ModelState.AddModelError(nameof(model.Username), "Username sudah dipakai.");
            return View("~/Views/Admin/Users/Form.cshtml", model);
        }

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Password wajib diisi.");
            return View("~/Views/Admin/Users/Form.cshtml", model);
        }

        var now = DateTimeOffset.UtcNow;
        db.Users.Add(new User
        {
            Username = model.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
            NamaLengkap = model.NamaLengkap,
            LevelAkses = model.LevelAkses,
            IsActive = model.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Pengguna ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        return View("~/Views/Admin/Users/Form.cshtml", new UserFormViewModel
        {
            Id = user.Id,
            Username = user.Username,
            NamaLengkap = user.NamaLengkap,
            LevelAkses = user.LevelAkses,
            IsActive = user.IsActive
        });
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        if (await db.Users.AnyAsync(u => u.Username == model.Username && u.Id != id))
        {
            ModelState.AddModelError(nameof(model.Username), "Username sudah dipakai.");
            return View("~/Views/Admin/Users/Form.cshtml", model);
        }

        user.Username = model.Username;
        user.NamaLengkap = model.NamaLengkap;
        user.LevelAkses = model.LevelAkses;
        user.IsActive = model.IsActive;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        if (!string.IsNullOrWhiteSpace(model.Password))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);

        await db.SaveChangesAsync();
        TempData["Success"] = "Pengguna diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is not null)
        {
            db.Users.Remove(user);
            await db.SaveChangesAsync();
            TempData["Success"] = "Pengguna dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
