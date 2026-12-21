using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using NovaStore.Application.DTOs;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Domain.Entities;

namespace NovaStore.Infrastructure.Services;

public class VnPayService(IOptions<VnPayOptions> optionsAccessor) : IVnPayService
{
    private readonly VnPayOptions _options = optionsAccessor.Value;

    public bool IsConfigured => _options.IsConfigured;

    public string CreatePaymentUrl(Order order, string clientIpAddress, string fallbackBaseUrl)
    {
        if (!_options.IsConfigured)
            throw new InvalidOperationException("Cổng thanh toán VNPAY chưa được cấu hình khóa Sandbox.");

        var returnUrl = !string.IsNullOrWhiteSpace(_options.ReturnUrl)
            ? _options.ReturnUrl.Trim()
            : $"{fallbackBaseUrl.TrimEnd('/')}/payment/vnpay/callback";

        var createDate = DateTime.UtcNow.AddHours(7); // Vietnam timezone UTC+7
        var vnpParams = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = string.IsNullOrWhiteSpace(_options.Version) ? "2.1.0" : _options.Version,
            ["vnp_Command"] = string.IsNullOrWhiteSpace(_options.Command) ? "pay" : _options.Command,
            ["vnp_TmnCode"] = _options.TmnCode.Trim(),
            ["vnp_Amount"] = ((long)Math.Round(order.TotalAmount * 100m, 0)).ToString(CultureInfo.InvariantCulture),
            ["vnp_CreateDate"] = createDate.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_CurrCode"] = string.IsNullOrWhiteSpace(_options.CurrCode) ? "VND" : _options.CurrCode,
            ["vnp_IpAddr"] = string.IsNullOrWhiteSpace(clientIpAddress) ? "127.0.0.1" : clientIpAddress,
            ["vnp_Locale"] = string.IsNullOrWhiteSpace(_options.Locale) ? "vn" : _options.Locale,
            ["vnp_OrderInfo"] = $"Thanh toan don hang {order.OrderCode}",
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = returnUrl,
            ["vnp_TxnRef"] = order.OrderCode,
            ["vnp_ExpireDate"] = createDate.AddMinutes(15).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)
        };

        var queryBuilder = new StringBuilder();
        foreach (var (key, value) in vnpParams)
        {
            if (string.IsNullOrEmpty(value)) continue;
            queryBuilder.Append(WebUtility.UrlEncode(key))
                .Append('=')
                .Append(WebUtility.UrlEncode(value))
                .Append('&');
        }

        var rawData = queryBuilder.ToString().TrimEnd('&');
        var secureHash = ComputeHmacSha512(_options.HashSecret.Trim(), rawData);
        var baseUrl = string.IsNullOrWhiteSpace(_options.BaseUrl)
            ? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html"
            : _options.BaseUrl.Trim();

        return $"{baseUrl}?{rawData}&vnp_SecureHash={secureHash}";
    }

    public VnPayCallbackResultDto ProcessCallback(IDictionary<string, string> queryParameters)
    {
        if (!_options.IsConfigured)
        {
            return new VnPayCallbackResultDto
            {
                IsValidSignature = false,
                IsSuccess = false,
                Message = "Cổng thanh toán VNPAY chưa được cấu hình."
            };
        }

        var sorted = new SortedDictionary<string, string>(StringComparer.Ordinal);
        string receivedHash = string.Empty;

        foreach (var (key, value) in queryParameters)
        {
            if (string.IsNullOrEmpty(value)) continue;
            if (key.Equals("vnp_SecureHash", StringComparison.OrdinalIgnoreCase))
            {
                receivedHash = value;
                continue;
            }
            if (key.Equals("vnp_SecureHashType", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (key.StartsWith("vnp_", StringComparison.OrdinalIgnoreCase))
            {
                sorted[key] = value;
            }
        }

        var rawBuilder = new StringBuilder();
        foreach (var (key, value) in sorted)
        {
            rawBuilder.Append(WebUtility.UrlEncode(key))
                .Append('=')
                .Append(WebUtility.UrlEncode(value))
                .Append('&');
        }

        var rawData = rawBuilder.ToString().TrimEnd('&');
        var expectedHash = ComputeHmacSha512(_options.HashSecret.Trim(), rawData);

        var isValid = !string.IsNullOrEmpty(receivedHash) &&
                      CryptographicOperations.FixedTimeEquals(
                          Encoding.UTF8.GetBytes(expectedHash.ToLowerInvariant()),
                          Encoding.UTF8.GetBytes(receivedHash.ToLowerInvariant()));

        sorted.TryGetValue("vnp_TxnRef", out var orderCode);
        sorted.TryGetValue("vnp_TransactionNo", out var transactionNo);
        sorted.TryGetValue("vnp_ResponseCode", out var responseCode);
        sorted.TryGetValue("vnp_TransactionStatus", out var txStatus);
        sorted.TryGetValue("vnp_Amount", out var amountStr);

        decimal amount = 0m;
        if (long.TryParse(amountStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedAmount))
        {
            amount = parsedAmount / 100m;
        }

        if (!isValid)
        {
            return new VnPayCallbackResultDto
            {
                IsValidSignature = false,
                IsSuccess = false,
                OrderCode = orderCode ?? string.Empty,
                TransactionId = transactionNo ?? string.Empty,
                ResponseCode = responseCode ?? string.Empty,
                Amount = amount,
                Message = "Chữ ký VNPAY không hợp lệ. Giao dịch bị từ chối."
            };
        }

        var isSuccess = responseCode == "00" && txStatus == "00";
        return new VnPayCallbackResultDto
        {
            IsValidSignature = true,
            IsSuccess = isSuccess,
            OrderCode = orderCode ?? string.Empty,
            TransactionId = string.IsNullOrWhiteSpace(transactionNo) ? $"VNP-{orderCode}" : transactionNo,
            ResponseCode = responseCode ?? string.Empty,
            Amount = amount,
            Message = isSuccess
                ? "Thanh toán VNPAY thành công."
                : $"Thanh toán VNPAY không thành công (mã phản hồi: {responseCode})."
        };
    }

    private static string ComputeHmacSha512(string secretKey, string data)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secretKey);
        var dataBytes = Encoding.UTF8.GetBytes(data);
        var hashBytes = HMACSHA512.HashData(keyBytes, dataBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
