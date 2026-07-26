using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/bazar/shops")]
public class BazarShopsController(AppDbContext db) : ControllerBase
{
    public record ShopApplyRequest(
        string NamaToko, string? Deskripsi, string? Alamat,
        double Latitude, double Longitude, string? LogoFile);

    public record ShopUpdateRequest(
        string NamaToko, string? Deskripsi, string? Alamat,
        double Latitude, double Longitude, string? LogoFile);

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List(
        [FromQuery] double? lat, [FromQuery] double? lng, [FromQuery] double? radiusKm)
    {
        var shops = await db.Shops.AsNoTracking()
            .Where(s => s.Status == ShopStatuses.Approved)
            .OrderBy(s => s.NamaToko)
            .Select(s => new
            {
                s.Id,
                s.NamaToko,
                s.Deskripsi,
                s.Alamat,
                s.Latitude,
                s.Longitude,
                s.LogoFile,
                ProductCount = s.Products.Count(p => p.IsActive)
            })
            .ToListAsync();

        if (lat is not null && lng is not null && radiusKm is not null && radiusKm > 0)
        {
            shops = shops
                .Select(s => new { Shop = s, Dist = HaversineKm(lat.Value, lng.Value, s.Latitude, s.Longitude) })
                .Where(x => x.Dist <= radiusKm.Value)
                .OrderBy(x => x.Dist)
                .Select(x => x.Shop)
                .ToList();
        }

        return Ok(shops);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(int id)
    {
        var shop = await db.Shops.AsNoTracking()
            .Where(s => s.Id == id && s.Status == ShopStatuses.Approved)
            .Select(s => new
            {
                s.Id,
                s.NamaToko,
                s.Deskripsi,
                s.Alamat,
                s.Latitude,
                s.Longitude,
                s.LogoFile,
                Products = s.Products.Where(p => p.IsActive).OrderBy(p => p.Nama).Select(p => new
                {
                    p.Id, p.Nama, p.Deskripsi, p.Harga, p.Stok, p.ImageFile
                }).ToList()
            })
            .FirstOrDefaultAsync();

        return shop is null ? NotFound() : Ok(shop);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();

        var shop = await db.Shops.AsNoTracking()
            .FirstOrDefaultAsync(s => s.OwnerUserId == userId.Value);
        return shop is null ? NotFound(new { message = "Belum punya toko." }) : Ok(shop);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Apply([FromBody] ShopApplyRequest request)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();

        if (await db.Shops.AnyAsync(s => s.OwnerUserId == userId.Value))
            return Conflict(new { message = "Anda sudah mengajukan / memiliki toko." });

        var user = await db.AppUsers.FindAsync(userId.Value);
        if (user is null) return Unauthorized();

        if (user.Role != AppUserRoles.Seller)
        {
            user.Role = AppUserRoles.Seller;
            user.UpdatedAt = DateTimeOffset.UtcNow;
        }

        var now = DateTimeOffset.UtcNow;
        var shop = new Shop
        {
            OwnerUserId = userId.Value,
            NamaToko = request.NamaToko.Trim(),
            Deskripsi = request.Deskripsi?.Trim() ?? string.Empty,
            Alamat = request.Alamat?.Trim() ?? string.Empty,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            LogoFile = request.LogoFile,
            Status = ShopStatuses.Pending,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Shops.Add(shop);
        await db.SaveChangesAsync();
        return Ok(shop);
    }

    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateMe([FromBody] ShopUpdateRequest request)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();

        var shop = await db.Shops.FirstOrDefaultAsync(s => s.OwnerUserId == userId.Value);
        if (shop is null) return NotFound();
        if (shop.Status != ShopStatuses.Approved)
            return BadRequest(new { message = "Toko harus Approved sebelum bisa diubah." });

        shop.NamaToko = request.NamaToko.Trim();
        shop.Deskripsi = request.Deskripsi?.Trim() ?? string.Empty;
        shop.Alamat = request.Alamat?.Trim() ?? string.Empty;
        shop.Latitude = request.Latitude;
        shop.Longitude = request.Longitude;
        if (request.LogoFile is not null) shop.LogoFile = request.LogoFile;
        shop.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Ok(shop);
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double DegreesToRadians(double deg) => deg * Math.PI / 180;
}
