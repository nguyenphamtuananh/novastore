using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Constants;
using NovaStore.Web.Helpers;

namespace NovaStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = DomainConstants.Roles.Admin)]
public class MarketingController(
    IEmailMarketingService marketingService,
    IOptions<SiteSettingsOptions> siteSettings) : Controller
{
    private readonly SiteSettingsOptions _site = siteSettings.Value;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = await marketingService.GetDashboardAsync(ct);
        ViewData["Title"] = "Email Marketing & Chiến dịch";
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendCampaign([Bind(Prefix = "NewCampaign")] SendCampaignViewModel newCampaign, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var dashboard = await marketingService.GetDashboardAsync(ct);
            dashboard.NewCampaign = newCampaign;
            ViewData["Title"] = "Email Marketing & Chiến dịch";
            return View("Index", dashboard);
        }

        var baseUrl = WebRequestHelper.GetBaseUrl(Request, _site);
        var result = await marketingService.SendCampaignAsync(newCampaign, baseUrl, ct);
        if (result.IsSuccess)
            TempData["Success"] = result.Message;
        else
            TempData["Error"] = result.ErrorMessage;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMailChimpDraft([Bind(Prefix = "NewCampaign")] SendCampaignViewModel newCampaign, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var dashboard = await marketingService.GetDashboardAsync(ct);
            dashboard.NewCampaign = newCampaign;
            ViewData["Title"] = "Email Marketing & Chiến dịch";
            return View("Index", dashboard);
        }

        var baseUrl = WebRequestHelper.GetBaseUrl(Request, _site);
        var result = await marketingService.SaveDraftToMailChimpAsync(newCampaign, baseUrl, ct);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? result.Message : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncTemplatesToMailChimp(CancellationToken ct)
    {
        var baseUrl = WebRequestHelper.GetBaseUrl(Request, _site);
        var result = await marketingService.SyncBuiltInTemplatesToMailChimpAsync(baseUrl, ct);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? result.Message : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }
}
