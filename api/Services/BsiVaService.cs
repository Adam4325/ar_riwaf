using System.Security.Cryptography;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Services;

/// <summary>
/// Stub BSI VA untuk Development. Production: ganti dengan API VA BSI resmi.
/// </summary>
public class BsiVaService(AppDbContext db, IConfiguration config, WalletService wallets, ILogger<BsiVaService> logger)
{
    public async Task<WalletTopUp> CreateTopUpAsync(int appUserId, decimal amount, CancellationToken ct = default)
    {
        if (amount < 10000) throw new InvalidOperationException("Minimal top-up Rp10.000.");
        if (amount > 10_000_000) throw new InvalidOperationException("Maksimal top-up Rp10.000.000.");

        await wallets.GetOrCreateAsync(appUserId, ct);

        var prefix = config["BsiVa:Prefix"] ?? "8808";
        var va = $"{prefix}{appUserId:D6}{RandomNumberGenerator.GetInt32(100000, 999999)}";
        var topUp = new WalletTopUp
        {
            AppUserId = appUserId,
            Amount = decimal.Round(amount, 0),
            VaNumber = va,
            BankCode = "BSI",
            Status = TopUpStatuses.Pending,
            ExternalRef = Guid.NewGuid().ToString("N"),
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(3),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.WalletTopUps.Add(topUp);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("BSI VA stub created {Va} amount {Amount} user {UserId}", va, amount, appUserId);
        return topUp;
    }

    public async Task<(bool Ok, string Message)> MarkPaidAsync(string vaNumber, string? externalRef, CancellationToken ct = default)
    {
        var topUp = await db.WalletTopUps.FirstOrDefaultAsync(t => t.VaNumber == vaNumber, ct);
        if (topUp is null) return (false, "VA tidak ditemukan.");
        if (topUp.Status == TopUpStatuses.Paid) return (true, "Sudah dibayar.");
        if (topUp.ExpiresAt < DateTimeOffset.UtcNow)
        {
            topUp.Status = TopUpStatuses.Expired;
            await db.SaveChangesAsync(ct);
            return (false, "VA sudah kedaluwarsa.");
        }

        topUp.Status = TopUpStatuses.Paid;
        topUp.PaidAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(externalRef))
            topUp.ExternalRef = externalRef;

        var (ok, msg, _) = await wallets.CreditAsync(
            topUp.AppUserId, topUp.Amount, WalletRefTypes.TopUp, topUp.Id.ToString(),
            $"Top-up BSI VA {topUp.VaNumber}", ct);

        if (!ok) return (false, msg);

        db.InboxMessages.Add(new InboxMessage
        {
            AppUserId = topUp.AppUserId,
            Type = InboxTypes.WalletTopUp,
            Title = "Top-up berhasil",
            Body = $"Saldo bertambah Rp {topUp.Amount:N0} via BSI VA {topUp.VaNumber}.",
            RefType = WalletRefTypes.TopUp,
            RefId = topUp.Id.ToString(),
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return (true, "Top-up berhasil.");
    }
}
