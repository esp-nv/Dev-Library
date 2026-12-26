using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace LinkUnifier;

public static class LinkScanner
{
    private static readonly Regex LinkRegex = new(@"\[([^\]]+)\]\(([^)]+)\)", RegexOptions.Compiled);
    private static readonly Regex InProgressRegex = new(@"\*\*([^*]+)\*\*\s*\*в разработка\*", RegexOptions.Compiled);

    public static List<LinkIssue> ScanAll(string rootNotesDir, AuditStats stats, LinkUnifierConfig? cfg = null)
    {
        cfg ??= new LinkUnifierConfig();
        stats.ValidRefs.Clear();
        stats.InProgressRefs.Clear();

        var allValidFiles = Directory.GetFiles(rootNotesDir, "*.*", SearchOption.AllDirectories)
            .Where(f => !LibraryPathHelper.IsIgnoredPath(f, rootNotesDir, cfg))
            .ToList();

        var mdFiles = allValidFiles
            .Where(f => f.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var headingCache = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var issues = new List<LinkIssue>();
        int nextId = 1;

        foreach (var file in mdFiles)
        {
            string relFile = LibraryPathHelper.NormalizeRelPath(rootNotesDir, file);
            var lines = File.ReadAllLines(file);
            bool inCodeBlock = false;

            for (int lineIdx = 0; lineIdx < lines.Length; lineIdx++)
            {
                string line = lines[lineIdx];
                if (line.TrimStart().StartsWith("```"))
                {
                    inCodeBlock = !inCodeBlock;
                    continue;
                }
                if (inCodeBlock) continue;

                foreach (Match _ in InProgressRegex.Matches(line))
                    stats.InProgressRefs.Add(new ValidRefInfo { RelativeFile = relFile, IsAnchorOnly = false });

                foreach (Match m in LinkRegex.Matches(line))
                {
                    string text = m.Groups[1].Value.Trim();
                    string target = m.Groups[2].Value.Trim();

                    if (IsExternalUri(target)) continue;

                    if (target.StartsWith("#"))
                    {
                        InternalAnchorValidator.Validate(
                            file, relFile, lineIdx + 1, text, target, m.Value,
                            headingCache, stats, issues, ref nextId);
                    }
                    else
                    {
                        RelativeLinkValidator.Validate(
                            file, relFile, lineIdx + 1, text, target, m.Value,
                            rootNotesDir, allValidFiles, headingCache, stats, issues, ref nextId);
                    }
                }
            }
        }

        stats.LastAuditIssues = issues;
        return issues;
    }

    private static bool IsExternalUri(string target) =>
        target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
        target.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
        target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
        target.StartsWith("tel:", StringComparison.OrdinalIgnoreCase);
}
