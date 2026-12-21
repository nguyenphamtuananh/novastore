namespace NovaStore.Application.Options;

public class StripeOptions
{
    public const string SectionName = "Stripe";
    public string PublishableKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string Currency { get; set; } = "vnd";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SecretKey) &&
        !SecretKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
}
