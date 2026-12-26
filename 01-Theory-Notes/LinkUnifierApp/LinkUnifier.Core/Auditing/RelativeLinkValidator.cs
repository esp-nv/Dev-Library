using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LinkUnifier;

public static class RelativeLinkValidator
{
    public static void Validate(
        string fullFilePath,
        string relFile,
        int lineNumber,
        string text,
        string rawTarget,
        string originalLink,
        string rootNotesDir,
        List<string> allValidFiles,
        Dictionary<string, HashSet<string>> headingCache,
        AuditStats stats,
        List<LinkIssue> issues,
        ref int nextId)
    {
        string[] parts = rawTarget.Split('#');
        string targetPathPart = parts.First().Trim();
        string anchorPart = parts.Length > 1 ? Uri.UnescapeDataString(parts.ElementAt(1)).Trim() : "";

        string baseDir = Path.GetDirectoryName(fullFilePath) ?? rootNotesDir;
        string resolvedPath = Path.GetFullPath(Path.Combine(baseDir, targetPathPart));

        bool exists = File.Exists(resolvedPath) || Directory.Exists(resolvedPath);
        if (!exists)
        {
            string proposed = LinkResolver.FindBestReplacement(
                fullFilePath, text, rawTarget, rootNotesDir, allValidFiles, out string reason);

            issues.Add(new LinkIssue
            {
                Id = nextId++,
                RelativeFile = relFile,
                LineNumber = lineNumber,
                LinkText = text,
                LinkTarget = rawTarget,
                OriginalLink = originalLink,
                ProposedReplacement = proposed,
                Reason = reason,
                IsAnchorOnly = false
            });
            return;
        }

        if (!string.IsNullOrEmpty(anchorPart) &&
            File.Exists(resolvedPath) &&
            resolvedPath.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
        {
            if (!headingCache.TryGetValue(resolvedPath, out var targetAnchors))
            {
                targetAnchors = AnchorHelper.ExtractHeadingsAsAnchors(resolvedPath);
                headingCache[resolvedPath] = targetAnchors;
            }

            if (!targetAnchors.Contains(anchorPart))
            {
                string bestAnchor = AnchorHelper.FindBestAnchorMatch(anchorPart, targetAnchors);
                string relTarget = LinkResolver.MakeRelative(baseDir, resolvedPath);

                issues.Add(new LinkIssue
                {
                    Id = nextId++,
                    RelativeFile = relFile,
                    LineNumber = lineNumber,
                    LinkText = text,
                    LinkTarget = rawTarget,
                    OriginalLink = originalLink,
                    ProposedReplacement = $"[{text}]({relTarget}#{bestAnchor})",
                    Reason = $"Файлът съществува, но котва '#{anchorPart}' липсва в него",
                    IsAnchorOnly = true
                });
                return;
            }
        }

        stats.ValidRefs.Add(new ValidRefInfo { RelativeFile = relFile, IsAnchorOnly = false });
    }
}
