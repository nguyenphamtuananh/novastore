using Microsoft.EntityFrameworkCore;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Constants;
using NovaStore.Domain.Enums;
using NovaStore.Infrastructure.Persistence;

namespace NovaStore.Infrastructure.Services;

public class AdminDashboardService(NovaStoreDbContext db) : IAdminDashboardService
{
    public async Task<AdminDashboardViewModel> GetDashboardAsync(CancellationToken ct = default)
    {
        var totalProducts = await db.Products.CountAsync(ct);
        var totalCategories = await db.Categories.CountAsync(ct);
        var totalOrders = await db.Orders.CountAsync(ct);
        var pendingOrders = await db.Orders.CountAsync(o => o.OrderStatus == OrderStatusCode.Pending, ct);
        var totalCustomers = await db.AppUsers.CountAsync(u => u.Role == DomainConstants.Roles.Customer, ct);
        var totalSubscribers = await db.NewsletterSubscribers.CountAsync(ct);
        var revenueAmounts = await db.Orders
            .Where(o => o.OrderStatus != OrderStatusCode.Cancelled &&
                        (o.PaymentStatus == PaymentStatus.Paid || o.OrderStatus == OrderStatusCode.Completed))
            .Select(o => o.TotalAmount)
            .ToListAsync(ct);
        var totalRevenue = revenueAmounts.Sum();

        var recentOrders = await db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Take(6)
            .ToListAsync(ct);

        var lowStockProducts = await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.StockQuantity <= 10)
            .OrderBy(p => p.StockQuantity)
            .Take(6)
            .ToListAsync(ct);

        return new AdminDashboardViewModel
        {
            TotalProducts = totalProducts,
            TotalCategories = totalCategories,
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            TotalCustomers = totalCustomers,
            TotalSubscribers = totalSubscribers,
            TotalRevenue = totalRevenue,
            RecentOrders = recentOrders,
            LowStockProducts = lowStockProducts
        };
    }
}
