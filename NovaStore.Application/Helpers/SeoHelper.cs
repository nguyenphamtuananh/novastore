using System.Net;
using System.Text.RegularExpressions;

namespace NovaStore.Application.Helpers;

public static partial class SeoHelper
{
    private const int MinTitleLength = 35;
    private const int MaxTitleLength = 65;
    private const int MinDescLength = 140;
    private const int MaxDescLength = 158;

    private const string DefaultDescSuffix =
        " Mua hàng chính hãng tại NovaStore, bảo hành uy tín, giao nhanh toàn quốc, hỗ trợ trả góp và thanh toán trực tuyến an toàn.";

    public static string BuildTitle(string? pageTitle, string siteName = "NovaStore")
    {
        var raw = CleanText(pageTitle);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return $"{siteName} - Cửa hàng Thiết bị & Phụ kiện Công nghệ chính hãng";
        }

        var full = raw.Contains(siteName, StringComparison.OrdinalIgnoreCase)
            ? raw
            : $"{raw} | {siteName}";

        if (full.Length < MinTitleLength)
        {
            full = $"{raw} chính hãng giá tốt | {siteName}";
        }

        if (full.Length > MaxTitleLength)
        {
            var suffix = $" | {siteName}";
            var maxBase = Math.Max(10, MaxTitleLength - suffix.Length);
            var trimmed = TruncateAtWordBoundary(raw, maxBase);
            full = $"{trimmed}{suffix}";
            if (full.Length > MaxTitleLength)
            {
                full = TruncateAtWordBoundary(full, MaxTitleLength);
            }
        }

        return full;
    }

    public static string BuildMetaDescription(params string?[] candidates)
    {
        var combinedParts = candidates
            .Select(CleanText)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var text = string.Join(" ", combinedParts);
        if (string.IsNullOrWhiteSpace(text))
        {
            text = "NovaStore chuyên cung cấp laptop, bàn phím cơ, chuột gaming, tai nghe và màn hình chính hãng với mức giá cạnh tranh cùng dịch vụ hậu mãi tận tâm.";
        }

        text = CleanText(text);

        if (text.Length < MinDescLength)
        {
            text = CleanText(text + DefaultDescSuffix);
        }

        if (text.Length < MinDescLength)
        {
            text = CleanText(text + " Liên hệ NovaStore để nhận tư vấn cấu hình phù hợp và ưu đãi mới nhất hôm nay.");
        }

        if (text.Length > MaxDescLength)
        {
            text = TruncateAtWordBoundary(text, MaxDescLength - 1);
            text = TrimDanglingWords(text);
            text = text.TrimEnd(',', ';', '-', ' ', '.');
            text += ".";
        }

        if (text.Length < MinDescLength)
        {
            var pad = " Đặt mua ngay tại NovaStore.";
            if (text.Length + pad.Length <= MaxDescLength)
                text += pad;
        }

        return text;
    }

    public static string ToAbsoluteUrl(string baseUrl, string? path)
    {
        var normalizedBase = (baseUrl ?? string.Empty).Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(path))
            return normalizedBase;

        var trimmed = path.Trim();
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        if (!trimmed.StartsWith('/'))
            trimmed = "/" + trimmed;

        return normalizedBase + trimmed;
    }

    public static string RewriteHtmlRelativeLinks(string html, string baseUrl)
    {
        if (string.IsNullOrEmpty(html) || string.IsNullOrWhiteSpace(baseUrl))
            return html;

        var normalizedBase = baseUrl.Trim().TrimEnd('/');
        return RelativeLinkRegex().Replace(html, match =>
        {
            var attr = match.Groups["attr"].Value;
            var quote = match.Groups["quote"].Value;
            var path = match.Groups["path"].Value;
            return $"{attr}={quote}{normalizedBase}{path}{quote}";
        });
    }

    public static string CleanText(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var decoded = WebUtility.HtmlDecode(input);
        var noHtml = HtmlTagRegex().Replace(decoded, " ");
        var noEmptyParens = EmptyParensRegex().Replace(noHtml, " ");
        var collapsed = MultiWhitespaceRegex().Replace(noEmptyParens, " ").Trim();
        return collapsed;
    }

    private static readonly HashSet<string> DanglingWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "tại", "của", "và", "với", "cho", "từ", "trong", "đến", "ở", "về",
        "để", "khi", "như", "hay", "hoặc", "theo", "bằng", "là", "các", "những",
        "một", "trên", "dưới", "hỗ", "trợ", "bảo", "gồm", "đầy"
    };

    private static string TrimDanglingWords(string text)
    {
        var result = text.TrimEnd(',', ';', '-', ' ', '.');
        while (result.Contains(' '))
        {
            var lastSpace = result.LastIndexOf(' ');
            var lastWord = result[(lastSpace + 1)..].TrimEnd(',', ';', '-', ' ', '.');
            if (!DanglingWords.Contains(lastWord) || lastSpace < MinDescLength - 20)
                break;

            result = result[..lastSpace].TrimEnd(',', ';', '-', ' ', '.');
        }
        return result;
    }

    private static string TruncateAtWordBoundary(string text, int maxLength)
    {
        if (text.Length <= maxLength)
            return text;

        var slice = text[..maxLength];
        var lastSpace = slice.LastIndexOf(' ');
        if (lastSpace > maxLength / 2)
        {
            return slice[..lastSpace].TrimEnd(',', ';', '-', ' ');
        }

        return slice.TrimEnd(',', ';', '-', ' ');
    }

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\(\s*\)|\[\s*\]")]
    private static partial Regex EmptyParensRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiWhitespaceRegex();

    [GeneratedRegex(@"(?<attr>\b(?:href|src))\s*=\s*(?<quote>[""'])(?<path>\/(?!\/)[^""']*)\k<quote>", RegexOptions.IgnoreCase)]
    private static partial Regex RelativeLinkRegex();
}
