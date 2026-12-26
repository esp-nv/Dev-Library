using System.Text.RegularExpressions;

namespace LinkUnifier;

public static class NavigationLineHelper
{
    public static void MarkSameLineHandled(
        IReadOnlyList<LinkIssue> allIssues,
        LinkIssue currentIssue,
        HashSet<int> handledIds)
    {
        foreach (var sameLine in allIssues.Where(x =>
            x.RelativeFile.Equals(currentIssue.RelativeFile, StringComparison.OrdinalIgnoreCase) &&
            x.LineNumber == currentIssue.LineNumber))
        {
            handledIds.Add(sameLine.Id);
        }
    }

    public static bool IsNavigationLine(string line)
    {
        string trimmed = (line ?? "").Trim();
        int linkCount = trimmed.Split("](", StringSplitOptions.None).Length - 1;
        if (linkCount < 2)
            return false;

        return trimmed.Contains(" | ", StringComparison.Ordinal) ||
               trimmed.Contains(" • ", StringComparison.Ordinal) ||
               trimmed.Contains(" · ", StringComparison.Ordinal) ||
               trimmed.Contains(" / ", StringComparison.Ordinal) ||
               trimmed.Contains(" > ", StringComparison.Ordinal) ||
               trimmed.Contains("Главен Портал", StringComparison.OrdinalIgnoreCase) ||
               trimmed.Contains("Инженерна Библиотека", StringComparison.OrdinalIgnoreCase) ||
               trimmed.Contains("Начало", StringComparison.OrdinalIgnoreCase) ||
               trimmed.Contains("Предишен", StringComparison.OrdinalIgnoreCase) ||
               trimmed.Contains("Следващ", StringComparison.OrdinalIgnoreCase) ||
               trimmed.Contains("Назад", StringComparison.OrdinalIgnoreCase) ||
               trimmed.Contains("Нагоре", StringComparison.OrdinalIgnoreCase);
    }

    public static List<(string BrokenLink, string FixedLink)> GetLineLinkPairs(
        string currentLine,
        string fullFilePath,
        string rootNotesDir,
        string currentOriginalLink,
        string currentProposedReplacement)
    {
        var pairs = new List<(string BrokenLink, string FixedLink)>();
        string cleanCurrentProposed = AuditLineTextHelper.CleanupDuplicateInProgressMarker(currentProposedReplacement);
        pairs.Add((currentOriginalLink, cleanCurrentProposed));

        if (!IsNavigationLine(currentLine))
            return pairs;

        var matches = Regex.Matches(
            currentLine,
            @"\[(?<text>[^\]]+)\]\((?<target>[^)#]+)(?<anchor>#[^)]+)?\)");

        foreach (Match m in matches)
        {
            string fullMatch = m.Value;
            if (string.Equals(fullMatch, currentOriginalLink, StringComparison.Ordinal))
                continue;

            string text = m.Groups["text"].Value;
            string target = m.Groups["target"].Value.Trim();
            string anchor = m.Groups["anchor"].Value;

            if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string fileDir = Path.GetDirectoryName(fullFilePath) ?? rootNotesDir;
            string candidatePath = Path.GetFullPath(Path.Combine(fileDir, target.Replace('/', Path.DirectorySeparatorChar)));
            if (File.Exists(candidatePath))
                continue;

            var top = LinkResolver.FindTopSuggestions(fullFilePath, target, rootNotesDir);
            if (top.Count > 0)
                pairs.Add((fullMatch, $"[{text}]({top[0]}{anchor})"));
        }

        return pairs;
    }

    public static string BuildFullNavigationReplacement(
        string currentLine,
        string fullFilePath,
        string rootNotesDir,
        string currentOriginalLink,
        string currentProposedReplacement)
    {
        string updated = AuditLineTextHelper.ReplaceFirst(currentLine, currentOriginalLink, currentProposedReplacement);

        var matches = Regex.Matches(
            updated,
            @"\[(?<text>[^\]]+)\]\((?<target>[^)#]+)(?<anchor>#[^)]+)?\)");

        foreach (Match m in matches)
        {
            string fullMatch = m.Value;
            string text = m.Groups["text"].Value;
            string target = m.Groups["target"].Value.Trim();
            string anchor = m.Groups["anchor"].Value;

            if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string fileDir = Path.GetDirectoryName(fullFilePath) ?? rootNotesDir;
            string candidatePath = Path.GetFullPath(Path.Combine(fileDir, target.Replace('/', Path.DirectorySeparatorChar)));
            if (File.Exists(candidatePath))
                continue;

            var top = LinkResolver.FindTopSuggestions(fullFilePath, target, rootNotesDir);
            if (top.Count > 0)
            {
                string fixedLink = $"[{text}]({top[0]}{anchor})";
                updated = AuditLineTextHelper.ReplaceFirst(updated, fullMatch, fixedLink);
            }
        }

        return AuditLineTextHelper.CleanupDuplicateInProgressMarker(updated);
    }
}
