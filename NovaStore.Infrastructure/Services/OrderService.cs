using Microsoft.EntityFrameworkCore;
using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Entities;
using NovaStore.Domain.Enums;
using NovaStore.Infrastructure.Persistence;

namespace NovaStore.Infrastructure.Services;

public class OrderService(NovaStoreDbContext db) : IOrderService
{
    public async Task<OperationResult<Order>> CreateOrderAsync(
        int userId,
        CheckoutViewModel checkout,
        List<CartItemDto> items,
        PaymentMethod paymentMethod,
        PaymentStatus initialPaymentStatus = PaymentStatus.Unpaid,
        string? transactionId = null,
        string? couponCode = null,
        CancellationToken ct = default)
    {
        if (items.Count == 0)
            return OperationResult<Order>.Fail("Giỏ hàng của bạn đang trống.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            if (!string.IsNullOrWhiteSpace(transactionId))
            {
                var normalizedTx = transactionId.Trim();
                var duplicateTx = await db.Orders.AnyAsync(o => o.TransactionId == normalizedTx, ct);
                if (duplicateTx)
                {
                    await transaction.RollbackAsync(ct);
                    return OperationResult<Order>.Fail("Giao dịch thanh toán này đã được ghi nhận trước đó.");
                }
            }

            var productIds = items.Select(i => i.ProductId).Distinct().ToList();
            var dbProducts = await db.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);

            var orderItems = new List<OrderItem>();
            decimal subtotalAmount = 0m;

            foreach (var item in items)
            {
                if (!dbProducts.TryGetValue(item.ProductId, out var product) || !product.IsActive)
                {
                    await transaction.RollbackAsync(ct);
                    return OperationResult<Order>.Fail($"Sản phẩm \"{item.ProductName}\" không còn khả dụng.");
                }

                if (item.Quantity <= 0)
                {
                    await transaction.RollbackAsync(ct);
                    return OperationResult<Order>.Fail($"Số lượng của \"{product.Name}\" không hợp lệ.");
                }

                if (product.StockQuantity < item.Quantity)
                {
                    await transaction.RollbackAsync(ct);
                    return OperationResult<Order>.Fail($"Sản phẩm \"{product.Name}\" chỉ còn {product.StockQuantity} sản phẩm trong kho.");
                }

                product.StockQuantity -= item.Quantity;

                var unitPrice = product.FinalPrice;
                subtotalAmount += unitPrice * item.Quantity;

                orderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductNameSnapshot = product.Name,
                    UnitPrice = unitPrice,
                    Quantity = item.Quantity
                });
            }

            var dbCoupons = await db.Coupons.ToListAsync(ct);
            var voucherRules = dbCoupons.Select(OrderDiscountHelper.ToVoucherRule).ToList();
            var discountResult = OrderDiscountHelper.Evaluate(subtotalAmount, couponCode, voucherRules);
            var totalAmount = Math.Max(0m, subtotalAmount - discountResult.DiscountAmount);

            if (!discountResult.IsAutoTier && !string.IsNullOrWhiteSpace(discountResult.AppliedCode))
            {
                var usedCoupon = dbCoupons.FirstOrDefault(c =>
                    string.Equals(c.Code, discountResult.AppliedCode, StringComparison.OrdinalIgnoreCase));
                if (usedCoupon is not null)
                {
                    usedCoupon.UsedCount += 1;
                }
            }

            var orderCode = $"NS{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";
            var order = new Order
            {
                OrderCode = orderCode,
                UserId = userId,
                ReceiverName = checkout.ReceiverName.Trim(),
                ShippingAddress = checkout.ShippingAddress.Trim(),
                ReceiverPhone = checkout.ReceiverPhone.Trim(),
                Note = checkout.Note?.Trim(),
                PaymentMethod = paymentMethod,
                PaymentStatus = initialPaymentStatus,
                TransactionId = transactionId,
                OrderStatus = initialPaymentStatus == PaymentStatus.Paid
                    ? OrderStatusCode.Confirmed
                    : OrderStatusCode.Pending,
                SubtotalAmount = subtotalAmount,
                DiscountAmount = discountResult.DiscountAmount,
                CouponCode = discountResult.AppliedCode,
                TotalAmount = totalAmount,
                CreatedAt = DateTime.UtcNow,
                OrderItems = orderItems
            };

            db.Orders.Add(order);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return OperationResult<Order>.Ok(order, "Đặt hàng thành công.");
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public Task<Order?> GetByOrderCodeAsync(string orderCode, int? userId = null, CancellationToken ct = default)
    {
        var query = db.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.User)
            .Where(o => o.OrderCode == orderCode);

        if (userId.HasValue)
            query = query.Where(o => o.UserId == userId.Value);

        return query.FirstOrDefaultAsync(ct);
    }

    public Task<Order?> GetByIdAsync(int orderId, CancellationToken ct = default)
    {
        return db.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);
    }

    public Task<List<Order>> GetByUserAsync(int userId, CancellationToken ct = default)
    {
        return db.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);
    }

    public Task<List<Order>> GetAllForAdminAsync(OrderStatusCode? status = null, CancellationToken ct = default)
    {
        var query = db.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .Include(o => o.User)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(o => o.OrderStatus == status.Value);

        return query.OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
    }

    public async Task<OperationResult> MarkPaymentSuccessAsync(
        string orderCode,
        string transactionId,
        CancellationToken ct = default)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.OrderCode == orderCode, ct);
        if (order is null)
            return OperationResult.Fail("Không tìm thấy đơn hàng.");

        if (order.PaymentStatus == PaymentStatus.Paid)
            return OperationResult.Ok("Đơn hàng đã được xác nhận thanh toán trước đó.");

        if (order.OrderStatus == OrderStatusCode.Cancelled || order.PaymentStatus == PaymentStatus.Failed)
            return OperationResult.Fail("Đơn hàng đã bị hủy và hoàn kho, không thể xác nhận thanh toán.");

        order.PaymentStatus = PaymentStatus.Paid;
        order.TransactionId = transactionId;
        if (order.OrderStatus == OrderStatusCode.Pending)
            order.OrderStatus = OrderStatusCode.Confirmed;

        await db.SaveChangesAsync(ct);
        return OperationResult.Ok("Xác nhận thanh toán thành công.");
    }

    public async Task<OperationResult> MarkPaymentFailedAsync(
        string orderCode,
        string? transactionId,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var order = await db.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderCode == orderCode, ct);

            if (order is null)
                return OperationResult.Fail("Không tìm thấy đơn hàng.");

            if (order.PaymentStatus != PaymentStatus.Paid)
            {
                if (order.PaymentStatus != PaymentStatus.Failed)
                {
                    var productIds = order.OrderItems.Select(i => i.ProductId).Distinct().ToList();
                    var products = await db.Products
                        .Where(p => productIds.Contains(p.Id))
                        .ToDictionaryAsync(p => p.Id, ct);

                    foreach (var item in order.OrderItems)
                    {
                        if (products.TryGetValue(item.ProductId, out var product))
                        {
                            product.StockQuantity += item.Quantity;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(order.CouponCode) &&
                        !string.Equals(order.CouponCode, OrderDiscountHelper.AutoTierCode, StringComparison.OrdinalIgnoreCase))
                    {
                        var coupon = await db.Coupons.FirstOrDefaultAsync(c => c.Code == order.CouponCode, ct);
                        if (coupon is not null && coupon.UsedCount > 0)
                        {
                            coupon.UsedCount -= 1;
                        }
                    }
                }

                order.PaymentStatus = PaymentStatus.Failed;
                order.OrderStatus = OrderStatusCode.Cancelled;
                if (!string.IsNullOrWhiteSpace(transactionId))
                    order.TransactionId = transactionId;

                await db.SaveChangesAsync(ct);
            }

            await transaction.CommitAsync(ct);
            return OperationResult.Ok("Đã cập nhật trạng thái thanh toán thất bại.");
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<OperationResult> UpdateStatusAsync(
        UpdateOrderStatusViewModel model,
        CancellationToken ct = default)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == model.OrderId, ct);
        if (order is null)
            return OperationResult.Fail("Không tìm thấy đơn hàng.");

        order.OrderStatus = model.OrderStatus;
        order.PaymentStatus = model.PaymentStatus;
        if (!string.IsNullOrWhiteSpace(model.TransactionId))
            order.TransactionId = model.TransactionId.Trim();

        await db.SaveChangesAsync(ct);
        return OperationResult.Ok("Cập nhật trạng thái đơn hàng thành công.");
    }
}
