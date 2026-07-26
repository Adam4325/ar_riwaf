using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AlRiwaf.Api.Services;

public interface IDigiflazzClient
{
    bool IsConfigured { get; }
    Task<DigiflazzInquiryResult> InquiryPlnAsync(string customerNo, CancellationToken ct = default);
    Task<DigiflazzTopupResult> TopupAsync(string buyerSkuCode, string customerNo, string refId, CancellationToken ct = default);
}

public record DigiflazzInquiryResult(
    bool Ok, string Message, string CustomerNo, string MeterNo, string SubscriberId, string Name, string SegmentPower);

public record DigiflazzTopupResult(
    bool Ok, string Status, string Message, string? Sn, string Rc, decimal Price, string RawJson);

public class DigiflazzClient(HttpClient http, IConfiguration config, ILogger<DigiflazzClient> logger) : IDigiflazzClient
{
    private string Username => config["Digiflazz:Username"] ?? string.Empty;
    private string ApiKey => config["Digiflazz:ApiKey"] ?? string.Empty;
    private bool Testing => !string.Equals(config["Digiflazz:Testing"], "false", StringComparison.OrdinalIgnoreCase);

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(ApiKey);

    public async Task<DigiflazzInquiryResult> InquiryPlnAsync(string customerNo, CancellationToken ct = default)
    {
        customerNo = customerNo.Trim();
        if (!IsConfigured)
        {
            // Stub development inquiry
            return new DigiflazzInquiryResult(
                true, "OK (stub)", customerNo, customerNo, customerNo,
                "PELANGGAN DEMO PLN", "R1 / 1300");
        }

        var sign = Md5($"{Username}{ApiKey}{customerNo}");
        var body = new { username = Username, customer_no = customerNo, sign };
        var res = await http.PostAsJsonAsync("https://api.digiflazz.com/v1/inquiry-pln", body, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        logger.LogInformation("Digiflazz inquiry-pln: {Json}", json);

        using var doc = JsonDocument.Parse(json);
        var data = doc.RootElement.GetProperty("data");
        var status = data.TryGetProperty("status", out var st) ? st.GetString() ?? "" : "";
        var message = data.TryGetProperty("message", out var msg) ? msg.GetString() ?? "" : "";
        var ok = status.Equals("Sukses", StringComparison.OrdinalIgnoreCase) ||
                 (data.TryGetProperty("rc", out var rc) && rc.GetString() == "00");

        return new DigiflazzInquiryResult(
            ok, message,
            data.TryGetProperty("customer_no", out var cn) ? cn.GetString() ?? customerNo : customerNo,
            data.TryGetProperty("meter_no", out var mn) ? mn.GetString() ?? "" : "",
            data.TryGetProperty("subscriber_id", out var sid) ? sid.GetString() ?? "" : "",
            data.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
            data.TryGetProperty("segment_power", out var sp) ? sp.GetString() ?? "" : "");
    }

    public async Task<DigiflazzTopupResult> TopupAsync(string buyerSkuCode, string customerNo, string refId, CancellationToken ct = default)
    {
        if (!IsConfigured)
        {
            // Stub: generate fake 20-digit token
            var token = string.Join(" ", Enumerable.Range(0, 4).Select(_ => Random.Shared.Next(1000, 9999).ToString()));
            var raw = JsonSerializer.Serialize(new
            {
                data = new
                {
                    ref_id = refId,
                    customer_no = customerNo,
                    buyer_sku_code = buyerSkuCode,
                    status = "Sukses",
                    message = "Transaksi Sukses (stub)",
                    rc = "00",
                    sn = $"{token}/TOKEN-PLN-STUB",
                    price = 0
                }
            });
            return new DigiflazzTopupResult(true, "Success", "Transaksi Sukses (stub)", $"{token}/TOKEN-PLN-STUB", "00", 0, raw);
        }

        var sign = Md5($"{Username}{ApiKey}{refId}");
        var body = new Dictionary<string, object?>
        {
            ["username"] = Username,
            ["buyer_sku_code"] = buyerSkuCode,
            ["customer_no"] = customerNo,
            ["ref_id"] = refId,
            ["sign"] = sign
        };
        if (Testing) body["testing"] = true;

        var res = await http.PostAsJsonAsync("https://api.digiflazz.com/v1/transaction", body, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        logger.LogInformation("Digiflazz topup: {Json}", json);

        using var doc = JsonDocument.Parse(json);
        var data = doc.RootElement.GetProperty("data");
        var status = data.TryGetProperty("status", out var st) ? st.GetString() ?? "" : "";
        var message = data.TryGetProperty("message", out var msg) ? msg.GetString() ?? "" : "";
        var rc = data.TryGetProperty("rc", out var rce) ? rce.GetString() ?? "" : "";
        var sn = data.TryGetProperty("sn", out var sne) ? sne.GetString() : null;
        var price = data.TryGetProperty("price", out var pe) && pe.TryGetDecimal(out var pr) ? pr : 0;
        var ok = status.Equals("Sukses", StringComparison.OrdinalIgnoreCase) || rc == "00";
        var mapped = status.Equals("Pending", StringComparison.OrdinalIgnoreCase) ? "Pending"
            : ok ? "Success" : "Failed";

        return new DigiflazzTopupResult(ok || mapped == "Pending", mapped, message, sn, rc, price, json);
    }

    private static string Md5(string input)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
