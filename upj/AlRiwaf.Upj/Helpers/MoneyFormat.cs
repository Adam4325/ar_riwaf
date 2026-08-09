using System.Globalization;

namespace AlRiwaf.Upj.Helpers;

public static class MoneyFormat
{
    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    public static string Rp(decimal value) => value.ToString("C0", Id);

    public static bool TryParse(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var cleaned = text.Replace("Rp", "", StringComparison.OrdinalIgnoreCase)
            .Replace(".", "")
            .Replace(",", ".")
            .Trim();
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
