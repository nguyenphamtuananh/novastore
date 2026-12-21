namespace NovaStore.Application.DTOs;

public class PaymentGatewayAvailabilityDto
{
    public bool VnPayConfigured { get; set; }
    public bool PayPalConfigured { get; set; }
    public bool StripeConfigured { get; set; }
    public string PayPalClientId { get; set; } = string.Empty;
    public string PayPalCurrency { get; set; } = "USD";
    public decimal PayPalUsdExchangeRate { get; set; } = 25000m;
}

public class PaymentResultDto
{
    public bool IsSuccess { get; set; }
    public string? RedirectUrl { get; set; }
    public string? SessionId { get; set; }
    public string? TransactionId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class VnPayCallbackResultDto
{
    public bool IsValidSignature { get; set; }
    public bool IsSuccess { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string TransactionId { get; set; } = string.Empty;
    public string ResponseCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class PayPalOrderCreateResultDto
{
    public bool IsSuccess { get; set; }
    public string? PayPalOrderId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class PayPalCaptureResultDto
{
    public bool IsSuccess { get; set; }
    public string? PayPalOrderId { get; set; }
    public string? CaptureId { get; set; }
    public string? Status { get; set; }
    public string? ErrorMessage { get; set; }
}

public class StripeVerifyResultDto
{
    public bool IsPaid { get; set; }
    public string? PaymentStatus { get; set; }
    public string? SessionId { get; set; }
    public string? PaymentIntentId { get; set; }
    public string? OrderCode { get; set; }
    public string? ErrorMessage { get; set; }
}
