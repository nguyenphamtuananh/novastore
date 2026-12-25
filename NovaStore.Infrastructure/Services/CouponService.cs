using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Entities;
using NovaStore.Infrastructure.Persistence;

namespace NovaStore.Infrastructure.Services;

public partial class CouponService(NovaStoreDbContext db) : ICouponService
{
    [GeneratedRegex(@"^[A-Z0-9_-]{3,40}$")]
    private static partial Regex CouponCodeRegex();

    public async Task<List<Coupon>> GetAllForAdminAsync(string? query = null, CancellationToken ct = default)
    {
        var coupons = await db.Coupons
            .AsNoTracking()
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.MinOrderAmount)
            .ThenBy(c => c.Code)
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            coupons = coupons
                .Where(c =>
                    c.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (c.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return coupons;
    }

    public async Task<IReadOnlyList<OrderVoucherRule>> GetActiveVoucherRulesAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var list = await db.Coupons
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.MinOrderAmount)
            .ThenBy(c => c.Code)
            .ToListAsync(ct);

        return list
            .Where(c => (!c.ExpiresAt.HasValue || c.ExpiresAt.Value >= now) &&
                        (!c.UsageLimit.HasValue || c.UsedCount < c.UsageLimit.Value))
            .Select(OrderDiscountHelper.ToVoucherRule)
            .ToList();
    }

    public Task<Coupon?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return db.Coupons.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<OrderDiscountResult> EvaluateAsync(
        decimal subtotal,
        string? couponCode,
        CancellationToken ct = default)
    {
        var allRules = await LoadAllRulesAsync(ct);
        return OrderDiscountHelper.Evaluate(subtotal, couponCode, allRules);
    }

    public async Task<OrderDiscountResult> ValidateCouponAsync(
        decimal subtotal,
        string? couponCode,
        CancellationToken ct = default)
    {
        var allRules = await LoadAllRulesAsync(ct);
        return OrderDiscountHelper.ValidateCoupon(subtotal, couponCode, allRules);
    }

    public async Task<OperationResult<Coupon>> CreateAsync(
        CouponFormViewModel model,
        CancellationToken ct = default)
    {
        var validationError = await ValidateFormAsync(model, excludeId: null, ct);
        if (validationError is not null)
            return OperationResult<Coupon>.Fail(validationError);

        var code = NormalizeCode(model.Code);
        var coupon = new Coupon
        {
            Code = code,
            Description = model.Description?.Trim(),
            IsPercentage = model.IsPercentage,
            DiscountValue = model.DiscountValue,
            MaxDiscountAmount = model.IsPercentage && model.MaxDiscountAmount > 0 ? model.MaxDiscountAmount : null,
            MinOrderAmount = Math.Max(0m, model.MinOrderAmount),
            UsageLimit = model.UsageLimit > 0 ? model.UsageLimit : null,
            UsedCount = 0,
            ExpiresAt = NormalizeExpiryUtc(model.ExpiresAt),
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        db.Coupons.Add(coupon);
        await db.SaveChangesAsync(ct);
        return OperationResult<Coupon>.Ok(coupon, $"Đã tạo mã giảm giá {coupon.Code} thành công.");
    }

    public async Task<OperationResult<Coupon>> UpdateAsync(
        CouponFormViewModel model,
        CancellationToken ct = default)
    {
        var coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Id == model.Id, ct);
        if (coupon is null)
            return OperationResult<Coupon>.Fail("Không tìm thấy mã giảm giá.");

        var validationError = await ValidateFormAsync(model, excludeId: coupon.Id, ct);
        if (validationError is not null)
            return OperationResult<Coupon>.Fail(validationError);

        coupon.Code = NormalizeCode(model.Code);
        coupon.Description = model.Description?.Trim();
        coupon.IsPercentage = model.IsPercentage;
        coupon.DiscountValue = model.DiscountValue;
        coupon.MaxDiscountAmount = model.IsPercentage && model.MaxDiscountAmount > 0 ? model.MaxDiscountAmount : null;
        coupon.MinOrderAmount = Math.Max(0m, model.MinOrderAmount);
        coupon.UsageLimit = model.UsageLimit > 0 ? model.UsageLimit : null;
        coupon.ExpiresAt = NormalizeExpiryUtc(model.ExpiresAt);
        coupon.IsActive = model.IsActive;

        await db.SaveChangesAsync(ct);
        return OperationResult<Coupon>.Ok(coupon, $"Đã cập nhật mã giảm giá {coupon.Code}.");
    }

    public async Task<OperationResult> ToggleActiveAsync(int id, CancellationToken ct = default)
    {
        var coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (coupon is null)
            return OperationResult.Fail("Không tìm thấy mã giảm giá.");

        coupon.IsActive = !coupon.IsActive;
        await db.SaveChangesAsync(ct);
        return OperationResult.Ok(coupon.IsActive
            ? $"Đã kích hoạt lại mã {coupon.Code}."
            : $"Đã tạm ngưng mã {coupon.Code}.");
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (coupon is null)
            return OperationResult.Fail("Không tìm thấy mã giảm giá.");

        var code = coupon.Code;
        db.Coupons.Remove(coupon);
        await db.SaveChangesAsync(ct);
        return OperationResult.Ok($"Đã xóa mã giảm giá {code}.");
    }

    private async Task<List<OrderVoucherRule>> LoadAllRulesAsync(CancellationToken ct)
    {
        var coupons = await db.Coupons.AsNoTracking().ToListAsync(ct);
        return coupons.Select(OrderDiscountHelper.ToVoucherRule).ToList();
    }

    private async Task<string?> ValidateFormAsync(CouponFormViewModel model, int? excludeId, CancellationToken ct)
    {
        var code = NormalizeCode(model.Code);
        if (!CouponCodeRegex().IsMatch(code))
            return "Mã giảm giá chỉ được gồm chữ in hoa, số, dấu '-' hoặc '_' (3–40 ký tự).";

        if (string.Equals(code, OrderDiscountHelper.AutoTierCode, StringComparison.OrdinalIgnoreCase))
            return $"Mã \"{OrderDiscountHelper.AutoTierCode}\" được dành riêng cho chương trình ưu đãi bậc tự động đơn từ 20 triệu.";

        var exists = await db.Coupons.AnyAsync(c => c.Code == code && c.Id != excludeId, ct);
        if (exists)
            return $"Mã giảm giá \"{code}\" đã tồn tại trong hệ thống.";

        if (model.IsPercentage)
        {
            if (model.DiscountValue < 1m || model.DiscountValue > 90m)
                return "Mức giảm theo phần trăm phải nằm trong khoảng 1% đến 90%.";
        }
        else
        {
            if (model.DiscountValue < 1_000m)
                return "Mức giảm tiền mặt cố định phải từ 1.000đ trở lên.";
        }

        if (model.MinOrderAmount < 0m)
            return "Giá trị đơn hàng tối thiểu không được âm.";

        if (model.IsPercentage && model.MaxDiscountAmount.HasValue && model.MaxDiscountAmount.Value > 0m && model.MaxDiscountAmount.Value < 1_000m)
            return "Mức giảm tối đa (nếu nhập) phải từ 1.000đ trở lên.";

        if (model.UsageLimit.HasValue && model.UsageLimit.Value < 1)
            return "Giới hạn lượt dùng phải từ 1 trở lên.";

        return null;
    }

    private static string NormalizeCode(string? raw)
        => (raw ?? string.Empty).Trim().ToUpperInvariant();

    private static DateTime? NormalizeExpiryUtc(DateTime? date)
    {
        if (!date.HasValue) return null;
        return DateTime.SpecifyKind(date.Value.Date.AddDays(1).AddSeconds(-1), DateTimeKind.Utc);
    }
}
