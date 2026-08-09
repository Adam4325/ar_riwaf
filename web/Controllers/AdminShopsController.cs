using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Shops")]
public class AdminShopsController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] string? status, [FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        ViewBag.StatusFilter = status;

        var query = db.Shops.AsNoTracking()
            .Include(s => s.Owner)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(s => s.Status == status);

        var paged = await query
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new ShopListItem(
                s.Id, s.NamaToko, s.Alamat, s.Status, s.CatatanAdmin,
                s.Owner.NamaLengkap, s.Owner.Username, s.Owner.Telepon,
                s.Products.Count, s.CreatedAt))
            .ToPagedAsync(page);
        this.SetPager(paged);

        return View("~/Views/Admin/Shops/Index.cshtml", paged.Items);
    }

    [HttpGet("Detail/{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var shop = await db.Shops.AsNoTracking()
            .Include(s => s.Owner)
            .Include(s => s.Products)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (shop is null) return NotFound();
        return View("~/Views/Admin/Shops/Detail.cshtml", shop);
    }

    [HttpPost("Approve/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Approve(int id)
    {
        var shop = await db.Shops.Include(s => s.Owner).FirstOrDefaultAsync(s => s.Id == id);
        if (shop is null) return NotFound();

        shop.Status = ShopStatuses.Approved;
        shop.CatatanAdmin = null;
        shop.UpdatedAt = DateTimeOffset.UtcNow;
        if (shop.Owner.Role != AppUserRoles.Seller)
        {
            shop.Owner.Role = AppUserRoles.Seller;
            shop.Owner.UpdatedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync();
        TempData["Success"] = $"Toko \"{shop.NamaToko}\" disetujui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Reject/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Reject(int id, string? catatanAdmin)
    {
        var shop = await db.Shops.FindAsync(id);
        if (shop is null) return NotFound();

        shop.Status = ShopStatuses.Rejected;
        shop.CatatanAdmin = catatanAdmin?.Trim();
        shop.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Toko \"{shop.NamaToko}\" ditolak.";
        return RedirectToAction(nameof(Index));
    }

    public record ShopListItem(
        int Id, string NamaToko, string Alamat, string Status, string? CatatanAdmin,
        string OwnerName, string OwnerUsername, string OwnerPhone,
        int ProductCount, DateTimeOffset CreatedAt);
}
