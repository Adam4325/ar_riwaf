namespace AlRiwaf.Data.Entities;

public class Wallet
{
    public int Id { get; set; }
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public decimal Balance { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<WalletLedger> Ledgers { get; set; } = new List<WalletLedger>();
}

public static class WalletLedgerTypes
{
    public const string Credit = "Credit";
    public const string Debit = "Debit";
}

public static class WalletRefTypes
{
    public const string TopUp = "TopUp";
    public const string PpobPurchase = "PpobPurchase";
    public const string PpobRefund = "PpobRefund";
    public const string Adjust = "Adjust";
}

public class WalletLedger
{
    public long Id { get; set; }
    public int WalletId { get; set; }
    public Wallet Wallet { get; set; } = null!;
    public string Type { get; set; } = WalletLedgerTypes.Credit;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string RefType { get; set; } = string.Empty;
    public string? RefId { get; set; }
    public string Note { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public static class TopUpStatuses
{
    public const string Pending = "Pending";
    public const string Paid = "Paid";
    public const string Expired = "Expired";
    public const string Cancelled = "Cancelled";
}

public class WalletTopUp
{
    public long Id { get; set; }
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public decimal Amount { get; set; }
    public string VaNumber { get; set; } = string.Empty;
    public string BankCode { get; set; } = "BSI";
    public string Status { get; set; } = TopUpStatuses.Pending;
    public string? ExternalRef { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
