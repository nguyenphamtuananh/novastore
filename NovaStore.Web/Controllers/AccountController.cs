using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NovaStore.Application.DTOs;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Entities;
using NovaStore.Web.Helpers;

namespace NovaStore.Web.Controllers;

public class AccountController(
    IAuthService authService,
    IOrderService orderService,
    IFileStorageService fileStorage,
    IOptions<SiteSettingsOptions> siteSettings) : Controller
{
    private readonly SiteSettingsOptions _site = siteSettings.Value;

    [HttpGet("/dang-nhap")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request, _site, "Đăng nhập tài khoản NovaStore",
            "Đăng nhập vào tài khoản NovaStore để theo dõi đơn hàng, quản lý thông tin giao hàng và thanh toán nhanh chóng qua nhiều cổng thanh toán.",
            noIndex: true);

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/dang-nhap")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Đăng nhập tài khoản NovaStore", noIndex: true);
            return View(model);
        }

        var result = await authService.AuthenticateAsync(model.UsernameOrEmail, model.Password, ct);
        if (!result.IsSuccess || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Đăng nhập thất bại.");
            ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Đăng nhập tài khoản NovaStore", noIndex: true);
            return View(model);
        }

        await SignInUserAsync(result.Data, model.RememberMe);
        TempData["Success"] = $"Chào mừng {result.Data.FullName} quay trở lại!";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return result.Data.Role == "Admin"
            ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
            : RedirectToAction("Index", "Home");
    }

    [HttpGet("/dang-ky")]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request, _site, "Đăng ký thành viên NovaStore",
            "Tạo tài khoản NovaStore miễn phí để mua sắm thiết bị công nghệ chính hãng, tích lũy ưu đãi và quản lý lịch sử đơn hàng tiện lợi.",
            noIndex: true);

        return View(new RegisterViewModel());
    }

    [HttpPost("/dang-ky")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Đăng ký thành viên NovaStore", noIndex: true);
            return View(model);
        }

        var result = await authService.RegisterAsync(model, ct);
        if (!result.IsSuccess || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Đăng ký thất bại.");
            ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Đăng ký thành viên NovaStore", noIndex: true);
            return View(model);
        }

        await SignInUserAsync(result.Data, rememberMe: false);
        TempData["Success"] = "Đăng ký tài khoản thành công!";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost("/dang-xuat")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Bạn đã đăng xuất an toàn.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet("/tai-khoan")]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        var user = await authService.GetByIdAsync(GetCurrentUserId(), ct);
        if (user is null)
            return RedirectToAction(nameof(Login));

        var vm = new ProfileViewModel
        {
            Username = user.Username,
            Email = user.Email,
            AvatarUrl = user.AvatarUrl,
            FullName = user.FullName,
            Phone = user.Phone,
            Address = user.Address,
            DateOfBirth = user.DateOfBirth
        };

        ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Thông tin tài khoản cá nhân", noIndex: true);
        return View(vm);
    }

    [Authorize]
    [HttpPost("/tai-khoan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model, IFormFile? avatarFile, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var currentUser = await authService.GetByIdAsync(userId, ct);
        if (currentUser is null)
            return RedirectToAction(nameof(Login));

        model.Username = currentUser.Username;
        model.Email = currentUser.Email;
        model.AvatarUrl = currentUser.AvatarUrl;

        string? newAvatarUrl = null;
        if (avatarFile is { Length: > 0 })
        {
            await using var stream = avatarFile.OpenReadStream();
            var upload = await fileStorage.SaveImageAsync(new FileUploadRequest
            {
                Content = stream,
                FileName = avatarFile.FileName,
                Length = avatarFile.Length,
                Folder = "avatars"
            }, ct);

            if (!upload.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, upload.ErrorMessage ?? "Tải ảnh đại diện thất bại.");
            }
            else
            {
                fileStorage.DeleteIfLocalUpload(currentUser.AvatarUrl);
                newAvatarUrl = upload.PublicUrl;
            }
        }

        if (!ModelState.IsValid)
        {
            ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Thông tin tài khoản cá nhân", noIndex: true);
            return View(model);
        }

        var result = await authService.UpdateProfileAsync(userId, model, newAvatarUrl, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Cập nhật thất bại.");
            ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Thông tin tài khoản cá nhân", noIndex: true);
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    [HttpGet("/don-hang-cua-toi")]
    public async Task<IActionResult> MyOrders(CancellationToken ct)
    {
        var orders = await orderService.GetByUserAsync(GetCurrentUserId(), ct);
        ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Lịch sử đơn hàng của tôi", noIndex: true);
        return View(orders);
    }

    [HttpGet("/khong-co-quyen")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["Seo"] = WebRequestHelper.BuildSeo(Request, _site, "Không có quyền truy cập", noIndex: true);
        return View();
    }

    private async Task SignInUserAsync(AppUser user, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.GivenName, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var props = new AuthenticationProperties
        {
            IsPersistent = rememberMe,
            ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
    }

    private int GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : 0;
    }
}
