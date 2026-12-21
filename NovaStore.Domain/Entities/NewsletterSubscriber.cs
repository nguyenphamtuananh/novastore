namespace NovaStore.Domain.Entities;

public class NewsletterSubscriber
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public DateTime SubscribedAt { get; set; } = DateTime.UtcNow;
    public bool IsSyncedToMailChimp { get; set; }
    public string? MailChimpStatus { get; set; }
}
