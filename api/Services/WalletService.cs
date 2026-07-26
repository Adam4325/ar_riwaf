using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Services;

public class WalletService(AppDbContext db)
{
    public async Task<Wallet> GetOrCreateAsync(int appUserId, CancellationToken ct = default)
    {
        var wallet = await db.Wallets.FirstOrDefaultAsync(w => w.AppUserId == appUserId, ct);
        if (wallet is not null) return wallet;

        wallet = new Wallet
        {
            AppUserId = appUserId,
            Balance = 0,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Wallets.Add(wallet);
        await db.SaveChangesAsync(ct);
        return wallet;
    }

    public async Task<(bool Ok, string Message, Wallet? Wallet)> CreditAsync(
        int appUserId, decimal amount, string refType, string refId, string note, CancellationToken ct = default)
    {
        if (amount <= 0) return (false, "Nominal kredit tidak valid.", null);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var wallet = await GetOrCreateAsync(appUserId, ct);
        wallet = await db.Wallets.FirstAsync(w => w.Id == wallet.Id, ct);

        var dup = await db.WalletLedgers.AnyAsync(l =>
            l.WalletId == wallet.Id && l.RefType == refType && l.RefId == refId && l.Type == WalletLedgerTypes.Credit, ct);
        if (dup)
        {
            await tx.CommitAsync(ct);
            return (true, "Sudah dikredit (idempotent).", wallet);
        }

        wallet.Balance += amount;
        wallet.UpdatedAt = DateTimeOffset.UtcNow;
        db.WalletLedgers.Add(new WalletLedger
        {
            WalletId = wallet.Id,
            Type = WalletLedgerTypes.Credit,
            Amount = amount,
            BalanceAfter = wallet.Balance,
            RefType = refType,
            RefId = refId,
            Note = note,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (true, "OK", wallet);
    }

    public async Task<(bool Ok, string Message, Wallet? Wallet)> DebitAsync(
        int appUserId, decimal amount, string refType, string refId, string note, CancellationToken ct = default)
    {
        if (amount <= 0) return (false, "Nominal debit tidak valid.", null);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var wallet = await db.Wallets.FirstOrDefaultAsync(w => w.AppUserId == appUserId, ct);
        if (wallet is null)
            return (false, "Saldo tidak cukup.", null);

        var dup = await db.WalletLedgers.AnyAsync(l =>
            l.WalletId == wallet.Id && l.RefType == refType && l.RefId == refId && l.Type == WalletLedgerTypes.Debit, ct);
        if (dup)
        {
            await tx.CommitAsync(ct);
            return (true, "Sudah didebit (idempotent).", wallet);
        }

        if (wallet.Balance < amount)
        {
            await tx.RollbackAsync(ct);
            return (false, "Saldo tidak cukup.", wallet);
        }

        wallet.Balance -= amount;
        wallet.UpdatedAt = DateTimeOffset.UtcNow;
        db.WalletLedgers.Add(new WalletLedger
        {
            WalletId = wallet.Id,
            Type = WalletLedgerTypes.Debit,
            Amount = amount,
            BalanceAfter = wallet.Balance,
            RefType = refType,
            RefId = refId,
            Note = note,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (true, "OK", wallet);
    }
}
