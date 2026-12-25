using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Entities;
using NovaStore.Domain.Enums;

namespace NovaStore.Application.Interfaces;

public interface IOrderService
{
    Task<OperationResult<Order>> CreateOrderAsync(
        int userId,
        CheckoutViewModel checkout,
        List<CartItemDto> items,
        PaymentMethod paymentMethod,
        PaymentStatus initialPaymentStatus = PaymentStatus.Unpaid,
        string? transactionId = null,
        string? couponCode = null,
        CancellationToken ct = default);

    Task<Order?> GetByOrderCodeAsync(string orderCode, int? userId = null, CancellationToken ct = default);
    Task<Order?> GetByIdAsync(int orderId, CancellationToken ct = default);
    Task<List<Order>> GetByUserAsync(int userId, CancellationToken ct = default);
    Task<List<Order>> GetAllForAdminAsync(OrderStatusCode? status = null, CancellationToken ct = default);
    Task<OperationResult> MarkPaymentSuccessAsync(string orderCode, string transactionId, CancellationToken ct = default);
    Task<OperationResult> MarkPaymentFailedAsync(string orderCode, string? transactionId, CancellationToken ct = default);
    Task<OperationResult> UpdateStatusAsync(UpdateOrderStatusViewModel model, CancellationToken ct = default);
}

public interface IVnPayService
{
    bool IsConfigured { get; }
    string CreatePaymentUrl(Order order, string clientIpAddress, string fallbackBaseUrl);
    VnPayCallbackResultDto ProcessCallback(IDictionary<string, string> queryParameters);
}

public interface IPayPalService
{
    bool IsConfigured { get; }
    string ClientId { get; }
    decimal UsdExchangeRate { get; }
    Task<PayPalOrderCreateResultDto> CreateOrderAsync(decimal totalVnd, string referenceId, CancellationToken ct = default);
    Task<PayPalCaptureResultDto> CaptureOrderAsync(string payPalOrderId, CancellationToken ct = default);
}

public interface IStripeService
{
    bool IsConfigured { get; }
    Task<PaymentResultDto> CreateCheckoutSessionAsync(Order order, string successUrl, string cancelUrl, CancellationToken ct = default);
    Task<StripeVerifyResultDto> VerifySessionAsync(string sessionId, CancellationToken ct = default);
}

public interface IEmailMarketingService
{
    bool MailChimpConfigured { get; }
    bool SmtpConfigured { get; }
    bool BrevoConfigured { get; }
    Task<NewsletterSubscribeResult> SubscribeAsync(NewsletterSubscribeRequest request, CancellationToken ct = default);
    Task<MarketingDashboardViewModel> GetDashboardAsync(CancellationToken ct = default);
    Task<OperationResult<EmailCampaign>> SendCampaignAsync(SendCampaignViewModel model, string baseUrl, CancellationToken ct = default);
    Task<OperationResult<EmailCampaign>> SaveDraftToMailChimpAsync(SendCampaignViewModel model, string baseUrl, CancellationToken ct = default);
    Task<OperationResult> SyncBuiltInTemplatesToMailChimpAsync(string baseUrl, CancellationToken ct = default);
}

public interface IFileStorageService
{
    Task<FileUploadResult> SaveImageAsync(FileUploadRequest request, CancellationToken ct = default);
    void DeleteIfLocalUpload(string? publicUrl);
}

public interface IAdminDashboardService
{
    Task<AdminDashboardViewModel> GetDashboardAsync(CancellationToken ct = default);
}

public interface ICouponService
{
    Task<List<Coupon>> GetAllForAdminAsync(string? query = null, CancellationToken ct = default);
    Task<IReadOnlyList<OrderVoucherRule>> GetActiveVoucherRulesAsync(CancellationToken ct = default);
    Task<Coupon?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<OrderDiscountResult> EvaluateAsync(decimal subtotal, string? couponCode, CancellationToken ct = default);
    Task<OrderDiscountResult> ValidateCouponAsync(decimal subtotal, string? couponCode, CancellationToken ct = default);
    Task<OperationResult<Coupon>> CreateAsync(CouponFormViewModel model, CancellationToken ct = default);
    Task<OperationResult<Coupon>> UpdateAsync(CouponFormViewModel model, CancellationToken ct = default);
    Task<OperationResult> ToggleActiveAsync(int id, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default);
}

public interface IChatService
{
    Task<List<ChatMessageDto>> GetHistoryAsync(int userId, int take = 60, CancellationToken ct = default);
    Task<SendChatResponse> SendMessageAsync(int? userId, string message, CancellationToken ct = default);
    Task<OperationResult> ClearHistoryAsync(int userId, CancellationToken ct = default);
}
