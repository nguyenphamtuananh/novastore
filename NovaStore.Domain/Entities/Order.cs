using NovaStore.Domain.Enums;

namespace NovaStore.Domain.Entities;

public class Order
{
    public int Id { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string ReceiverName { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string ReceiverPhone { get; set; } = string.Empty;
    public string? Note { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cod;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public string? TransactionId { get; set; }
    public OrderStatusCode OrderStatus { get; set; } = OrderStatusCode.Pending;
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? CouponCode { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
