using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NovaStore.Application.DTOs;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Application.Validators;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Enums;
using NovaStore.Web.Helpers;
using NovaStore.Web.Services;

namespace NovaStore.Web.Controllers;

[Authorize]
public class CheckoutController(
    ISessionCartService cartService,
    IAuthService authService,
    IOrderService orderService,
    ICouponService couponService,
    IVnPayService vnPayService,
    IPayPalService payPalService,
    IStripeService stripeService,
    IOptions<SiteSettingsOptions> siteSettings) : Controller
{
    private readonly SiteSettingsOptions _site = siteSettings.Value;

    [HttpGet("/thanh-toan")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var cart = cartService.GetCart();
        if (cart.IsEmpty)
        {
            TempData["Error"] = "Giỏ hàng của bạn đang trống. Vui lòng chọn sản phẩm trước khi thanh toán.";
            return RedirectToAction("Index", "Cart");
        }

        var userId = GetCurrentUserId();
        var user = await authService.GetByIdAsync(userId, ct);

        var model = new CheckoutViewModel
        {
            UseAccountInfo = true,
            ReceiverName = user?.FullName ?? string.Empty,
            ReceiverPhone = user?.Phone ?? string.Empty,
            ShippingAddress = user?.Address ?? string.Empty,
            PaymentMethod = PaymentMethod.Cod
        };

        await PopulateViewBagsAsync(cart, userId, ct);
        ViewData["Seo"] = BuildCheckoutSeo();
        return View(model);
    }

    [HttpPost("/thanh-toan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model, CancellationToken ct)
    {
        var cart = cartService.GetCart();
        var userId = GetCurrentUserId();

        var validation = CheckoutValidator.Validate(model, cart);
        if (!validation.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, validation.ErrorMessage!);
        }

        if (!ModelState.IsValid)
        {
            await PopulateViewBagsAsync(cart, userId, ct);
            ViewData["Seo"] = BuildCheckoutSeo();
            return View("Index", model);
        }

        if (model.PaymentMethod == PaymentMethod.PayPal)
        {
            ModelState.AddModelError(string.Empty, "Vui lòng nhấn nút PayPal để hoàn tất thanh toán trực tuyến qua PayPal.");
            await PopulateViewBagsAsync(cart, userId, ct);
            ViewData["Seo"] = BuildCheckoutSeo();
            return View("Index", model);
        }

        if (model.PaymentMethod == PaymentMethod.VnPay && !vnPayService.IsConfigured)
        {
            ModelState.AddModelError(string.Empty, "Cổng VNPAY chưa được cấu hình khóa Sandbox trong môi trường này.");
            await PopulateViewBagsAsync(cart, userId, ct);
            ViewData["Seo"] = BuildCheckoutSeo();
            return View("Index", model);
        }

        if (model.PaymentMethod == PaymentMethod.Stripe && !stripeService.IsConfigured)
        {
            ModelState.AddModelError(string.Empty, "Cổng Stripe chưa được cấu hình khóa Sandbox trong môi trường này.");
            await PopulateViewBagsAsync(cart, userId, ct);
            ViewData["Seo"] = BuildCheckoutSeo();
            return View("Index", model);
        }

        var orderResult = await orderService.CreateOrderAsync(
            userId,
            model,
            cart.Items,
            model.PaymentMethod,
            PaymentStatus.Unpaid,
            null,
            cart.CouponCode,
            ct);

        if (!orderResult.IsSuccess || orderResult.Data is null)
        {
            ModelState.AddModelError(string.Empty, orderResult.ErrorMessage ?? "Không thể tạo đơn hàng.");
            await PopulateViewBagsAsync(cart, userId, ct);
            ViewData["Seo"] = BuildCheckoutSeo();
            return View("Index", model);
        }

        var order = orderResult.Data;
        var baseUrl = WebRequestHelper.GetBaseUrl(Request, _site);

        if (model.PaymentMethod == PaymentMethod.VnPay)
        {
            var ip = WebRequestHelper.GetClientIp(HttpContext);
            var paymentUrl = vnPayService.CreatePaymentUrl(order, ip, baseUrl);
            cartService.Clear();
            return Redirect(paymentUrl);
        }

        if (model.PaymentMethod == PaymentMethod.Stripe)
        {
            var successUrl = $"{baseUrl}/payment/stripe/success?session_id={{CHECKOUT_SESSION_ID}}";
            var cancelUrl = $"{baseUrl}/payment/stripe/cancel?orderCode={Uri.EscapeDataString(order.OrderCode)}";
            var stripeResult = await stripeService.CreateCheckoutSessionAsync(order, successUrl, cancelUrl, ct);

            if (!stripeResult.IsSuccess || string.IsNullOrWhiteSpace(stripeResult.RedirectUrl))
            {
                await orderService.MarkPaymentFailedAsync(order.OrderCode, stripeResult.SessionId, ct);
                ModelState.AddModelError(string.Empty, stripeResult.ErrorMessage ?? "Không thể kết nối Stripe.");
                await PopulateViewBagsAsync(cart, userId, ct);
                ViewData["Seo"] = BuildCheckoutSeo();
                return View("Index", model);
            }

            cartService.Clear();
            return Redirect(stripeResult.RedirectUrl);
        }

        // COD
        cartService.Clear();
        TempData["Success"] = $"Đặt hàng thành công! Mã đơn hàng của bạn là {order.OrderCode}.";
        return RedirectToAction(nameof(Confirmation), new { orderCode = order.OrderCode });
    }

    [HttpGet("/thanh-toan/hoan-tat/{orderCode}")]
    public async Task<IActionResult> Confirmation(string orderCode, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var order = await orderService.GetByOrderCodeAsync(orderCode, isAdmin ? null : userId, ct);
        if (order is null)
            return NotFound();

        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request,
            _site,
            $"Xác nhận đơn hàng {order.OrderCode}",
            "Chi tiết xác nhận đơn hàng đã đặt thành công tại NovaStore cùng trạng thái thanh toán và thông tin giao hàng chính xác.",
            noIndex: true);

        return View(order);
    }

    private async Task PopulateViewBagsAsync(CartSummaryDto cart, int userId, CancellationToken ct)
    {
        cart.ApplyDiscount(await couponService.EvaluateAsync(cart.SubtotalAmount, cart.CouponCode, ct));
        var user = await authService.GetByIdAsync(userId, ct);
        ViewBag.Cart = cart;
        ViewBag.AccountInfo = new
        {
            fullName = user?.FullName ?? string.Empty,
            phone = user?.Phone ?? string.Empty,
            address = user?.Address ?? string.Empty
        };
        ViewBag.Gateways = new PaymentGatewayAvailabilityDto
        {
            VnPayConfigured = vnPayService.IsConfigured,
            PayPalConfigured = payPalService.IsConfigured,
            StripeConfigured = stripeService.IsConfigured,
            PayPalClientId = payPalService.ClientId,
            PayPalUsdExchangeRate = payPalService.UsdExchangeRate
        };
    }

    private SeoMetadata BuildCheckoutSeo() =>
        WebRequestHelper.BuildSeo(
            Request,
            _site,
            "Thanh toán đơn hàng",
            "Hoàn tất đặt hàng thiết bị công nghệ tại NovaStore với đa dạng phương thức thanh toán an toàn: COD, VNPAY, PayPal và Stripe Checkout.",
            canonicalPath: "/thanh-toan",
            noIndex: true);

    private int GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
    }
}
