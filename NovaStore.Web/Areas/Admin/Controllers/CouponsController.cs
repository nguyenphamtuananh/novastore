using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Constants;

namespace NovaStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = DomainConstants.Roles.Admin)]
public class CouponsController(ICouponService couponService) : Controller
{
    public async Task<IActionResult> Index(string? q, CancellationToken ct)
    {
        var coupons = await couponService.GetAllForAdminAsync(q, ct);
        ViewBag.Query = q;
        ViewData["Title"] = "Quản lý mã giảm giá";
        return View(coupons);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm mã giảm giá";
        return View("Form", new CouponFormViewModel
        {
            IsActive = true,
            IsPercentage = true,
            DiscountValue = 5m,
            MaxDiscountAmount = 500_000m,
            MinOrderAmount = 1_000_000m
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CouponFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Thêm mã giảm giá";
            return View("Form", model);
        }

        var result = await couponService.CreateAsync(model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể tạo mã giảm giá.");
            ViewData["Title"] = "Thêm mã giảm giá";
            return View("Form", model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var coupon = await couponService.GetByIdAsync(id, ct);
        if (coupon is null)
            return NotFound();

        var vm = new CouponFormViewModel
        {
            Id = coupon.Id,
            Code = coupon.Code,
            Description = coupon.Description,
            IsPercentage = coupon.IsPercentage,
            DiscountValue = coupon.DiscountValue,
            MaxDiscountAmount = coupon.MaxDiscountAmount,
            MinOrderAmount = coupon.MinOrderAmount,
            UsageLimit = coupon.UsageLimit,
            ExpiresAt = coupon.ExpiresAt?.ToLocalTime().Date,
            IsActive = coupon.IsActive
        };

        ViewData["Title"] = "Chỉnh sửa mã giảm giá";
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CouponFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Chỉnh sửa mã giảm giá";
            return View("Form", model);
        }

        var result = await couponService.UpdateAsync(model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể cập nhật mã giảm giá.");
            ViewData["Title"] = "Chỉnh sửa mã giảm giá";
            return View("Form", model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken ct)
    {
        var result = await couponService.ToggleActiveAsync(id, ct);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? result.Message : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await couponService.DeleteAsync(id, ct);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? result.Message : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }
}
