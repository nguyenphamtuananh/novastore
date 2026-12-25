using NovaStore.Domain.Entities;

namespace NovaStore.Application.Helpers;

public sealed record OrderVoucherRule(
    string Code,
    string Title,
    string Description,
    decimal MinOrderAmount,
    decimal? PercentOff,
    decimal? FixedAmountOff,
    decimal? MaxDiscountAmount,
    int? UsageLimit = null,
    int UsedCount = 0,
    DateTime? ExpiresAt = null,
    bool IsActive = true);

public sealed record OrderDiscountResult(
    bool IsValid,
    string? AppliedCode,
    string? Description,
    decimal DiscountAmount,
    string? ErrorMessage,
    bool IsAutoTier = false);

public static class OrderDiscountHelper
{
    public const string AutoTierCode = "AUTO3";
    public const decimal AutoTierMinAmount = 20_000_000m;
    public const int AutoTierPercent = 3;
    public const decimal AutoTierMaxDiscount = 1_000_000m;
    public const decimal MinimumPayableAmount = 10_000m;

    public static IReadOnlyList<OrderVoucherRule> AvailableVouchers { get; } =
    [
        new(
            Code: "WELCOME100K",
            Title: "Giảm 100.000đ",
            Description: "Đơn từ 500.000đ",
            MinOrderAmount: 500_000m,
            PercentOff: null,
            FixedAmountOff: 100_000m,
            MaxDiscountAmount: null),
        new(
            Code: "NOVA5",
            Title: "Giảm 5%",
            Description: "Đơn từ 1 triệu (tối đa 500.000đ)",
            MinOrderAmount: 1_000_000m,
            PercentOff: 5m,
            FixedAmountOff: null,
            MaxDiscountAmount: 500_000m),
        new(
            Code: "NOVA200K",
            Title: "Giảm 200.000đ",
            Description: "Đơn từ 3.000.000đ",
            MinOrderAmount: 3_000_000m,
            PercentOff: null,
            FixedAmountOff: 200_000m,
            MaxDiscountAmount: null),
        new(
            Code: "VIP10",
            Title: "Giảm 10%",
            Description: "Đơn từ 10 triệu (tối đa 1.500.000đ)",
            MinOrderAmount: 10_000_000m,
            PercentOff: 10m,
            FixedAmountOff: null,
            MaxDiscountAmount: 1_500_000m)
    ];

    public static OrderVoucherRule ToVoucherRule(Coupon c)
    {
        var title = c.IsPercentage
            ? $"Giảm {c.DiscountValue:0.#}%"
            : $"Giảm {c.DiscountValue:N0}đ";
        var desc = string.IsNullOrWhiteSpace(c.Description)
            ? $"Đơn từ {c.MinOrderAmount:N0}đ"
            : c.Description;

        return new OrderVoucherRule(
            Code: c.Code,
            Title: title,
            Description: desc,
            MinOrderAmount: c.MinOrderAmount,
            PercentOff: c.IsPercentage ? c.DiscountValue : null,
            FixedAmountOff: c.IsPercentage ? null : c.DiscountValue,
            MaxDiscountAmount: c.IsPercentage ? c.MaxDiscountAmount : null,
            UsageLimit: c.UsageLimit,
            UsedCount: c.UsedCount,
            ExpiresAt: c.ExpiresAt,
            IsActive: c.IsActive);
    }

    public static OrderDiscountResult ValidateCoupon(decimal subtotal, string? rawCode)
        => ValidateCoupon(subtotal, rawCode, AvailableVouchers);

