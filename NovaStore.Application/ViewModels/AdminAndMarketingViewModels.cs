using System.ComponentModel.DataAnnotations;
using NovaStore.Domain.Entities;
using NovaStore.Domain.Enums;

namespace NovaStore.Application.ViewModels;

public class NewsletterSubscribeRequest
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(120)]
    public string? FullName { get; set; }
}

public class NewsletterSubscribeResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool SyncedToMailChimp { get; set; }
}

public class SendCampaignViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên chiến dịch.")]
    [StringLength(150)]
    [Display(Name = "Tên chiến dịch")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề email.")]
    [StringLength(200)]
    [Display(Name = "Tiêu đề email (Subject)")]
    public string Subject { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Văn bản xem trước (Preview Text)")]
    public string? PreviewText { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập nội dung HTML email.")]
    [Display(Name = "Nội dung HTML")]
    public string HtmlContent { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Kênh gửi")]
    public EmailChannel Channel { get; set; } = EmailChannel.Smtp;
}

public class MarketingDashboardViewModel
{
    public bool MailChimpConfigured { get; set; }
    public bool SmtpConfigured { get; set; }
    public bool BrevoConfigured { get; set; }
    public List<NewsletterSubscriber> Subscribers { get; set; } = [];
    public List<EmailCampaign> Campaigns { get; set; } = [];
    public SendCampaignViewModel NewCampaign { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public int TotalProducts { get; set; }
    public int TotalCategories { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalSubscribers { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<Order> RecentOrders { get; set; } = [];
    public List<Product> LowStockProducts { get; set; } = [];
}

public class UpdateOrderStatusViewModel
{
    public int OrderId { get; set; }
    public OrderStatusCode OrderStatus { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public string? TransactionId { get; set; }
}
