using NovaStore.Application.Helpers;

namespace NovaStore.Application.DTOs;

public class CartItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSlug { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = "/images/placeholder.png";
    public decimal UnitPrice { get; set; }
    public decimal OriginalPrice { get; set; }
    public int DiscountPercent { get; set; }
    public int Quantity { get; set; }
    public int MaxStock { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}

public class CartSummaryDto
{
    public List<CartItemDto> Items { get; set; } = [];
    public string? CouponCode { get; set; }
    public int TotalQuantity => Items.Sum(i => i.Quantity);
    public decimal SubtotalAmount => Items.Sum(i => i.LineTotal);
    public string? AppliedDiscountCode => OrderDiscountHelper.Evaluate(SubtotalAmount, CouponCode).AppliedCode;
    public string? DiscountDescription => OrderDiscountHelper.Evaluate(SubtotalAmount, CouponCode).Description;
    public bool IsAutoDiscount => OrderDiscountHelper.Evaluate(SubtotalAmount, CouponCode).IsAutoTier;
    public decimal DiscountAmount => OrderDiscountHelper.Evaluate(SubtotalAmount, CouponCode).DiscountAmount;
    public decimal TotalAmount => Math.Max(0m, SubtotalAmount - DiscountAmount);
    public bool IsEmpty => Items.Count == 0;
}
