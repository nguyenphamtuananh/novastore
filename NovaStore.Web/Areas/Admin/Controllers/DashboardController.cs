using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NovaStore.Application.Interfaces;
using NovaStore.Domain.Constants;

namespace NovaStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = DomainConstants.Roles.Admin)]
public class DashboardController(IAdminDashboardService dashboardService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = await dashboardService.GetDashboardAsync(ct);
        ViewData["Title"] = "Bảng điều khiển quản trị";
        return View(model);
    }
}
