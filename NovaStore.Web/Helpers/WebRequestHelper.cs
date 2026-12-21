using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.Options;

namespace NovaStore.Web.Helpers;

public static class WebRequestHelper
{
    public static string GetBaseUrl(HttpRequest request, SiteSettingsOptions siteSettings)
    {
        if (!string.IsNullOrWhiteSpace(siteSettings.BaseUrl))
            return siteSettings.BaseUrl.Trim().TrimEnd('/');

        return $"{request.Scheme}://{request.Host}".TrimEnd('/');
    }

    public static SeoMetadata BuildSeo(
        HttpRequest request,
        SiteSettingsOptions siteSettings,
        string? pageTitle,
        string? description = null,
        string? ogImagePath = null,
        string ogType = "website",
        string? canonicalPath = null,
        string? jsonLd = null,
        bool noIndex = false)
    {
        var baseUrl = GetBaseUrl(request, siteSettings);
        var path = canonicalPath ?? request.Path.Value ?? "/";

        return new SeoMetadata
        {
            Title = SeoHelper.BuildTitle(pageTitle, siteSettings.SiteName),
            Description = SeoHelper.BuildMetaDescription(description),
            CanonicalUrl = SeoHelper.ToAbsoluteUrl(baseUrl, path),
            OgImageUrl = SeoHelper.ToAbsoluteUrl(baseUrl, ogImagePath ?? siteSettings.DefaultOgImage),
            OgType = ogType,
            JsonLd = jsonLd,
            NoIndex = noIndex
        };
    }

    public static string GetClientIp(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            var first = forwarded.Split(',')[0].Trim();
            if (!string.IsNullOrWhiteSpace(first))
                return first;
        }

        return context.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "127.0.0.1";
    }
}
