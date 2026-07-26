using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Ppob")]
public class AdminPpobController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "PPOB Token PLN";
        ViewData["Subtitle"] = "Margin produk & monitor transaksi";
        ViewBag.CanEdit = CanEdit;

        var products = await db.PpobProducts.AsNoTracking()
            .Where(p => p.Category == PpobCategories.TokenPln)
            .OrderBy(p => p.Nominal)
            .ToListAsync();

        var txs = await db.PpobTransactions.AsNoTracking()
            .Include(t => t.Product)
            .Include(t => t.AppUser)
            .OrderByDescending(t => t.CreatedAt)
            .Take(50)
            .ToListAsync();

        var topUps = await db.WalletTopUps.AsNoTracking()
            .Include(t => t.AppUser)
            .OrderByDescending(t => t.CreatedAt)
            .Take(30)
            .ToListAsync();

        return View("~/Views/Admin/Ppob/Index.cshtml", new AdminPpobVm(products, txs, topUps));
    }

    [HttpPost("Product/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> UpdateProduct(int id, decimal sellPrice, decimal costPrice, string buyerSkuCode, bool isActive)
    {
        var p = await db.PpobProducts.FindAsync(id);
        if (p is null) return NotFound();
        if (sellPrice < costPrice)
        {
            TempData["Success"] = "Harga jual harus ≥ harga modal.";
            return RedirectToAction(nameof(Index));
        }

        p.SellPrice = sellPrice;
        p.CostPrice = costPrice;
        p.BuyerSkuCode = buyerSkuCode.Trim();
        p.IsActive = isActive;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = $"Produk {p.Name} diperbarui.";
        return RedirectToAction(nameof(Index));
    }
}

public record AdminPpobVm(
    List<PpobProduct> Products,
    List<PpobTransaction> Transactions,
    List<WalletTopUp> TopUps);
