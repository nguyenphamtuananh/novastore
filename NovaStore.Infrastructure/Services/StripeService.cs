using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NovaStore.Application.DTOs;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Domain.Entities;

namespace NovaStore.Infrastructure.Services;

public class StripeService(
    HttpClient httpClient,
    IOptions<StripeOptions> optionsAccessor,
    ILogger<StripeService> logger) : IStripeService
{
    private const string StripeApiBase = "https://api.stripe.com/v1";
    private readonly StripeOptions _options = optionsAccessor.Value;

    public bool IsConfigured => _options.IsConfigured;

    public async Task<PaymentResultDto> CreateCheckoutSessionAsync(
        Order order,
        string successUrl,
        string cancelUrl,
        CancellationToken ct = default)
    {
        if (!_options.IsConfigured)
        {
            return new PaymentResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Cổng thanh toán Stripe chưa được cấu hình khóa Sandbox."
            };
        }

        var currency = string.IsNullOrWhiteSpace(_options.Currency) ? "vnd" : _options.Currency.Trim().ToLowerInvariant();
        var formData = new List<KeyValuePair<string, string>>
        {
            new("mode", "payment"),
            new("success_url", successUrl),
            new("cancel_url", cancelUrl),
            new("client_reference_id", order.OrderCode),
            new("metadata[order_code]", order.OrderCode)
        };

        var items = order.OrderItems.ToList();
        var couponApplied = false;

        if (order.DiscountAmount > 0m)
        {
            var couponId = await TryCreateOneTimeCouponAsync(order, currency, ct);
            if (!string.IsNullOrWhiteSpace(couponId))
            {
                formData.Add(new("discounts[0][coupon]", couponId));
                couponApplied = true;
            }
        }

        if (order.DiscountAmount > 0m && !couponApplied)
        {
            // Fallback: single consolidated line item so Stripe always charges exact order.TotalAmount
            var totalMinor = FormatMinorUnitAmount(order.TotalAmount, currency);
            var label = string.IsNullOrWhiteSpace(order.CouponCode)
                ? $"Đơn hàng {order.OrderCode} (đã giảm {order.DiscountAmount:N0}đ)"
                : $"Đơn hàng {order.OrderCode} (mã {order.CouponCode}, giảm {order.DiscountAmount:N0}đ)";
            formData.Add(new("line_items[0][price_data][currency]", currency));
            formData.Add(new("line_items[0][price_data][product_data][name]", label));
            formData.Add(new("line_items[0][price_data][unit_amount]", totalMinor));
            formData.Add(new("line_items[0][quantity]", "1"));
        }
        else
        {
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                // VND is a zero-decimal currency in Stripe
                var unitAmount = FormatMinorUnitAmount(item.UnitPrice, currency);

                formData.Add(new($"line_items[{i}][price_data][currency]", currency));
                formData.Add(new($"line_items[{i}][price_data][product_data][name]", item.ProductNameSnapshot));
                formData.Add(new($"line_items[{i}][price_data][unit_amount]", unitAmount));
                formData.Add(new($"line_items[{i}][quantity]", item.Quantity.ToString(CultureInfo.InvariantCulture)));
            }
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{StripeApiBase}/checkout/sessions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.SecretKey.Trim());
        request.Content = new FormUrlEncodedContent(formData);

        using var response = await httpClient.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Stripe create checkout session failed: {StatusCode} {Body}", response.StatusCode, body);
            return new PaymentResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Không thể khởi tạo phiên thanh toán Stripe."
            };
        }

        using var doc = JsonDocument.Parse(body);
        var sessionId = doc.RootElement.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
        var checkoutUrl = doc.RootElement.TryGetProperty("url", out var urlProp) ? urlProp.GetString() : null;

        if (string.IsNullOrWhiteSpace(checkoutUrl))
        {
            return new PaymentResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Stripe không trả về đường dẫn thanh toán."
            };
        }

        return new PaymentResultDto
        {
            IsSuccess = true,
            SessionId = sessionId,
            RedirectUrl = checkoutUrl,
            TransactionId = sessionId
        };
    }

    public async Task<StripeVerifyResultDto> VerifySessionAsync(string sessionId, CancellationToken ct = default)
    {
        if (!_options.IsConfigured)
        {
            return new StripeVerifyResultDto
            {
                IsPaid = false,
                ErrorMessage = "Cổng thanh toán Stripe chưa được cấu hình."
            };
        }

        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return new StripeVerifyResultDto
            {
                IsPaid = false,
                ErrorMessage = "Thiếu mã phiên Stripe (session_id)."
            };
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{StripeApiBase}/checkout/sessions/{Uri.EscapeDataString(sessionId)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.SecretKey.Trim());

        using var response = await httpClient.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Stripe verify session failed: {StatusCode} {Body}", response.StatusCode, body);
            return new StripeVerifyResultDto
            {
                IsPaid = false,
                ErrorMessage = "Không thể xác minh trạng thái thanh toán từ Stripe."
            };
        }

        using var doc = JsonDocument.Parse(body);
        var paymentStatus = doc.RootElement.TryGetProperty("payment_status", out var psProp) ? psProp.GetString() : null;
        var paymentIntent = doc.RootElement.TryGetProperty("payment_intent", out var piProp) ? piProp.GetString() : null;
        var orderCode = doc.RootElement.TryGetProperty("client_reference_id", out var refProp) ? refProp.GetString() : null;

        var isPaid = string.Equals(paymentStatus, "paid", StringComparison.OrdinalIgnoreCase);
        return new StripeVerifyResultDto
        {
            IsPaid = isPaid,
            PaymentStatus = paymentStatus,
            SessionId = sessionId,
            PaymentIntentId = string.IsNullOrWhiteSpace(paymentIntent) ? sessionId : paymentIntent,
            OrderCode = orderCode,
            ErrorMessage = isPaid ? null : $"Thanh toán Stripe chưa hoàn tất (trạng thái: {paymentStatus})."
        };
    }

    private async Task<string?> TryCreateOneTimeCouponAsync(Order order, string currency, CancellationToken ct)
    {
        try
        {
            var couponName = string.IsNullOrWhiteSpace(order.CouponCode)
                ? "Giảm giá đơn hàng"
                : $"Mã {order.CouponCode}";
            var formData = new List<KeyValuePair<string, string>>
            {
                new("amount_off", FormatMinorUnitAmount(order.DiscountAmount, currency)),
                new("currency", currency),
                new("duration", "once"),
                new("name", couponName)
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{StripeApiBase}/coupons");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.SecretKey.Trim());
            req.Content = new FormUrlEncodedContent(formData);

            using var resp = await httpClient.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
            {
                logger.LogWarning("Stripe create coupon failed for {OrderCode}: {StatusCode} {Body}", order.OrderCode, resp.StatusCode, body);
                return null;
            }

            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Stripe create coupon exception for {OrderCode}", order.OrderCode);
            return null;
        }
    }

    private static string FormatMinorUnitAmount(decimal amount, string currency)
    {
        // VND is a zero-decimal currency in Stripe
        return currency == "vnd"
            ? ((long)Math.Round(amount, 0)).ToString(CultureInfo.InvariantCulture)
            : ((long)Math.Round(amount * 100m, 0)).ToString(CultureInfo.InvariantCulture);
    }
}
