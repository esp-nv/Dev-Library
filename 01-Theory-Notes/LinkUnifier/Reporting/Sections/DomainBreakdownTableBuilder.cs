using System.Text;

namespace LinkUnifier;

public static class DomainBreakdownTableBuilder
{
    private const int Col1Width = 48;
    private const int TableWidth = 141;

    public static void Append(
        StringBuilder sb,
        FolderNode rootTree,
        AuditStats stats,
        LibraryHealthSnapshot health,
        bool foldersOnly = false)
    {
        string domainDivider = new string('=', TableWidth);
        string subFolderDivider = "  " + new string('-', TableWidth - 2);
        string modeTag = foldersOnly ? "СЪКРАТЕН (ДОМЕЙНИ И ПОДПАПКИ)" : "ПЪЛЕН ДЕТАЙЛЕН ИЗГЛЕД";

        sb.AppendLine(domainDivider);
        sb.AppendLine($"🌐 РАЗБИВКА НА ЛИНКОВЕ ПО ДОМЕЙНИ — {modeTag} (ВАЛИДНИ | В РАЗР. | СЧУП. ЛИНК | СЧУП. # | ВЪНШНИ URL | ЗДРАВЕ %)");
        sb.AppendLine(domainDivider);
        sb.AppendLine(string.Format("{0,-" + Col1Width + "} | {1,5} | {2,7} | {3,7} | {4,10} | {5,8} | {6,10} | {7,6} | {8,7}",
            foldersOnly ? "Домейн / Подпапка (Модул)" : "Домейн / Подпапка / Файл",
            "Файла", "Валидни", "В разр.", "Счуп.Линк", "Счуп. #", "Външни URL", "Общо", "Здраве"));
        sb.AppendLine(domainDivider);

        var allFiles = stats.ValidRefs.Select(r => r.RelativeFile)
            .Concat(stats.InProgressRefs.Select(r => r.RelativeFile))
            .Concat(stats.LastAuditIssues.Select(i => i.RelativeFile))
            .Concat(stats.ExternalLinks.Select(e => e.RelativeFile))
            .Where(rel => !rel.StartsWith("LinkUnifier/", StringComparison.OrdinalIgnoreCase) &&
                          !rel.StartsWith(".", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var domainNames = rootTree.SubFolders
            .Select(d => d.FolderName)
            .Where(n => !n.Equals("LinkUnifier", StringComparison.OrdinalIgnoreCase))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var bucketKeys = new List<string>(domainNames);
        if (allFiles.Any(f => !f.Contains('/')) || rootTree.Lessons.Count > 0 || rootTree.HasReadme)
            bucketKeys.Add("(Корен на библиотеката)");

        int sumFiles = 0, sumValid = 0, sumWip = 0, sumBrokenLinks = 0, sumBrokenAnchors = 0, sumExtTotal = 0, sumExtInvalid = 0;
        bool lastWasClosedByDivider = true;

        for (int bIdx = 0; bIdx < bucketKeys.Count; bIdx++)
        {
            string bucket = bucketKeys[bIdx];
            bool isRoot = bucket == "(Корен на библиотеката)";
            var files = isRoot
                ? allFiles.Where(f => !f.Contains('/')).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList()
                : allFiles.Where(f => f.StartsWith(bucket + "/", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();

            var dMetrics = ComputeMetrics(files, stats);

            sumFiles += files.Count;
            sumValid += dMetrics.Valid;
            sumWip += dMetrics.Wip;
            sumBrokenLinks += dMetrics.BrokenLinks;
            sumBrokenAnchors += dMetrics.BrokenAnchors;
            sumExtTotal += dMetrics.ExtTotal;
            sumExtInvalid += dMetrics.ExtInvalid;

            var subGroups = files
                .GroupBy(f =>
                {
                    if (isRoot) return "";
                    string relToDomain = f[(bucket.Length + 1)..];
                    int slash = relToDomain.LastIndexOf('/');
                    return slash < 0 ? "" : relToDomain[..slash];
                }, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();

            bool hasChildren = foldersOnly
                ? subGroups.Any(g => !string.IsNullOrEmpty(g.Key))
                : subGroups.Any(g => g.Any(f => HasAnyIssue(f, stats)));

            if (hasChildren && !lastWasClosedByDivider)
                sb.AppendLine(domainDivider);

            // НИВО 1: Домейн
            sb.AppendLine(FormatRow(
                Truncate(bucket, Col1Width),
                files.Count,
                dMetrics));

            if (hasChildren)
                sb.AppendLine(domainDivider);

            int subGroupPrinted = 0;
            foreach (var grp in subGroups)
            {
                var grpFiles = grp.ToList();
                var brokenFiles = grpFiles.Where(f => HasAnyIssue(f, stats)).ToList();

                if (foldersOnly)
                {
                    if (string.IsNullOrEmpty(grp.Key)) continue;
                    var sMetrics = ComputeMetrics(grpFiles, stats);
                    sb.AppendLine(FormatRow(
                        "  ├─ " + Truncate(grp.Key + "/", Col1Width - 5),
                        grpFiles.Count,
                        sMetrics));
                    subGroupPrinted++;
                    continue;
                }

                if (brokenFiles.Count == 0) continue;

                if (subGroupPrinted > 0)
                    sb.AppendLine("  " + new string(' ', Col1Width - 2) + " |       |         |         |            |          |            |        |");

                // НИВО 2: Подпапка
                if (!string.IsNullOrEmpty(grp.Key))
                {
                    var sMetrics = ComputeMetrics(grpFiles, stats);
                    sb.AppendLine(FormatRow(
                        "  ├─ " + Truncate(grp.Key + "/", Col1Width - 5),
                        grpFiles.Count,
                        sMetrics));
                    sb.AppendLine(subFolderDivider);
                }

                // НИВО 3: Файлове със счупени линкове / котви
                string fileIndent = string.IsNullOrEmpty(grp.Key) ? "  ···└─ " : "  ······└─ ";
                int idx = 1;
                foreach (var bf in brokenFiles)
                {
                    var fMetrics = ComputeMetrics(new List<string> { bf }, stats);
                    string fileName = Path.GetFileName(bf);
                    string label = Truncate($"{fileIndent}{idx}. {fileName}", Col1Width);

                    sb.AppendLine(FormatRow(label, 1, fMetrics));
                    idx++;
                }

                subGroupPrinted++;
            }

            if (hasChildren)
            {
                sb.AppendLine(domainDivider);
                lastWasClosedByDivider = true;
            }
            else
            {
                lastWasClosedByDivider = false;
            }
        }

        if (!lastWasClosedByDivider)
            sb.AppendLine(domainDivider);

        int grandTotal = sumValid + sumWip + sumBrokenLinks + sumBrokenAnchors + sumExtTotal;
        int grandValidAll = sumValid + (sumExtTotal - sumExtInvalid);
        int grandBrokenAll = sumBrokenLinks + sumBrokenAnchors + sumExtInvalid;
        double grandHealth = (grandValidAll + grandBrokenAll) == 0 ? 100.0 : (grandValidAll * 100.0) / (grandValidAll + grandBrokenAll);

        var grandMetrics = new LinkMetrics(sumValid, sumWip, sumBrokenLinks, sumBrokenAnchors, sumExtTotal, sumExtInvalid, grandTotal, grandHealth);
        sb.AppendLine(FormatRow("ОБЩО ЗА БИБЛИОТЕКАТА", sumFiles, grandMetrics));
        sb.AppendLine(domainDivider);
        sb.AppendLine(foldersOnly
            ? "  *Съкратен Pivot: === Домейн === -> ├─ Подпапка/ (Модул) | За списък по файлове виж детайлния отчет"
            : "  *Пълен Pivot: === Домейн === -> ├─ Подпапка/ (---) -> ···└─ Номериран файл със счупени линкове или #anchor котви");
        sb.AppendLine();
    }

    private readonly record struct LinkMetrics(
        int Valid, int Wip, int BrokenLinks, int BrokenAnchors, int ExtTotal, int ExtInvalid, int Total, double Health);

    private static bool HasAnyIssue(string rel, AuditStats stats) =>
        stats.LastAuditIssues.Any(i => i.RelativeFile.Equals(rel, StringComparison.OrdinalIgnoreCase)) ||
        stats.ExternalLinks.Any(e => !e.IsValidSyntax && e.RelativeFile.Equals(rel, StringComparison.OrdinalIgnoreCase));

    private static LinkMetrics ComputeMetrics(List<string> files, AuditStats stats)
    {
        var fileSet = new HashSet<string>(files, StringComparer.OrdinalIgnoreCase);

        int valid = stats.ValidRefs.Count(v => fileSet.Contains(v.RelativeFile));
        int wip = stats.InProgressRefs.Count(w => fileSet.Contains(w.RelativeFile));
        int brokenLinks = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && fileSet.Contains(i.RelativeFile));
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly && fileSet.Contains(i.RelativeFile));
        int extTotal = stats.ExternalLinks.Count(e => fileSet.Contains(e.RelativeFile));
        int extInvalid = stats.ExternalLinks.Count(e => !e.IsValidSyntax && fileSet.Contains(e.RelativeFile));

        int total = valid + wip + brokenLinks + brokenAnchors + extTotal;
        int validAll = valid + (extTotal - extInvalid);
        int brokenAll = brokenLinks + brokenAnchors + extInvalid;
        double health = (validAll + brokenAll) == 0 ? 100.0 : (validAll * 100.0) / (validAll + brokenAll);

        return new LinkMetrics(valid, wip, brokenLinks, brokenAnchors, extTotal, extInvalid, total, health);
    }

    private static string FormatRow(string label, int filesCount, LinkMetrics m)
    {
        string extText = m.ExtInvalid > 0 ? $"{m.ExtTotal} (!{m.ExtInvalid})" : $"{m.ExtTotal}";
        return string.Format("{0,-" + Col1Width + "} | {1,5} | {2,7} | {3,7} | {4,10} | {5,8} | {6,10} | {7,6} | {8,6:F1}%",
            label, filesCount, m.Valid, m.Wip, m.BrokenLinks, m.BrokenAnchors, extText, m.Total, m.Health);
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
