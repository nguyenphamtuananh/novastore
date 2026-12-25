using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NovaStore.Application.Helpers;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Web.Helpers;

namespace NovaStore.Web.Controllers;

public class ProductsController(
    IProductService productService,
    IOptions<SiteSettingsOptions> siteSettings) : Controller
{
    private static readonly JsonSerializerOptions JsonLdOptions = new()
    {
        Encoder = JavaScriptEncoder.Create(
            UnicodeRanges.BasicLatin,
            UnicodeRanges.Latin1Supplement,
            UnicodeRanges.LatinExtendedA,
            UnicodeRanges.LatinExtendedB,
            UnicodeRanges.LatinExtendedAdditional,
            UnicodeRanges.GeneralPunctuation,
            UnicodeRanges.CurrencySymbols)
    };

    private readonly SiteSettingsOptions _site = siteSettings.Value;

    [HttpGet("/san-pham")]
    public async Task<IActionResult> Index(
        [FromQuery] string? q,
        [FromQuery] string? sort,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int page = 1,
        CancellationToken ct = default)
    {
        var model = await productService.GetCatalogAsync(null, q, sort, page, 12, minPrice, maxPrice, ct);
        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request,
            _site,
            string.IsNullOrWhiteSpace(q) ? "Tất cả sản phẩm công nghệ chính hãng" : $"Tìm kiếm sản phẩm: {q}",
            "Khám phá trọn bộ laptop, bàn phím cơ, chuột gaming, tai nghe chống ồn, màn hình 4K và phụ kiện công nghệ chính hãng giá tốt tại NovaStore. Đổi trả dễ dàng toàn quốc.",
            canonicalPath: "/san-pham");

        return View(model);
    }

    [HttpGet("/danh-muc/{slug}")]
    public async Task<IActionResult> Category(
        string slug,
        [FromQuery] string? q,
        [FromQuery] string? sort,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int page = 1,
        CancellationToken ct = default)
    {
        var model = await productService.GetCatalogAsync(slug, q, sort, page, 12, minPrice, maxPrice, ct);
        if (model.CurrentCategory is null)
            return NotFound();

        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request,
            _site,
            $"{model.CurrentCategory.Name} chính hãng giá tốt",
            SeoHelper.BuildMetaDescription(model.CurrentCategory.Description, $"Danh mục {model.CurrentCategory.Name} tại NovaStore."),
            ogImagePath: model.CurrentCategory.ImageUrl,
            canonicalPath: $"/danh-muc/{model.CurrentCategory.Slug}");

        return View("Index", model);
    }

    [HttpGet("/san-pham/{slug}")]
    public async Task<IActionResult> DetailBySlug(string slug, CancellationToken ct)
    {
        var baseUrl = WebRequestHelper.GetBaseUrl(Request, _site);
        var shareUrl = SeoHelper.ToAbsoluteUrl(baseUrl, $"/san-pham/{slug}");
        var model = await productService.GetDetailBySlugAsync(slug, shareUrl, baseUrl, ct);
        if (model is null)
            return NotFound();

        var p = model.Product;
        var jsonLdObj = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Product",
            ["name"] = p.Name,
            ["image"] = new[] { model.AbsoluteImageUrl },
            ["description"] = SeoHelper.BuildMetaDescription(p.MetaDescription, p.ShortDescription, p.Name),
            ["sku"] = $"NS-{p.Id:D5}",
            ["brand"] = new Dictionary<string, string>
            {
                ["@type"] = "Brand",
                ["name"] = p.Supplier?.CompanyName ?? "NovaStore"
            },
            ["offers"] = new Dictionary<string, object>
            {
                ["@type"] = "Offer",
                ["url"] = shareUrl,
                ["priceCurrency"] = "VND",
                ["price"] = p.FinalPrice,
                ["availability"] = p.StockQuantity > 0
                    ? "https://schema.org/InStock"
                    : "https://schema.org/OutOfStock"
            }
        };

        ViewData["Seo"] = WebRequestHelper.BuildSeo(
            Request,
            _site,
            string.IsNullOrWhiteSpace(p.MetaTitle) ? p.Name : p.MetaTitle,
            SeoHelper.BuildMetaDescription(p.MetaDescription, p.ShortDescription, p.Name),
            ogImagePath: p.ImageUrl,
            ogType: "product",
            canonicalPath: $"/san-pham/{p.Slug}",
            jsonLd: JsonSerializer.Serialize(jsonLdObj, JsonLdOptions));

        return View("Detail", model);
    }

    // Legacy ID-based URL -> HTTP 301 Permanent Redirect to SEO-friendly slug URL
    [HttpGet("/Products/Detail/{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken ct)
    {
        var product = await productService.GetByIdAsync(id, includeInactive: false, ct);
        if (product is null)
            return NotFound();

        return RedirectPermanent($"/san-pham/{product.Slug}");
    }
}
