using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Web.Helpers;

namespace NovaStore.Web.Controllers;

public class SeoController(
    ICategoryService categoryService,
    IProductService productService,
    IOptions<SiteSettingsOptions> siteSettings) : Controller
{
    private readonly SiteSettingsOptions _site = siteSettings.Value;

    [HttpGet("/robots.txt")]
    [Produces("text/plain")]
    public IActionResult Robots()
    {
        var baseUrl = WebRequestHelper.GetBaseUrl(Request, _site);
        var sb = new StringBuilder();
        sb.AppendLine("User-agent: *");
        sb.AppendLine("Allow: /");
        sb.AppendLine("Disallow: /Admin");
        sb.AppendLine("Disallow: /Cart");
        sb.AppendLine("Disallow: /Payment");
        sb.AppendLine("Disallow: /gio-hang");
        sb.AppendLine("Disallow: /thanh-toan");
        sb.AppendLine($"Sitemap: {baseUrl}/sitemap.xml");
        return Content(sb.ToString(), "text/plain; charset=utf-8");
    }

    [HttpGet("/sitemap.xml")]
    [Produces("application/xml")]
    public async Task<IActionResult> Sitemap(CancellationToken ct)
    {
        var baseUrl = WebRequestHelper.GetBaseUrl(Request, _site);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

        var urls = new List<XElement>
        {
            BuildUrl(ns, $"{baseUrl}/", "daily", "1.0", DateTime.UtcNow),
            BuildUrl(ns, $"{baseUrl}/san-pham", "daily", "0.9", DateTime.UtcNow),
            BuildUrl(ns, $"{baseUrl}/lien-he", "monthly", "0.6", DateTime.UtcNow)
        };

        var categories = await categoryService.GetAllAsync(ct);
        foreach (var cat in categories)
        {
            urls.Add(BuildUrl(ns, $"{baseUrl}/danh-muc/{cat.Slug}", "weekly", "0.8", DateTime.UtcNow));
        }

        var products = await productService.GetActiveForSitemapAsync(ct);
        foreach (var product in products)
        {
            urls.Add(BuildUrl(ns, $"{baseUrl}/san-pham/{product.Slug}", "weekly", "0.8", product.CreatedAt));
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(ns + "urlset", urls));

        return Content(doc.ToString(SaveOptions.DisableFormatting), "application/xml; charset=utf-8");
    }

    private static XElement BuildUrl(XNamespace ns, string loc, string changeFreq, string priority, DateTime lastMod)
    {
        return new XElement(ns + "url",
            new XElement(ns + "loc", loc),
            new XElement(ns + "lastmod", lastMod.ToString("yyyy-MM-dd")),
            new XElement(ns + "changefreq", changeFreq),
            new XElement(ns + "priority", priority));
    }
}
