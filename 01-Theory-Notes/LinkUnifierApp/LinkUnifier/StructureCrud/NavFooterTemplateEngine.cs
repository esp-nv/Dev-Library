using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace LinkUnifier;

public static class NavFooterTemplateEngine
{
    public static string NormalizeForCompare(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        return Regex.Replace(text.Trim(), @"\s+", " ").ToLowerInvariant();
    }

    public static bool HasNavbar(string[] lines) =>
        lines.Where(l => !string.IsNullOrWhiteSpace(l)).Take(10)
             .Any(l => l.Contains($"{LibraryConstants.ReadmeFileName})", StringComparison.OrdinalIgnoreCase) || l.Contains("🏠"));

    public static bool HasFooter(string[] lines) =>
        lines.Where(l => !string.IsNullOrWhiteSpace(l)).TakeLast(10)
             .Any(l => l.Contains($"{LibraryConstants.ReadmeFileName})", StringComparison.OrdinalIgnoreCase) || l.Contains("⬅️") || l.Contains("➡️") || l.Contains("🏠"));

    public static bool HasCopyright(string[] lines, string marker) =>
        lines.Any(l => NormalizeForCompare(l).Contains(NormalizeForCompare(marker)));

    public static string BuildUpdatedNavFooter(string content, string preset)
    {
        var lines = RemoveNavFooterLines(content.Replace("\r\n", "\n").Split('\n').ToList());
        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0])) lines.RemoveAt(0);
        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1])) lines.RemoveAt(lines.Count - 1);

        string navBar = preset switch
        {
            "COMPACT_DOT" => "> 🏠 [Към съдържанието](README.md) • 📚 Документация",
            "SPLIT_MINIMAL_TOP" => "> 🏠 [Начало](README.md)",
            _ => "> [🏠 Към съдържанието на модула](README.md) | [⬆️ Нагоре](../README.md)"
        };

        string footerBar = preset switch
        {
            "COMPACT_DOT" => "---\n> 🏠 [Към съдържанието](README.md) • ⬆️ [Нагоре](../README.md)",
            _ => "---\n> [🏠 Към съдържанието на модула](README.md) | [⬆️ Нагоре](../README.md)"
        };

        var result = new List<string> { navBar, "" };
        result.AddRange(lines);
        result.Add("");
        result.Add(footerBar);

        return string.Join(Environment.NewLine, result) + Environment.NewLine;
    }

    public static string BuildUpdatedCopyright(string content, string copyrightText)
    {
        var lines = content.Replace("\r\n", "\n").Split('\n')
            .Where(l => !l.Contains(LibraryConstants.CopyrightMarker, StringComparison.OrdinalIgnoreCase)
                        && !l.Trim().StartsWith("© 2026", StringComparison.OrdinalIgnoreCase))
            .ToList();

        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
            lines.RemoveAt(lines.Count - 1);

        lines.Add("");
        lines.Add($"*{copyrightText}*");
        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    public static List<string> RemoveNavFooterLines(List<string> lines)
    {
        return lines.Where(l =>
        {
            string t = l.Trim();
            return !(t.StartsWith(">") && (t.Contains("README.md)") || t.Contains("🏠") || t.Contains("⬅️") || t.Contains("➡️")));
        }).ToList();
    }
}
