using System.Text.RegularExpressions;

namespace NovaStore.Application.Helpers;

public static partial class HtmlSanitizerHelper
{
    public static string Sanitize(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;

        var sanitized = html;

        // Remove dangerous paired blocks entirely
        sanitized = DangerousBlockRegex().Replace(sanitized, string.Empty);

        // Remove dangerous standalone / void tags
        sanitized = DangerousSingleTagRegex().Replace(sanitized, string.Empty);

        // Remove inline event handlers (onclick, onerror, onload, etc.)
        sanitized = EventHandlerDoubleQuotedRegex().Replace(sanitized, string.Empty);
        sanitized = EventHandlerSingleQuotedRegex().Replace(sanitized, string.Empty);
        sanitized = EventHandlerUnquotedRegex().Replace(sanitized, string.Empty);

        // Neutralize javascript:, vbscript:, and data:text/html URIs in href/src
        sanitized = DangerousUriRegex().Replace(sanitized, "$1$2#$2");

        return sanitized;
    }

    [GeneratedRegex(@"<\s*(script|iframe|object|embed|style|form|meta|link|base)\b[^>]*>.*?<\s*/\s*\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex DangerousBlockRegex();

    [GeneratedRegex(@"<\s*/?\s*(script|iframe|object|embed|style|form|input|button|textarea|select|meta|link|base)\b[^>]*/?\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex DangerousSingleTagRegex();

    [GeneratedRegex(@"\s+on[a-z]+\s*=\s*""[^""]*""", RegexOptions.IgnoreCase)]
    private static partial Regex EventHandlerDoubleQuotedRegex();

    [GeneratedRegex(@"\s+on[a-z]+\s*=\s*'[^']*'", RegexOptions.IgnoreCase)]
    private static partial Regex EventHandlerSingleQuotedRegex();

    [GeneratedRegex(@"\s+on[a-z]+\s*=\s*[^\s>]+", RegexOptions.IgnoreCase)]
    private static partial Regex EventHandlerUnquotedRegex();

    [GeneratedRegex(@"(\b(?:href|src|formaction)\s*=\s*)([""'])\s*(?:javascript|vbscript|data\s*:\s*text/html)[^""']*\2", RegexOptions.IgnoreCase)]
    private static partial Regex DangerousUriRegex();
}
