using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Constants;
using NovaStore.Domain.Enums;

namespace NovaStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = DomainConstants.Roles.Admin)]
public class OrdersController(IOrderService orderService) : Controller
{
    public async Task<IActionResult> Index(OrderStatusCode? status, CancellationToken ct)
    {
        var orders = await orderService.GetAllForAdminAsync(status, ct);
        ViewBag.CurrentStatus = status;
        ViewData["Title"] = "Quản lý đơn hàng";
        return View(orders);
    }

    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var order = await orderService.GetByIdAsync(id, ct);
        if (order is null)
            return NotFound();

        ViewData["Title"] = $"Đơn hàng {order.OrderCode}";
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(UpdateOrderStatusViewModel model, CancellationToken ct)
    {
        var result = await orderService.UpdateStatusAsync(model, ct);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? result.Message : result.ErrorMessage;
        return RedirectToAction(nameof(Detail), new { id = model.OrderId });
    }
}
