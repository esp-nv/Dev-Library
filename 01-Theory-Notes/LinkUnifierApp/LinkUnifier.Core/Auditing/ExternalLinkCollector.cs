using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace LinkUnifier;

public static class ExternalLinkCollector
{
    private static readonly Regex HttpLinkRegex = new(
        @"\[[^\]]*\]\((?<url>https?://[^\s\)]+)\)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static void CollectAll(string rootNotesDir, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        stats.ExternalLinks.Clear();

        foreach (var fullPath in Directory.GetFiles(rootNotesDir, "*.md", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(rootNotesDir, fullPath).Replace('\\', '/');
            if (IsIgnored(rel, cfg)) continue;

            var lines = File.ReadAllLines(fullPath, enc);
            bool inCodeBlock = false;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.TrimStart().StartsWith("```"))
                {
                    inCodeBlock = !inCodeBlock;
                    continue;
                }
                if (inCodeBlock) continue;

                foreach (Match m in HttpLinkRegex.Matches(line))
                {
                    string url = m.Groups["url"].Value.Trim();
                    bool valid = Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                                 (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

                    stats.ExternalLinks.Add(new ExternalLinkRef
                    {
                        RelativeFile = rel,
                        LineNumber = i + 1,
                        Url = url,
                        IsValidSyntax = valid
                    });
                }
            }
        }
    }

    private static bool IsIgnored(string relPath, LinkUnifierConfig cfg)
    {
        foreach (var part in relPath.Split('/'))
            if (cfg.IgnoredFolders.Contains(part, StringComparer.OrdinalIgnoreCase))
                return true;
        return false;
    }
}
