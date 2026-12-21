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
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            // VND is a zero-decimal currency in Stripe
            var unitAmount = currency == "vnd"
                ? ((long)Math.Round(item.UnitPrice, 0)).ToString(CultureInfo.InvariantCulture)
                : ((long)Math.Round(item.UnitPrice * 100m, 0)).ToString(CultureInfo.InvariantCulture);

            formData.Add(new($"line_items[{i}][price_data][currency]", currency));
            formData.Add(new($"line_items[{i}][price_data][product_data][name]", item.ProductNameSnapshot));
            formData.Add(new($"line_items[{i}][price_data][unit_amount]", unitAmount));
            formData.Add(new($"line_items[{i}][quantity]", item.Quantity.ToString(CultureInfo.InvariantCulture)));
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
}
