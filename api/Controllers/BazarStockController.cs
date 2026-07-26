using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/bazar/stock")]
public class BazarStockController(AppDbContext db) : ControllerBase
{
    public record StockInRequest(int ProductId, int Qty, string? Note);
    public record StockAdjustRequest(int ProductId, int NewStok, string? Note);

    [HttpGet("me")]
    public async Task<IActionResult> List()
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var items = await db.Products.AsNoTracking()
            .Where(p => p.ShopId == shop.Id)
            .OrderBy(p => p.Nama)
            .Select(p => new { p.Id, p.Nama, p.Stok, p.Harga, p.IsActive, p.ImageFile })
            .ToListAsync();
        return Ok(items);
    }

    [HttpPost("me/in")]
    public async Task<IActionResult> StockIn([FromBody] StockInRequest request)
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });
        if (request.Qty <= 0) return BadRequest(new { message = "Qty harus > 0." });

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId && p.ShopId == shop.Id);
        if (product is null) return NotFound();

        product.Stok += request.Qty;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        db.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            ShopId = shop.Id,
            Tipe = StockMovementTypes.In,
            Qty = request.Qty,
            Note = request.Note?.Trim() ?? "Tambah stok",
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return Ok(product);
    }

    [HttpPost("me/adjust")]
    public async Task<IActionResult> Adjust([FromBody] StockAdjustRequest request)
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });
        if (request.NewStok < 0) return BadRequest(new { message = "Stok tidak boleh negatif." });

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId && p.ShopId == shop.Id);
        if (product is null) return NotFound();

        var delta = request.NewStok - product.Stok;
        product.Stok = request.NewStok;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        db.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            ShopId = shop.Id,
            Tipe = StockMovementTypes.Adjust,
            Qty = delta,
            Note = request.Note?.Trim() ?? "Koreksi stok",
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return Ok(product);
    }

    [HttpGet("me/movements")]
    public async Task<IActionResult> Movements([FromQuery] int page = 1, [FromQuery] int pageSize = 30)
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 30;

        var query = db.StockMovements.AsNoTracking()
            .Where(m => m.ShopId == shop.Id)
            .OrderByDescending(m => m.CreatedAt);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new
            {
                m.Id, m.ProductId, ProductName = m.Product.Nama,
                m.Tipe, m.Qty, m.Note, m.RefOrderId, m.CreatedAt
            })
            .ToListAsync();

        return Ok(new { page, pageSize, totalItems = total, items });
    }

    private async Task<Shop?> GetApprovedShopAsync()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return null;
        return await db.Shops.FirstOrDefaultAsync(s =>
            s.OwnerUserId == userId.Value && s.Status == ShopStatuses.Approved);
    }
}
