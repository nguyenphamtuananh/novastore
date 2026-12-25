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

public class CouponFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã giảm giá.")]
    [StringLength(40, MinimumLength = 3, ErrorMessage = "Mã giảm giá phải từ 3 đến 40 ký tự.")]
    [Display(Name = "Mã giảm giá (Code)")]
    public string Code { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Mô tả tối đa 200 ký tự.")]
    [Display(Name = "Mô tả hiển thị")]
    public string? Description { get; set; }

    [Display(Name = "Loại giảm giá")]
    public bool IsPercentage { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mức giảm.")]
    [Range(typeof(decimal), "1", "100000000", ErrorMessage = "Mức giảm phải lớn hơn 0.")]
    [Display(Name = "Giá trị giảm")]
    public decimal DiscountValue { get; set; }

    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Mức giảm tối đa không hợp lệ.")]
    [Display(Name = "Giảm tối đa (VNĐ)")]
    public decimal? MaxDiscountAmount { get; set; }

    [Range(typeof(decimal), "0", "1000000000", ErrorMessage = "Đơn tối thiểu không hợp lệ.")]
    [Display(Name = "Đơn hàng tối thiểu (VNĐ)")]
    public decimal MinOrderAmount { get; set; }

    [Range(1, 1000000, ErrorMessage = "Giới hạn lượt dùng phải từ 1 trở lên.")]
    [Display(Name = "Giới hạn lượt dùng")]
    public int? UsageLimit { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày hết hạn")]
    public DateTime? ExpiresAt { get; set; }

    [Display(Name = "Đang kích hoạt")]
    public bool IsActive { get; set; } = true;
}
