using System.Text.Json;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Services;

public class PpobService(
    AppDbContext db,
    IDigiflazzClient digiflazz,
    WalletService wallets,
    ILogger<PpobService> logger)
{
    public async Task<DigiflazzInquiryResult> InquiryPlnAsync(string customerNo, CancellationToken ct = default) =>
        await digiflazz.InquiryPlnAsync(customerNo, ct);

    public async Task<(bool Ok, string Message, PpobTransaction? Tx)> PurchaseTokenAsync(
        int appUserId, int productId, string customerNo, CancellationToken ct = default)
    {
        customerNo = customerNo.Trim();
        if (string.IsNullOrWhiteSpace(customerNo) || customerNo.Length < 8)
            return (false, "Nomor meter / IDPEL tidak valid.", null);

        var product = await db.PpobProducts.FirstOrDefaultAsync(p =>
            p.Id == productId && p.IsActive && p.Category == PpobCategories.TokenPln, ct);
        if (product is null) return (false, "Produk token tidak ditemukan.", null);

        var inquiry = await digiflazz.InquiryPlnAsync(customerNo, ct);
        if (!inquiry.Ok)
            return (false, string.IsNullOrWhiteSpace(inquiry.Message) ? "Inquiry PLN gagal." : inquiry.Message, null);

        var refId = $"PLN{DateTimeOffset.UtcNow:yyyyMMddHHmmss}{appUserId}{Random.Shared.Next(100, 999)}";
        var (debitOk, debitMsg, _) = await wallets.DebitAsync(
            appUserId, product.SellPrice, WalletRefTypes.PpobPurchase, refId,
            $"Token PLN {product.Name} · {customerNo}", ct);
        if (!debitOk) return (false, debitMsg, null);

        var tx = new PpobTransaction
        {
            AppUserId = appUserId,
            ProductId = product.Id,
            CustomerNo = inquiry.CustomerNo,
            CustomerName = inquiry.Name,
            MeterNo = inquiry.MeterNo,
            SegmentPower = inquiry.SegmentPower,
            RefId = refId,
            Status = PpobTxStatuses.Pending,
            CostPrice = product.CostPrice,
            SellPrice = product.SellPrice,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.PpobTransactions.Add(tx);
        await db.SaveChangesAsync(ct);

        DigiflazzTopupResult result;
        try
        {
            result = await digiflazz.TopupAsync(product.BuyerSkuCode, customerNo, refId, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Digiflazz topup error ref {RefId}", refId);
            await RefundAsync(appUserId, product.SellPrice, refId, "Error provider", ct);
            tx.Status = PpobTxStatuses.Failed;
            tx.ProviderMessage = "Gagal menghubungi provider.";
            tx.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return (false, tx.ProviderMessage, tx);
        }

        tx.RawResponse = result.RawJson;
        tx.ProviderMessage = result.Message;
        tx.Sn = result.Sn;
        tx.UpdatedAt = DateTimeOffset.UtcNow;

        if (result.Status == "Pending")
        {
            tx.Status = PpobTxStatuses.Pending;
            await db.SaveChangesAsync(ct);
            await AddInboxAsync(tx, "Transaksi Token PLN diproses",
                $"Pesanan {product.Name} untuk {inquiry.Name} sedang diproses. Ref {refId}.", ct);
            return (true, "Transaksi pending. Cek inbox/status.", tx);
        }

        if (!result.Ok || result.Status == "Failed")
        {
            await RefundAsync(appUserId, product.SellPrice, refId, "Refund gagal Digiflazz", ct);
            tx.Status = PpobTxStatuses.Failed;
            await db.SaveChangesAsync(ct);
            await AddInboxAsync(tx, "Token PLN gagal",
                $"Pembelian gagal: {result.Message}. Saldo dikembalikan.", ct);
            return (false, result.Message, tx);
        }

        tx.Status = PpobTxStatuses.Success;
        await db.SaveChangesAsync(ct);

        var tokenPart = ExtractToken(result.Sn);
        await AddInboxAsync(tx, "Token PLN berhasil",
            $"Token: {tokenPart}\nPelanggan: {inquiry.Name}\nIDPEL: {customerNo}\nProduk: {product.Name}\nBayar: Rp {product.SellPrice:N0}\nRef: {refId}",
            ct, includePayload: true);

        return (true, "Sukses", tx);
    }

    public async Task RefreshStatusAsync(PpobTransaction tx, CancellationToken ct = default)
    {
        if (tx.Status != PpobTxStatuses.Pending) return;
        var result = await digiflazz.TopupAsync(tx.Product.BuyerSkuCode, tx.CustomerNo, tx.RefId, ct);
        tx.RawResponse = result.RawJson;
        tx.ProviderMessage = result.Message;
        tx.Sn = result.Sn ?? tx.Sn;
        tx.UpdatedAt = DateTimeOffset.UtcNow;

        if (result.Status == "Pending") 
        {
            await db.SaveChangesAsync(ct);
            return;
        }

        if (result.Ok && result.Status == "Success")
        {
            tx.Status = PpobTxStatuses.Success;
            await db.SaveChangesAsync(ct);
            await AddInboxAsync(tx, "Token PLN berhasil",
                $"Token: {ExtractToken(tx.Sn)}\nPelanggan: {tx.CustomerName}\nRef: {tx.RefId}", ct, true);
            return;
        }

        await RefundAsync(tx.AppUserId, tx.SellPrice, tx.RefId, "Refund setelah gagal/pending", ct);
        tx.Status = PpobTxStatuses.Failed;
        await db.SaveChangesAsync(ct);
    }

    private async Task RefundAsync(int appUserId, decimal amount, string refId, string note, CancellationToken ct)
    {
        await wallets.CreditAsync(appUserId, amount, WalletRefTypes.PpobRefund, refId, note, ct);
    }

    private async Task AddInboxAsync(PpobTransaction tx, string title, string body, CancellationToken ct, bool includePayload = false)
    {
        string? payload = null;
        if (includePayload)
        {
            payload = JsonSerializer.Serialize(new
            {
                tx.Id, tx.RefId, tx.Sn, tx.CustomerNo, tx.CustomerName,
                tx.MeterNo, tx.SegmentPower, tx.SellPrice, tx.Status, product = tx.ProductId
            });
        }

        db.InboxMessages.Add(new InboxMessage
        {
            AppUserId = tx.AppUserId,
            Type = InboxTypes.PpobReceipt,
            Title = title,
            Body = body,
            RefType = "PpobTransaction",
            RefId = tx.Id.ToString(),
            PayloadJson = payload,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }

    private static string ExtractToken(string? sn)
    {
        if (string.IsNullOrWhiteSpace(sn)) return "-";
        var part = sn.Split('/')[0].Trim();
        return string.IsNullOrWhiteSpace(part) ? sn : part;
    }
}
