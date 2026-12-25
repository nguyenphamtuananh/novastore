using System.Text.Json.Serialization;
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
    [JsonIgnore]
    private OrderDiscountResult? _evaluatedDiscount;

    public List<CartItemDto> Items { get; set; } = [];
    public string? CouponCode { get; set; }
    public int TotalQuantity => Items.Sum(i => i.Quantity);
    public decimal SubtotalAmount => Items.Sum(i => i.LineTotal);

    public void ApplyDiscount(OrderDiscountResult result)
    {
        _evaluatedDiscount = result;
    }

    private OrderDiscountResult CurrentDiscount =>
        _evaluatedDiscount ?? OrderDiscountHelper.Evaluate(SubtotalAmount, CouponCode);

    public string? AppliedDiscountCode => CurrentDiscount.AppliedCode;
    public string? DiscountDescription => CurrentDiscount.Description;
    public bool IsAutoDiscount => CurrentDiscount.IsAutoTier;
    public decimal DiscountAmount => CurrentDiscount.DiscountAmount;
    public decimal TotalAmount => Math.Max(0m, SubtotalAmount - DiscountAmount);
    public bool IsEmpty => Items.Count == 0;
}
