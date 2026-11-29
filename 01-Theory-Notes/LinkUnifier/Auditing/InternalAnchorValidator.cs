using System;
using System.Collections.Generic;

namespace LinkUnifier;

public static class InternalAnchorValidator
{
    public static void Validate(
        string fullFilePath,
        string relFile,
        int lineNumber,
        string text,
        string rawTarget,
        string originalLink,
        Dictionary<string, HashSet<string>> headingCache,
        AuditStats stats,
        List<LinkIssue> issues,
        ref int nextId)
    {
        string anchor = Uri.UnescapeDataString(rawTarget.Substring(1)).Trim();

        if (!headingCache.TryGetValue(fullFilePath, out var anchors))
        {
            anchors = AnchorHelper.ExtractHeadingsAsAnchors(fullFilePath);
            headingCache[fullFilePath] = anchors;
        }

        if (anchors.Contains(anchor))
        {
            stats.ValidRefs.Add(new ValidRefInfo { RelativeFile = relFile, IsAnchorOnly = true });
            return;
        }

        string bestAnchor = AnchorHelper.FindBestAnchorMatch(anchor, anchors);
        string detailReason = rawTarget.Contains(' ')
            ? $"Котвата '{rawTarget}' съдържа излишни интервали"
            : $"Невалидна вътрешна котва '{rawTarget}'";

        issues.Add(new LinkIssue
        {
            Id = nextId++,
            RelativeFile = relFile,
            LineNumber = lineNumber,
            LinkText = text,
            LinkTarget = rawTarget,
            OriginalLink = originalLink,
            ProposedReplacement = $"[{text}](#{bestAnchor})",
            Reason = detailReason,
            IsAnchorOnly = true
        });
    }
}
