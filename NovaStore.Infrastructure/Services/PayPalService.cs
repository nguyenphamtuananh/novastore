using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NovaStore.Application.DTOs;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;

namespace NovaStore.Infrastructure.Services;

public class PayPalService(
    HttpClient httpClient,
    IOptions<PayPalOptions> optionsAccessor,
    ILogger<PayPalService> logger) : IPayPalService
{
    private readonly PayPalOptions _options = optionsAccessor.Value;

    public bool IsConfigured => _options.IsConfigured;
    public string ClientId => _options.ClientId;
    public decimal UsdExchangeRate => _options.UsdExchangeRate > 0 ? _options.UsdExchangeRate : 25000m;

    public async Task<PayPalOrderCreateResultDto> CreateOrderAsync(
        decimal totalVnd,
        string referenceId,
        CancellationToken ct = default)
    {
        if (!_options.IsConfigured)
        {
            return new PayPalOrderCreateResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Cổng thanh toán PayPal chưa được cấu hình khóa Sandbox."
            };
        }

        if (totalVnd <= 0)
        {
            return new PayPalOrderCreateResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Số tiền thanh toán phải lớn hơn 0."
            };
        }

        var accessToken = await GetAccessTokenAsync(ct);
        if (string.IsNullOrEmpty(accessToken))
        {
            return new PayPalOrderCreateResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Không thể xác thực với PayPal API."
            };
        }

        var amountUsd = Math.Max(0.01m, Math.Round(totalVnd / UsdExchangeRate, 2));
        var payload = new
        {
            intent = "CAPTURE",
            purchase_units = new[]
            {
                new
                {
                    reference_id = referenceId,
                    description = $"Thanh toan don hang NovaStore ({referenceId})",
                    amount = new
                    {
                        currency_code = "USD",
                        value = amountUsd.ToString("0.00", CultureInfo.InvariantCulture)
                    }
                }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/v2/checkout/orders");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("PayPal create-order failed: {StatusCode} {Body}", response.StatusCode, body);
            return new PayPalOrderCreateResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Không thể khởi tạo đơn hàng PayPal. Vui lòng thử lại."
            };
        }

        using var doc = JsonDocument.Parse(body);
        var id = doc.RootElement.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
        if (string.IsNullOrWhiteSpace(id))
        {
            return new PayPalOrderCreateResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Phản hồi từ PayPal không chứa mã đơn hàng."
            };
        }

        return new PayPalOrderCreateResultDto
        {
            IsSuccess = true,
            PayPalOrderId = id
        };
    }

    public async Task<PayPalCaptureResultDto> CaptureOrderAsync(string payPalOrderId, CancellationToken ct = default)
    {
        if (!_options.IsConfigured)
        {
            return new PayPalCaptureResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Cổng thanh toán PayPal chưa được cấu hình khóa Sandbox."
            };
        }

        if (string.IsNullOrWhiteSpace(payPalOrderId))
        {
            return new PayPalCaptureResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Thiếu mã đơn hàng PayPal."
            };
        }

        var accessToken = await GetAccessTokenAsync(ct);
        if (string.IsNullOrEmpty(accessToken))
        {
            return new PayPalCaptureResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Không thể xác thực với PayPal API."
            };
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{_options.BaseUrl}/v2/checkout/orders/{Uri.EscapeDataString(payPalOrderId)}/capture");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("PayPal capture-order failed: {StatusCode} {Body}", response.StatusCode, body);
            return new PayPalCaptureResultDto
            {
                IsSuccess = false,
                ErrorMessage = "Xác nhận thanh toán PayPal thất bại."
            };
        }

        using var doc = JsonDocument.Parse(body);
        var status = doc.RootElement.TryGetProperty("status", out var statusProp) ? statusProp.GetString() : null;
        string? captureId = payPalOrderId;

        if (doc.RootElement.TryGetProperty("purchase_units", out var units) &&
            units.ValueKind == JsonValueKind.Array &&
            units.GetArrayLength() > 0 &&
            units[0].TryGetProperty("payments", out var payments) &&
            payments.TryGetProperty("captures", out var captures) &&
            captures.ValueKind == JsonValueKind.Array &&
            captures.GetArrayLength() > 0 &&
            captures[0].TryGetProperty("id", out var capIdProp))
        {
            captureId = capIdProp.GetString() ?? payPalOrderId;
        }

        var isCompleted = string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase);
        return new PayPalCaptureResultDto
        {
            IsSuccess = isCompleted,
            PayPalOrderId = payPalOrderId,
            CaptureId = captureId,
            Status = status,
            ErrorMessage = isCompleted ? null : $"Trạng thái thanh toán PayPal: {status}"
        };
    }

    private async Task<string?> GetAccessTokenAsync(CancellationToken ct)
    {
        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{_options.ClientId.Trim()}:{_options.ClientSecret.Trim()}"));

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/v1/oauth2/token");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials"
        });

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("PayPal OAuth2 token failed: {StatusCode}", response.StatusCode);
            return null;
        }

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("access_token", out var tokenProp)
            ? tokenProp.GetString()
            : null;
    }
}