    public static OrderDiscountResult ValidateCoupon(
        decimal subtotal,
        string? rawCode,
        IEnumerable<OrderVoucherRule> rules)
    {
        var code = rawCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
        {
            return new OrderDiscountResult(
                IsValid: false,
                AppliedCode: null,
                Description: null,
                DiscountAmount: 0m,
                ErrorMessage: "Vui lòng nhập mã giảm giá.");
        }

        var rule = rules.FirstOrDefault(v =>
            string.Equals(v.Code, code, StringComparison.OrdinalIgnoreCase));

        if (rule is null)
        {
            return new OrderDiscountResult(
                IsValid: false,
                AppliedCode: null,
                Description: null,
                DiscountAmount: 0m,
                ErrorMessage: $"Mã giảm giá \"{code}\" không hợp lệ hoặc không tồn tại.");
        }

        if (!rule.IsActive)
        {
            return new OrderDiscountResult(
                IsValid: false,
                AppliedCode: null,
                Description: null,
                DiscountAmount: 0m,
                ErrorMessage: $"Mã {rule.Code} hiện đang tạm ngưng áp dụng.");
        }

        if (rule.ExpiresAt.HasValue && rule.ExpiresAt.Value < DateTime.UtcNow)
        {
            return new OrderDiscountResult(
                IsValid: false,
                AppliedCode: null,
                Description: null,
                DiscountAmount: 0m,
                ErrorMessage: $"Mã {rule.Code} đã hết hạn sử dụng.");
        }

        if (rule.UsageLimit.HasValue && rule.UsedCount >= rule.UsageLimit.Value)
        {
            return new OrderDiscountResult(
                IsValid: false,
                AppliedCode: null,
                Description: null,
                DiscountAmount: 0m,
                ErrorMessage: $"Mã {rule.Code} đã hết lượt sử dụng.");
        }

        if (subtotal < rule.MinOrderAmount)
        {
            return new OrderDiscountResult(
                IsValid: false,
                AppliedCode: null,
                Description: null,
                DiscountAmount: 0m,
                ErrorMessage: $"Mã {rule.Code} áp dụng cho đơn từ {rule.MinOrderAmount:N0}đ (hiện tại {subtotal:N0}đ).");
        }

        var rawDiscount = rule.PercentOff.HasValue
            ? Math.Round(subtotal * rule.PercentOff.Value / 100m, 0)
            : (rule.FixedAmountOff ?? 0m);

        if (rule.MaxDiscountAmount.HasValue && rawDiscount > rule.MaxDiscountAmount.Value)
        {
            rawDiscount = rule.MaxDiscountAmount.Value;
        }

        var maxAllowed = Math.Max(0m, subtotal - MinimumPayableAmount);
        var finalDiscount = Math.Clamp(rawDiscount, 0m, maxAllowed);

        var desc = rule.PercentOff.HasValue
            ? $"Mã {rule.Code} (-{rule.PercentOff.Value:0.#}%)"
            : $"Mã {rule.Code} (-{finalDiscount:N0}đ)";

        return new OrderDiscountResult(
            IsValid: true,
            AppliedCode: rule.Code,
            Description: desc,
            DiscountAmount: finalDiscount,
            ErrorMessage: null);
    }

    public static OrderDiscountResult Evaluate(decimal subtotal, string? couponCode)
        => Evaluate(subtotal, couponCode, AvailableVouchers);

    public static OrderDiscountResult Evaluate(
        decimal subtotal,
        string? couponCode,
        IEnumerable<OrderVoucherRule> rules)
    {
        if (subtotal <= 0m)
        {
            return new OrderDiscountResult(true, null, null, 0m, null);
        }

        if (!string.IsNullOrWhiteSpace(couponCode))
        {
            var couponResult = ValidateCoupon(subtotal, couponCode, rules);
            if (couponResult.IsValid)
                return couponResult;
        }

        if (subtotal >= AutoTierMinAmount)
        {
            var rawDiscount = Math.Min(
                Math.Round(subtotal * AutoTierPercent / 100m, 0),
                AutoTierMaxDiscount);
            var maxAllowed = Math.Max(0m, subtotal - MinimumPayableAmount);
            var finalDiscount = Math.Clamp(rawDiscount, 0m, maxAllowed);

            if (finalDiscount > 0m)
            {
                return new OrderDiscountResult(
                    IsValid: true,
                    AppliedCode: AutoTierCode,
                    Description: "Ưu đãi tự động đơn từ 20 triệu (-3%)",
                    DiscountAmount: finalDiscount,
                    ErrorMessage: null,
                    IsAutoTier: true);
            }
        }

        return new OrderDiscountResult(true, null, null, 0m, null);
    }
}
