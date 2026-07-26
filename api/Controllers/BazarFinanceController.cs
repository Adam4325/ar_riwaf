using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/bazar/finance")]
public class BazarFinanceController(AppDbContext db) : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> Report([FromQuery] DateOnly? start, [FromQuery] DateOnly? end)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();

        var shop = await db.Shops.FirstOrDefaultAsync(s =>
            s.OwnerUserId == userId.Value && s.Status == ShopStatuses.Approved);
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var startDt = (start ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30)))
            .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endDt = (end ?? DateOnly.FromDateTime(DateTime.UtcNow))
            .ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var orders = await db.Orders.AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Where(o => o.ShopId == shop.Id
                        && o.Status == OrderStatuses.Selesai
                        && o.UpdatedAt >= startDt
                        && o.UpdatedAt <= endDt)
            .ToListAsync();

        var daily = orders
            .GroupBy(o => DateOnly.FromDateTime(o.UpdatedAt.UtcDateTime))
            .OrderBy(g => g.Key)
            .Select(g => new { date = g.Key, orderCount = g.Count(), omzet = g.Sum(x => x.Total) })
            .ToList();

        var byProduct = orders
            .SelectMany(o => o.Items)
            .GroupBy(i => new { i.ProductId, Name = i.Product.Nama })
            .Select(g => new
            {
                productId = g.Key.ProductId,
                name = g.Key.Name,
                qty = g.Sum(x => x.Qty),
                omzet = g.Sum(x => x.Qty * x.Harga)
            })
            .OrderByDescending(x => x.omzet)
            .ToList();

        return Ok(new
        {
            shopId = shop.Id,
            shopName = shop.NamaToko,
            start = DateOnly.FromDateTime(startDt),
            end = DateOnly.FromDateTime(endDt),
            orderCount = orders.Count,
            omzet = orders.Sum(o => o.Total),
            daily,
            byProduct
        });
    }
}
