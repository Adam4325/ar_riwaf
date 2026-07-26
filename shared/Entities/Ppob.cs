namespace AlRiwaf.Data.Entities;

public static class PpobCategories
{
    public const string TokenPln = "TokenPLN";
}

public static class PpobProviders
{
    public const string Digiflazz = "Digiflazz";
    public const string Stub = "Stub";
}

public static class PpobTxStatuses
{
    public const string Pending = "Pending";
    public const string Success = "Success";
    public const string Failed = "Failed";
}

public class PpobProduct
{
    public int Id { get; set; }
    public string Category { get; set; } = PpobCategories.TokenPln;
    public string Brand { get; set; } = "PLN";
    public string BuyerSkuCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Nominal { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellPrice { get; set; }
    public string Provider { get; set; } = PpobProviders.Digiflazz;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class PpobTransaction
{
    public long Id { get; set; }
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public int ProductId { get; set; }
    public PpobProduct Product { get; set; } = null!;
    public string CustomerNo { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string MeterNo { get; set; } = string.Empty;
    public string SegmentPower { get; set; } = string.Empty;
    public string RefId { get; set; } = string.Empty;
    public string Status { get; set; } = PpobTxStatuses.Pending;
    public decimal CostPrice { get; set; }
    public decimal SellPrice { get; set; }
    public string? Sn { get; set; }
    public string? ProviderMessage { get; set; }
    public string? RawResponse { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public static class InboxTypes
{
    public const string PpobReceipt = "PpobReceipt";
    public const string WalletTopUp = "WalletTopUp";
    public const string System = "System";
}

public class InboxMessage
{
    public long Id { get; set; }
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public string Type { get; set; } = InboxTypes.System;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? RefType { get; set; }
    public string? RefId { get; set; }
    public string? PayloadJson { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
