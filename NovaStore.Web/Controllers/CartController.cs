using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Web.Helpers;
using NovaStore.Web.Services;

namespace NovaStore.Web.Controllers;

public class CartController(
    ISessionCartService cartService,
    IProductService productService,
    ICouponService couponService,
    IOptions<SiteSettingsOptions> siteSettings) : Controller
{
    private readonly SiteSettingsOptions _site = siteSettings.Value;

    [HttpGet("/gio-hang")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var cart = cartService.GetCart();
        if (!cart.IsEmpty && !string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            var check = await couponService.ValidateCouponAsync(cart.SubtotalAmount, cart.CouponCode, ct);
            if (!check.IsValid)
            {
                cartService.SetCouponCode(null);
                cart.CouponCode = null;
            }
        }

        var evaluated = await couponService.EvaluateAsync(cart.SubtotalAmount, cart.CouponCode, ct);
        cart.ApplyDiscount(evaluated);
        ViewBag.AvailableVouchers = await couponService.GetActiveVoucherRulesAsync(ct);

        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request,
            _site,
            "Giỏ hàng của bạn",
            "Kiểm tra danh sách thiết bị và phụ kiện công nghệ trong giỏ hàng NovaStore trước khi tiến hành thanh toán an toàn qua COD, VNPAY, PayPal hoặc Stripe.",
            canonicalPath: "/gio-hang",
            noIndex: true);

        return View(cart);
    }

    [HttpPost("/gio-hang/them")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null, CancellationToken ct = default)
    {
        var product = await productService.GetByIdAsync(productId, includeInactive: false, ct);
        if (product is null)
        {
            TempData["Error"] = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.";
            return RedirectToAction("Index", "Products");
        }

        if (product.StockQuantity <= 0)
        {
            TempData["Error"] = $"Sản phẩm \"{product.Name}\" hiện tạm hết hàng.";
            return LocalRedirectSafe(returnUrl, $"/san-pham/{product.Slug}");
        }

        var qty = Math.Clamp(quantity, 1, product.StockQuantity);
        cartService.AddItem(product, qty);
        TempData["Success"] = $"Đã thêm {qty} × \"{product.Name}\" vào giỏ hàng.";

        return LocalRedirectSafe(returnUrl, "/gio-hang");
    }

    [HttpPost("/gio-hang/cap-nhat")]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateQuantity(int productId, int quantity)
    {
        cartService.UpdateQuantity(productId, quantity);
        TempData["Success"] = "Đã cập nhật số lượng giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/gio-hang/xoa")]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int productId)
    {
        cartService.RemoveItem(productId);
        TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/gio-hang/ap-dung-ma")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon(string? couponCode, CancellationToken ct)
    {
        var cart = cartService.GetCart();
        if (cart.IsEmpty)
        {
            TempData["Error"] = "Giỏ hàng đang trống. Vui lòng thêm sản phẩm trước khi áp dụng mã giảm giá.";
            return RedirectToAction(nameof(Index));
        }

        var result = await couponService.ValidateCouponAsync(cart.SubtotalAmount, couponCode, ct);
        if (result.IsValid)
        {
            cartService.SetCouponCode(result.AppliedCode);
            TempData["Success"] = $"Đã áp dụng mã {result.AppliedCode}: giảm {result.DiscountAmount:N0}đ.";
        }
        else
        {
            TempData["Error"] = result.ErrorMessage ?? "Mã giảm giá không hợp lệ.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/gio-hang/xoa-ma")]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveCoupon()
    {
        cartService.RemoveCoupon();
        TempData["Success"] = "Đã gỡ mã giảm giá khỏi giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/gio-hang/xoa-tat-ca")]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        cartService.Clear();
        TempData["Success"] = "Đã xóa toàn bộ giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult LocalRedirectSafe(string? returnUrl, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return Redirect(fallback);
    }
}
