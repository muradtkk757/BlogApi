using System.Text.RegularExpressions;

namespace BlogApi.Utils;

public static partial class SlugHelper
{
    public static string Generate(string input)
    {
        var lower = input.Trim().ToLowerInvariant();
        var cleaned = NonAlphanumericRegex().Replace(lower, "-");
        var collapsed = MultipleHyphensRegex().Replace(cleaned, "-").Trim('-');
        return string.IsNullOrEmpty(collapsed) ? "item" : collapsed;
    }

    public static string WithShortSuffix(string baseSlug, int maxLength = 200)
    {
        var suffix = $"-{Guid.NewGuid().ToString("N")[..6]}";
        var allowedBaseLength = Math.Max(1, maxLength - suffix.Length);
        var trimmed = baseSlug.Length > allowedBaseLength
            ? baseSlug[..allowedBaseLength].TrimEnd('-')
            : baseSlug;
        return $"{trimmed}{suffix}";
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRegex();

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultipleHyphensRegex();
}
