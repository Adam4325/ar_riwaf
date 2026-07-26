using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/bazar/products")]
public class BazarProductsController(AppDbContext db) : ControllerBase
{
    public record ProductRequest(
        string Nama, string? Deskripsi, decimal Harga, int Stok,
        string? ImageFile, bool IsActive = true);

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Catalog(
        [FromQuery] int? shopId, [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 50) pageSize = 20;

        var query = db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Shop.Status == ShopStatuses.Approved);

        if (shopId is not null) query = query.Where(p => p.ShopId == shopId);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(p => p.Nama.ToLower().Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.Nama)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id, p.ShopId, ShopName = p.Shop.NamaToko,
                p.Nama, p.Deskripsi, p.Harga, p.Stok, p.ImageFile
            })
            .ToListAsync();

        return Ok(new { page, pageSize, totalItems = total, items });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> MyProducts()
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var items = await db.Products.AsNoTracking()
            .Where(p => p.ShopId == shop.Id)
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(int id)
    {
        var item = await db.Products.AsNoTracking()
            .Where(p => p.Id == id && p.IsActive && p.Shop.Status == ShopStatuses.Approved)
            .Select(p => new
            {
                p.Id,
                p.ShopId,
                ShopName = p.Shop.NamaToko,
                ShopAlamat = p.Shop.Alamat,
                ShopLatitude = p.Shop.Latitude,
                ShopLongitude = p.Shop.Longitude,
                p.Nama,
                p.Deskripsi,
                p.Harga,
                p.Stok,
                p.ImageFile
            })
            .FirstOrDefaultAsync();

        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("me")]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] ProductRequest request)
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var now = DateTimeOffset.UtcNow;
        var product = new Product
        {
            ShopId = shop.Id,
            Nama = request.Nama.Trim(),
            Deskripsi = request.Deskripsi?.Trim() ?? string.Empty,
            Harga = request.Harga,
            Stok = Math.Max(0, request.Stok),
            ImageFile = request.ImageFile,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        if (product.Stok > 0)
        {
            db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                ShopId = shop.Id,
                Tipe = StockMovementTypes.In,
                Qty = product.Stok,
                Note = "Stok awal produk",
                CreatedAt = now
            });
            await db.SaveChangesAsync();
        }

        return Ok(product);
    }

    [HttpPut("me/{id:int}")]
    [Authorize]
    public async Task<IActionResult> Update(int id, [FromBody] ProductRequest request)
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id && p.ShopId == shop.Id);
        if (product is null) return NotFound();

        product.Nama = request.Nama.Trim();
        product.Deskripsi = request.Deskripsi?.Trim() ?? string.Empty;
        product.Harga = request.Harga;
        product.ImageFile = request.ImageFile ?? product.ImageFile;
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        // Stok diubah lewat endpoint stock, bukan di sini
        await db.SaveChangesAsync();
        return Ok(product);
    }

    [HttpDelete("me/{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id && p.ShopId == shop.Id);
        if (product is null) return NotFound();
        product.IsActive = false;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<Shop?> GetApprovedShopAsync()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return null;
        return await db.Shops.FirstOrDefaultAsync(s =>
            s.OwnerUserId == userId.Value && s.Status == ShopStatuses.Approved);
    }
}
