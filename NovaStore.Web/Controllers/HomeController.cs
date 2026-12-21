using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Web.Helpers;

namespace NovaStore.Web.Controllers;

public class HomeController(
    IProductService productService,
    IOptions<SiteSettingsOptions> siteSettings) : Controller
{
    private readonly SiteSettingsOptions _site = siteSettings.Value;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var model = await productService.GetHomeDataAsync(ct);
        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request,
            _site,
            "Cửa hàng Thiết bị & Phụ kiện Công nghệ chính hãng",
            "NovaStore cung cấp laptop, bàn phím cơ, chuột gaming, tai nghe chống ồn và màn hình 4K chính hãng với giá ưu đãi, bảo hành uy tín và giao hàng nhanh toàn quốc.",
            canonicalPath: "/");

        return View(model);
    }

    [HttpGet("/lien-he")]
    public IActionResult Contact()
    {
        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request,
            _site,
            "Liên hệ & Hệ thống cửa hàng chính hãng",
            $"Liên hệ NovaStore tại {_site.Address}. Hỗ trợ tư vấn cấu hình, bảo hành thiết bị công nghệ và đặt hàng trực tuyến nhanh chóng qua hotline {_site.ContactPhone}.",
            canonicalPath: "/lien-he");

        return View(_site);
    }

    [HttpGet("/Error/{statusCode:int}")]
    public IActionResult ErrorPage(int statusCode)
    {
        Response.StatusCode = statusCode;
        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request,
            _site,
            statusCode == 404 ? "Không tìm thấy trang yêu cầu" : "Đã xảy ra lỗi hệ thống",
            "Trang bạn đang tìm kiếm không tồn tại hoặc tạm thời không khả dụng tại NovaStore. Vui lòng quay về trang chủ để tiếp tục mua sắm thiết bị công nghệ.",
            noIndex: true);

        ViewBag.StatusCode = statusCode;
        return View("Error");
    }
}
