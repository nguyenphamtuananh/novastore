using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Enums;
using NovaStore.Web.Services;

namespace NovaStore.Web.Controllers;

public class PaymentController(
    IVnPayService vnPayService,
    IPayPalService payPalService,
    IStripeService stripeService,
    IOrderService orderService,
    IAuthService authService,
    ISessionCartService cartService,
    ILogger<PaymentController> logger) : Controller
{
    [HttpGet("/payment/vnpay/callback")]
    public async Task<IActionResult> VnPayCallback(CancellationToken ct)
    {
        var queryDict = Request.Query.ToDictionary(k => k.Key, v => v.Value.ToString());
        var result = vnPayService.ProcessCallback(queryDict);

        if (!result.IsValidSignature)
        {
            logger.LogWarning("Invalid VNPAY callback signature for order {OrderCode}", result.OrderCode);
            TempData["Error"] = result.Message;
            return RedirectToAction("Index", "Home");
        }

        if (result.IsSuccess)
        {
            await orderService.MarkPaymentSuccessAsync(result.OrderCode, result.TransactionId, ct);
            TempData["Success"] = $"Thanh toán VNPAY thành công! Mã giao dịch: {result.TransactionId}.";
            return RedirectToAction("Confirmation", "Checkout", new { orderCode = result.OrderCode });
        }

        await orderService.MarkPaymentFailedAsync(result.OrderCode, result.TransactionId, ct);
        TempData["Error"] = result.Message;
        return RedirectToAction("Confirmation", "Checkout", new { orderCode = result.OrderCode });
    }

    // PayPal REST v2 Orders API - STRICT [Authorize] + HTTP 400 when cart is empty (NO fallback amount)
    [Authorize]
    [HttpPost("/payment/paypal/create-order")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayPalCreateOrder(CancellationToken ct)
    {
        var cart = cartService.GetCart();
        if (cart.IsEmpty || cart.TotalAmount <= 0)
        {
            return BadRequest(new
            {
                isSuccess = false,
                message = "Giỏ hàng đang trống. Không thể khởi tạo thanh toán PayPal."
            });
        }

        if (!payPalService.IsConfigured)
        {
            return BadRequest(new
            {
                isSuccess = false,
                message = "Cổng PayPal chưa được cấu hình khóa Sandbox."
            });
        }

        var reference = $"NS-PP-{DateTime.UtcNow:yyyyMMddHHmmss}";
        var result = await payPalService.CreateOrderAsync(cart.TotalAmount, reference, ct);
        if (!result.IsSuccess)
        {
            return BadRequest(new
            {
                isSuccess = false,
                message = result.ErrorMessage ?? "Không thể tạo đơn hàng PayPal."
            });
        }

        return Ok(new
        {
            isSuccess = true,
            orderId = result.PayPalOrderId
        });
    }

    [Authorize]
    [HttpPost("/payment/paypal/capture-order")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayPalCaptureOrder([FromBody] PayPalCaptureRequest request, CancellationToken ct)
    {
        var cart = cartService.GetCart();
        if (cart.IsEmpty || cart.TotalAmount <= 0)
        {
            return BadRequest(new
            {
                isSuccess = false,
                message = "Giỏ hàng đang trống. Từ chối xác nhận thanh toán PayPal."
            });
        }

        if (string.IsNullOrWhiteSpace(request.OrderId))
        {
            return BadRequest(new
            {
                isSuccess = false,
                message = "Thiếu mã đơn hàng PayPal."
            });
        }

        var capture = await payPalService.CaptureOrderAsync(request.OrderId, ct);
        if (!capture.IsSuccess)
        {
            return BadRequest(new
            {
                isSuccess = false,
                message = capture.ErrorMessage ?? "Thanh toán PayPal không thành công."
            });
        }

        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        var user = await authService.GetByIdAsync(userId, ct);

        var checkout = new CheckoutViewModel
        {
            ReceiverName = string.IsNullOrWhiteSpace(request.ReceiverName)
                ? (user?.FullName ?? "Khách hàng NovaStore")
                : request.ReceiverName.Trim(),
            ReceiverPhone = string.IsNullOrWhiteSpace(request.ReceiverPhone)
                ? (user?.Phone ?? "Chưa cung cấp")
                : request.ReceiverPhone.Trim(),
            ShippingAddress = string.IsNullOrWhiteSpace(request.ShippingAddress)
                ? (user?.Address ?? "Chưa cung cấp")
                : request.ShippingAddress.Trim(),
            Note = request.Note?.Trim(),
            PaymentMethod = PaymentMethod.PayPal
        };

        var orderResult = await orderService.CreateOrderAsync(
            userId,
            checkout,
            cart.Items,
            PaymentMethod.PayPal,
            PaymentStatus.Paid,
            capture.CaptureId ?? capture.PayPalOrderId,
            ct);

        if (!orderResult.IsSuccess || orderResult.Data is null)
        {
            return BadRequest(new
            {
                isSuccess = false,
                message = orderResult.ErrorMessage ?? "Thanh toán thành công nhưng lỗi lưu đơn hàng."
            });
        }

        cartService.Clear();
        return Ok(new
        {
            isSuccess = true,
            orderCode = orderResult.Data.OrderCode,
            transactionId = orderResult.Data.TransactionId,
            redirectUrl = Url.Action("Confirmation", "Checkout", new { orderCode = orderResult.Data.OrderCode })
        });
    }

    [HttpGet("/payment/stripe/success")]
    public async Task<IActionResult> StripeSuccess([FromQuery(Name = "session_id")] string? sessionId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            TempData["Error"] = "Thiếu mã phiên thanh toán Stripe.";
            return RedirectToAction("Index", "Home");
        }

        var verify = await stripeService.VerifySessionAsync(sessionId, ct);
        if (verify.IsPaid && !string.IsNullOrWhiteSpace(verify.OrderCode))
        {
            await orderService.MarkPaymentSuccessAsync(
                verify.OrderCode,
                verify.PaymentIntentId ?? verify.SessionId ?? sessionId,
                ct);
            TempData["Success"] = $"Thanh toán Stripe thành công! Mã giao dịch: {verify.PaymentIntentId}.";
            return RedirectToAction("Confirmation", "Checkout", new { orderCode = verify.OrderCode });
        }

        if (!string.IsNullOrWhiteSpace(verify.OrderCode))
        {
            await orderService.MarkPaymentFailedAsync(verify.OrderCode, sessionId, ct);
            TempData["Error"] = verify.ErrorMessage ?? "Chưa xác nhận được thanh toán Stripe.";
            return RedirectToAction("Confirmation", "Checkout", new { orderCode = verify.OrderCode });
        }

        TempData["Error"] = verify.ErrorMessage ?? "Xác minh thanh toán Stripe thất bại.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("/payment/stripe/cancel")]
    public async Task<IActionResult> StripeCancel([FromQuery] string? orderCode, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(orderCode))
        {
            await orderService.MarkPaymentFailedAsync(orderCode, null, ct);
            TempData["Error"] = "Bạn đã hủy phiên thanh toán Stripe. Đơn hàng đã được hủy và hoàn lại tồn kho.";
            return RedirectToAction("Confirmation", "Checkout", new { orderCode });
        }

        TempData["Error"] = "Bạn đã hủy thanh toán Stripe.";
        return RedirectToAction("Index", "Cart");
    }

    public class PayPalCaptureRequest
    {
        public string OrderId { get; set; } = string.Empty;
        public string? ReceiverName { get; set; }
        public string? ReceiverPhone { get; set; }
        public string? ShippingAddress { get; set; }
        public string? Note { get; set; }
    }
}
