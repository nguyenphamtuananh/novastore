using NovaStore.Domain.Enums;

namespace NovaStore.Domain.Entities;

public class EmailCampaign
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string? PreviewText { get; set; }
    public string HtmlContent { get; set; } = string.Empty;
    public EmailChannel Channel { get; set; } = EmailChannel.Smtp;
    public int RecipientCount { get; set; }
    public bool IsSuccess { get; set; }
    public string? StatusNote { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
