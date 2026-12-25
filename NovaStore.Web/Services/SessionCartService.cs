using System.Text.Json;
using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Constants;
using NovaStore.Domain.Entities;

namespace NovaStore.Web.Services;

public interface ISessionCartService
{
    CartSummaryDto GetCart();
    void AddItem(Product product, int quantity);
    void UpdateQuantity(int productId, int quantity);
    void RemoveItem(int productId);
    OperationResult ApplyCoupon(string? couponCode);
    void RemoveCoupon();
    void Clear();
    void SavePendingCheckout(CheckoutViewModel model);
    CheckoutViewModel? GetPendingCheckout();
    void ClearPendingCheckout();
}

public class SessionCartService(IHttpContextAccessor httpContextAccessor) : ISessionCartService
{
    private ISession Session =>
        httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("HTTP session is not available.");

    public CartSummaryDto GetCart()
    {
        var json = Session.GetString(DomainConstants.CartSessionKey);
        if (string.IsNullOrWhiteSpace(json))
            return new CartSummaryDto();

        try
        {
            return JsonSerializer.Deserialize<CartSummaryDto>(json) ?? new CartSummaryDto();
        }
        catch
        {
            return new CartSummaryDto();
        }
    }

    public void AddItem(Product product, int quantity)
    {
        if (quantity <= 0) return;

        var cart = GetCart();
        var existing = cart.Items.FirstOrDefault(i => i.ProductId == product.Id);
        var maxStock = Math.Max(0, product.StockQuantity);

        if (existing is null)
        {
            if (maxStock <= 0) return;
            cart.Items.Add(new CartItemDto
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ProductSlug = product.Slug,
                ImageUrl = string.IsNullOrWhiteSpace(product.ImageUrl)
                    ? DomainConstants.PlaceholderImageUrl
                    : product.ImageUrl,
                UnitPrice = product.FinalPrice,
                OriginalPrice = product.Price,
                DiscountPercent = product.DiscountPercent,
                Quantity = Math.Min(quantity, maxStock),
                MaxStock = maxStock
            });
        }
        else
        {
            existing.MaxStock = maxStock;
            existing.UnitPrice = product.FinalPrice;
            existing.OriginalPrice = product.Price;
            existing.DiscountPercent = product.DiscountPercent;
            existing.Quantity = Math.Min(existing.Quantity + quantity, Math.Max(1, maxStock));
        }

        SaveCart(cart);
    }

    public void UpdateQuantity(int productId, int quantity)
    {
        var cart = GetCart();
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null) return;

        if (quantity <= 0)
        {
            cart.Items.Remove(item);
        }
        else
        {
            item.Quantity = item.MaxStock > 0 ? Math.Min(quantity, item.MaxStock) : quantity;
        }

        if (!string.IsNullOrWhiteSpace(cart.CouponCode) &&
            !OrderDiscountHelper.ValidateCoupon(cart.SubtotalAmount, cart.CouponCode).IsValid)
        {
            cart.CouponCode = null;
        }

        SaveCart(cart);
    }

    public void RemoveItem(int productId)
    {
        var cart = GetCart();
        cart.Items.RemoveAll(i => i.ProductId == productId);

        if (!string.IsNullOrWhiteSpace(cart.CouponCode) &&
            !OrderDiscountHelper.ValidateCoupon(cart.SubtotalAmount, cart.CouponCode).IsValid)
        {
            cart.CouponCode = null;
        }

        SaveCart(cart);
    }

    public OperationResult ApplyCoupon(string? couponCode)
    {
        var cart = GetCart();
        if (cart.IsEmpty)
            return OperationResult.Fail("Giỏ hàng đang trống. Vui lòng thêm sản phẩm trước khi áp dụng mã giảm giá.");

        var result = OrderDiscountHelper.ValidateCoupon(cart.SubtotalAmount, couponCode);
        if (!result.IsValid)
            return OperationResult.Fail(result.ErrorMessage ?? "Mã giảm giá không hợp lệ.");

        cart.CouponCode = result.AppliedCode;
        SaveCart(cart);
        return OperationResult.Ok($"Đã áp dụng mã {result.AppliedCode}: giảm {result.DiscountAmount:N0}đ.");
    }

    public void RemoveCoupon()
    {
        var cart = GetCart();
        cart.CouponCode = null;
        SaveCart(cart);
    }

    public void Clear()
    {
        Session.Remove(DomainConstants.CartSessionKey);
    }

    public void SavePendingCheckout(CheckoutViewModel model)
    {
        Session.SetString(DomainConstants.PendingOrderSessionKey, JsonSerializer.Serialize(model));
    }

    public CheckoutViewModel? GetPendingCheckout()
    {
        var json = Session.GetString(DomainConstants.PendingOrderSessionKey);
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            return JsonSerializer.Deserialize<CheckoutViewModel>(json);
        }
        catch
        {
            return null;
        }
    }

    public void ClearPendingCheckout()
    {
        Session.Remove(DomainConstants.PendingOrderSessionKey);
    }

    private void SaveCart(CartSummaryDto cart)
    {
        Session.SetString(DomainConstants.CartSessionKey, JsonSerializer.Serialize(cart));
    }
}
