using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/wallet")]
public class WalletController(AppDbContext db, WalletService wallets, BsiVaService bsiVa) : ControllerBase
{
    public record TopUpRequest(decimal Amount);

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        var wallet = await wallets.GetOrCreateAsync(userId.Value, ct);
        return Ok(new { balance = wallet.Balance, updatedAt = wallet.UpdatedAt });
    }

    [HttpGet("ledgers")]
    public async Task<IActionResult> Ledgers([FromQuery] int take = 30, CancellationToken ct = default)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        var wallet = await wallets.GetOrCreateAsync(userId.Value, ct);
        take = Math.Clamp(take, 1, 100);
        var items = await db.WalletLedgers.AsNoTracking()
            .Where(l => l.WalletId == wallet.Id)
            .OrderByDescending(l => l.CreatedAt)
            .Take(take)
            .Select(l => new
            {
                l.Id, l.Type, l.Amount, l.BalanceAfter, l.RefType, l.RefId, l.Note, l.CreatedAt
            })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("topup")]
    public async Task<IActionResult> CreateTopUp([FromBody] TopUpRequest request, CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        try
        {
            var topUp = await bsiVa.CreateTopUpAsync(userId.Value, request.Amount, ct);
            return Ok(new
            {
                topUp.Id,
                topUp.Amount,
                topUp.VaNumber,
                topUp.BankCode,
                topUp.Status,
                topUp.ExpiresAt,
                topUp.ExternalRef,
                instructions = $"Transfer tepat Rp {topUp.Amount:N0} ke VA BSI {topUp.VaNumber} sebelum {topUp.ExpiresAt:dd MMM yyyy HH:mm} UTC.",
                // Dev helper: simulate payment via POST /api/wallet/topup/{id}/simulate-pay
                simulatePath = $"/api/wallet/topup/{topUp.Id}/simulate-pay"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("topup/mine")]
    public async Task<IActionResult> MyTopUps(CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        var items = await db.WalletTopUps.AsNoTracking()
            .Where(t => t.AppUserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(20)
            .Select(t => new
            {
                t.Id, t.Amount, t.VaNumber, t.BankCode, t.Status, t.ExpiresAt, t.PaidAt, t.CreatedAt
            })
            .ToListAsync(ct);
        return Ok(items);
    }

    /// <summary>Development only: tandai VA sudah dibayar (ganti webhook BSI).</summary>
    [HttpPost("topup/{id:long}/simulate-pay")]
    public async Task<IActionResult> SimulatePay(long id, CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        var topUp = await db.WalletTopUps.FirstOrDefaultAsync(t => t.Id == id && t.AppUserId == userId, ct);
        if (topUp is null) return NotFound();

        var (ok, message) = await bsiVa.MarkPaidAsync(topUp.VaNumber, $"SIM-{Guid.NewGuid():N}"[..8], ct);
        if (!ok) return BadRequest(new { message });
        var wallet = await wallets.GetOrCreateAsync(userId.Value, ct);
        return Ok(new { message, balance = wallet.Balance });
    }
}
