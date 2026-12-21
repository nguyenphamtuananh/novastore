namespace NovaStore.Application.Options;

public class PayPalOptions
{
    public const string SectionName = "PayPal";
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string Mode { get; set; } = "Sandbox";
    public decimal UsdExchangeRate { get; set; } = 25000m;

    public string BaseUrl =>
        string.Equals(Mode, "Live", StringComparison.OrdinalIgnoreCase)
            ? "https://api-m.paypal.com"
            : "https://api-m.sandbox.paypal.com";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret) &&
        !ClientId.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) &&
        !ClientSecret.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
}
