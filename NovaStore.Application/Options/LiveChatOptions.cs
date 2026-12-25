namespace NovaStore.Application.Options;

public class LiveChatOptions
{
    public const string SectionName = "LiveChat";
    public string TawkPropertyId { get; set; } = string.Empty;
    public string TawkWidgetId { get; set; } = string.Empty;
    public string FacebookPageId { get; set; } = string.Empty;
    public string ZaloOaId { get; set; } = string.Empty;
    public string ZaloPhone { get; set; } = string.Empty;

    public bool HasTawkTo =>
        IsRealValue(TawkPropertyId) && IsRealValue(TawkWidgetId);

    public bool HasMessenger =>
        IsRealValue(FacebookPageId) &&
        !FacebookPageId.Trim().Contains(' ') &&
        !FacebookPageId.Trim().Contains('/') &&
        FacebookPageId.Trim().Length >= 3;

    public bool HasZaloOa =>
        IsRealValue(ZaloOaId) && ZaloOaId.All(char.IsDigit) && ZaloOaId.Length >= 5;

    public bool HasZaloPhone
    {
        get
        {
            if (!IsRealValue(ZaloPhone)) return false;
            var digits = new string(ZaloPhone.Where(char.IsDigit).ToArray());
            if (digits.Length < 9 || digits.Length > 12) return false;
            return digits != "0900000000" && digits != "0123456789" && digits != "0000000000";
        }
    }

    public bool HasZalo => HasZaloOa || HasZaloPhone;

    private static bool IsRealValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var v = value.Trim();
        return !v.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) &&
               !v.StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase) &&
               !v.Equals("demo", StringComparison.OrdinalIgnoreCase);
    }
}
