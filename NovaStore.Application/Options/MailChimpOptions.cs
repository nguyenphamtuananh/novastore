namespace NovaStore.Application.Options;

public class MailChimpOptions
{
    public const string SectionName = "MailChimp";
    public string ApiKey { get; set; } = string.Empty;
    public string ServerPrefix { get; set; } = string.Empty;
    public string AudienceId { get; set; } = string.Empty;
    public string FromName { get; set; } = "NovaStore";
    public string ReplyTo { get; set; } = string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiKey) &&
        !string.IsNullOrWhiteSpace(ServerPrefix) &&
        !string.IsNullOrWhiteSpace(AudienceId) &&
        !ApiKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
}
