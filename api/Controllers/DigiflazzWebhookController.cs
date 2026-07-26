using System.Text.Json;
using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/webhooks/digiflazz")]
public class DigiflazzWebhookController(AppDbContext db, PpobService ppob, ILogger<DigiflazzWebhookController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Callback(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var raw = await reader.ReadToEndAsync(ct);
        logger.LogInformation("Digiflazz webhook: {Raw}", raw);

        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(raw) ? "{}" : raw);
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            var refId = data.TryGetProperty("ref_id", out var r) ? r.GetString() : null;
            if (string.IsNullOrWhiteSpace(refId))
                return Ok(new { message = "ignored" });

            var tx = await db.PpobTransactions.Include(t => t.Product)
                .FirstOrDefaultAsync(t => t.RefId == refId, ct);
            if (tx is null) return Ok(new { message = "not found" });

            await ppob.RefreshStatusAsync(tx, ct);
            return Ok(new { message = "ok" });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Digiflazz webhook error");
            return Ok(new { message = "error logged" });
        }
    }
}
