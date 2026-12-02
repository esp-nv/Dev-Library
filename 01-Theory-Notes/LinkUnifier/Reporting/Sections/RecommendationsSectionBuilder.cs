using System.Text;

namespace LinkUnifier;

public static class RecommendationsSectionBuilder
{
    public static void Append(StringBuilder sb, AuditStats stats, LibraryHealthSnapshot health)
    {
        int missingFiles = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува"));
        int wrongPaths = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && !i.Reason.Contains("не съществува"));
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);
        int totalBroken = missingFiles + wrongPaths + brokenAnchors;
        int badExtCount = stats.ExternalLinks.Count(e => !e.IsValidSyntax);

        sb.AppendLine("-------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine("💡 ОБОБЩЕНИ ПРЕПОРЪКИ ПО ПАПКИ / МОДУЛИ (PIVOT):");
        sb.AppendLine("-------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine(string.Format("{0,-52} | {1,7} | {2,7} | {3,7} | {4,7} | {5,8}",
            "Папка / Модул", "24ч Пр.", "Nav/Ft", "Без ©", "Счуп.", "Общо"));
        sb.AppendLine(new string('-', 103));

        var folderStats = new SortedDictionary<string, (int Recent, int NavFoot, int Copy, int Broken)>(StringComparer.OrdinalIgnoreCase);

        static string GetFolderKey(string rawPath)
        {
            string clean = rawPath.Split('(')[0].Trim().Replace('\\', '/');
            int lastSlash = clean.LastIndexOf('/');
            return lastSlash > 0 ? clean[..lastSlash] : "(Корен на библиотеката)";
        }

        void AddRecent(string path)
        {
            string key = GetFolderKey(path);
            folderStats.TryGetValue(key, out var cur);
            folderStats[key] = (cur.Recent + 1, cur.NavFoot, cur.Copy, cur.Broken);
        }

        void AddNavFoot(string path)
        {
            string key = GetFolderKey(path);
            folderStats.TryGetValue(key, out var cur);
            folderStats[key] = (cur.Recent, cur.NavFoot + 1, cur.Copy, cur.Broken);
        }

        void AddCopy(string path)
        {
            string key = GetFolderKey(path);
            folderStats.TryGetValue(key, out var cur);
            folderStats[key] = (cur.Recent, cur.NavFoot, cur.Copy + 1, cur.Broken);
        }

        void AddBroken(string path)
        {
            string key = GetFolderKey(path);
            folderStats.TryGetValue(key, out var cur);
            folderStats[key] = (cur.Recent, cur.NavFoot, cur.Copy, cur.Broken + 1);
        }

        foreach (var rf in health.RecentFiles) AddRecent(rf);
        foreach (var nf in health.MissingNavbarFiles) AddNavFoot(nf);
        foreach (var ff in health.MissingFooterFiles) AddNavFoot(ff);
        foreach (var cf in health.MissingCopyrightFiles) AddCopy(cf);
        foreach (var issue in stats.LastAuditIssues) AddBroken(issue.RelativeFile);

        int sumRecent = 0, sumNavFoot = 0, sumCopy = 0, sumBroken = 0;

        foreach (var kv in folderStats)
        {
            var v = kv.Value;
            int rowTotal = v.Recent + v.NavFoot + v.Copy + v.Broken;
            if (rowTotal == 0) continue;

            sumRecent += v.Recent;
            sumNavFoot += v.NavFoot;
            sumCopy += v.Copy;
            sumBroken += v.Broken;

            string displayFolder = kv.Key.Length > 52 ? "..." + kv.Key[^49..] : kv.Key;
            sb.AppendLine(string.Format("{0,-52} | {1,7} | {2,7} | {3,7} | {4,7} | {5,8}",
                displayFolder, v.Recent, v.NavFoot, v.Copy, v.Broken, rowTotal));
        }

        int grandTotal = sumRecent + sumNavFoot + sumCopy + sumBroken;
        sb.AppendLine(new string('-', 103));
        sb.AppendLine(string.Format("{0,-52} | {1,7} | {2,7} | {3,7} | {4,7} | {5,8}",
            "ОБЩО ПО ВСИЧКИ МОДУЛИ", sumRecent, sumNavFoot, sumCopy, sumBroken, grandTotal));
        sb.AppendLine(new string('-', 103));
        sb.AppendLine($"• Бързи действия: Счупени линкове/котви: {totalBroken} (Опция 4) | Липсв. README: {health.MissingReadmeFolders.Count} (Опция 3/8) | Невал. URL: {badExtCount}");
        sb.AppendLine("• 📄 Пълният списък по файлове е запазен в самостоятелен отчет: reports/.../10-recommendations-report (.txt/.md/.csv/.docx/.pdf)");
        sb.AppendLine();
    }
}
