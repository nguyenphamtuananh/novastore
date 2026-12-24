namespace NovaStore.Application.Options;

public class BrevoOptions
{
    public const string SectionName = "Brevo";
    public string ApiKey { get; set; } = string.Empty;
    public string FromName { get; set; } = "NovaStore";
    public string FromEmail { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !ApiKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
}
