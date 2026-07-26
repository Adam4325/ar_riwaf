using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/ppob")]
public class PpobController(AppDbContext db, PpobService ppob) : ControllerBase
{
    public record InquiryRequest(string CustomerNo);
    public record PurchaseRequest(int ProductId, string CustomerNo);

    [HttpGet("products/token-pln")]
    [AllowAnonymous]
    public async Task<IActionResult> TokenProducts(CancellationToken ct)
    {
        var items = await db.PpobProducts.AsNoTracking()
            .Where(p => p.IsActive && p.Category == PpobCategories.TokenPln)
            .OrderBy(p => p.Nominal)
            .Select(p => new
            {
                p.Id, p.Name, p.Nominal, p.SellPrice, p.BuyerSkuCode, p.Brand
            })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("pln/inquiry")]
    public async Task<IActionResult> Inquiry([FromBody] InquiryRequest request, CancellationToken ct)
    {
        if (AppUserContext.GetAppUserId(User) is null) return Unauthorized();
        var r = await ppob.InquiryPlnAsync(request.CustomerNo, ct);
        if (!r.Ok) return BadRequest(new { message = r.Message });
        return Ok(new
        {
            customerNo = r.CustomerNo,
            meterNo = r.MeterNo,
            subscriberId = r.SubscriberId,
            name = r.Name,
            segmentPower = r.SegmentPower,
            message = r.Message
        });
    }

    [HttpPost("pln/purchase")]
    public async Task<IActionResult> Purchase([FromBody] PurchaseRequest request, CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var (ok, message, tx) = await ppob.PurchaseTokenAsync(userId.Value, request.ProductId, request.CustomerNo, ct);
        if (tx is null) return BadRequest(new { message });

        var dto = await MapTx(tx.Id, ct);
        if (!ok) return BadRequest(new { message, transaction = dto });
        return Ok(new { message, transaction = dto });
    }

    [HttpGet("transactions/mine")]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        var items = await db.PpobTransactions.AsNoTracking()
            .Include(t => t.Product)
            .Where(t => t.AppUserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(40)
            .Select(t => new
            {
                t.Id, t.RefId, t.Status, t.CustomerNo, t.CustomerName, t.MeterNo, t.SegmentPower,
                t.Sn, t.SellPrice, t.ProviderMessage, t.CreatedAt,
                productName = t.Product.Name, nominal = t.Product.Nominal
            })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("transactions/{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        var tx = await db.PpobTransactions.Include(t => t.Product)
            .FirstOrDefaultAsync(t => t.Id == id && t.AppUserId == userId, ct);
        if (tx is null) return NotFound();

        if (tx.Status == PpobTxStatuses.Pending)
            await ppob.RefreshStatusAsync(tx, ct);

        return Ok(await MapTx(id, ct));
    }

    private async Task<object?> MapTx(long id, CancellationToken ct)
    {
        var t = await db.PpobTransactions.AsNoTracking()
            .Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return null;
        var token = string.IsNullOrWhiteSpace(t.Sn) ? null : t.Sn.Split('/')[0].Trim();
        return new
        {
            t.Id, t.RefId, t.Status, t.CustomerNo, t.CustomerName, t.MeterNo, t.SegmentPower,
            t.Sn, token,
            t.SellPrice, t.CostPrice, t.ProviderMessage, t.CreatedAt, t.UpdatedAt,
            productName = t.Product.Name, nominal = t.Product.Nominal
        };
    }
}
