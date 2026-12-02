using System.Text;

namespace LinkUnifier;

public static class StructureDomainTableBuilder
{
    private const int Col1Width = 48;
    private const int TableWidth = 139;

    public static void Append(
        StringBuilder sb,
        FolderNode rootTree,
        AuditStats stats,
        LibraryHealthSnapshot health,
        string rootNotesDir,
        Encoding enc,
        bool foldersOnly = false)
    {
        var missingNavSet = new HashSet<string>(health.MissingNavbarFiles, StringComparer.OrdinalIgnoreCase);
        var missingFootSet = new HashSet<string>(health.MissingFooterFiles, StringComparer.OrdinalIgnoreCase);
        var missingCopySet = new HashSet<string>(health.MissingCopyrightFiles, StringComparer.OrdinalIgnoreCase);

        var rawFiles = Directory.GetFiles(rootNotesDir, "*.md", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(rootNotesDir, f).Replace('\\', '/'))
            .Where(rel => !rel.StartsWith("LinkUnifier/", StringComparison.OrdinalIgnoreCase) &&
                          !rel.StartsWith(".", StringComparison.OrdinalIgnoreCase) &&
                          rel.Contains('/'))
            .ToList();

        var allMdFiles = rawFiles
            .Where(rel => !Path.GetFileName(rel).Equals("README.md", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var hasTocSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var missingTocSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var hasMapSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var missingMapSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rel in rawFiles)
        {
            string fullPath = Path.Combine(rootNotesDir, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(fullPath)) continue;
            string text = File.ReadAllText(fullPath, enc);

            bool isReadme = Path.GetFileName(rel).Equals("README.md", StringComparison.OrdinalIgnoreCase);

            if (!isReadme)
            {
                if (text.Contains("## 📑 Съдържание", StringComparison.OrdinalIgnoreCase) &&
                    text.Contains("](#", StringComparison.Ordinal))
                {
                    hasTocSet.Add(rel);
                }
                else
                {
                    missingTocSet.Add(rel);
                }
            }

            bool isSubfolderReadme = isReadme && rel.Count(c => c == '/') >= 2;

            if (text.Contains("## 🗺️ Карта", StringComparison.OrdinalIgnoreCase))
                hasMapSet.Add(rel);
            else if (isSubfolderReadme)
                missingMapSet.Add(rel);
        }

        string domainDivider = new string('=', TableWidth);
        string subFolderDivider = "  " + new string('-', TableWidth - 2);
        string modeTag = foldersOnly ? "СЪКРАТЕН (ДОМЕЙНИ И ПОДПАПКИ)" : "ПЪЛЕН ДЕТАЙЛЕН ИЗГЛЕД";

        sb.AppendLine(domainDivider);
        sb.AppendLine($"🌐 СТРУКТУРНА РАЗБИВКА ПО ДОМЕЙНИ — {modeTag} (NAVBAR | FOOTER | COPYRIGHT © | СЪДЪРЖАНИЕ | КАРТА | ЗДРАВЕ %)");
        sb.AppendLine(domainDivider);
        sb.AppendLine(string.Format("{0,-" + Col1Width + "} | {1,5} | {2,11} | {3,11} | {4,11} | {5,11} | {6,11} | {7,7}",
            foldersOnly ? "Домейн / Подпапка (Модул)" : "Домейн / Подпапка / Файл",
            "Уроци", "Navbar", "Footer", "Copyright ©", "Съдържание", "Карта", "Здраве"));
        sb.AppendLine(domainDivider);

        var domainNames = rootTree.SubFolders
            .Select(d => d.FolderName)
            .Where(n => !n.Equals("LinkUnifier", StringComparison.OrdinalIgnoreCase))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        int sumFiles = 0, sumNavOk = 0, sumNavMiss = 0, sumFootOk = 0, sumFootMiss = 0, sumCopyOk = 0, sumCopyMiss = 0;
        int sumTocOk = 0, sumTocMiss = 0, sumMapOk = 0, sumMapMiss = 0;
        bool lastWasClosedByDivider = true;

        for (int bIdx = 0; bIdx < domainNames.Count; bIdx++)
        {
            string bucket = domainNames[bIdx];
            var files = allMdFiles
                .Where(f => f.StartsWith(bucket + "/", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var dMetrics = ComputeMetrics(files, missingNavSet, missingFootSet, missingCopySet, hasTocSet, missingTocSet, hasMapSet, missingMapSet);

            int tocOk = stats.DomainTocStats.TryGetValue(bucket, out var t) ? t.Full : dMetrics.TocOk;
            int tocMiss = stats.DomainTocStats.TryGetValue(bucket, out var t2) ? t2.Missing : dMetrics.TocMiss;
            int mapOk = stats.DomainMapStats.TryGetValue(bucket, out var m) ? m.Full : dMetrics.MapOk;
            int mapMiss = stats.DomainMapStats.TryGetValue(bucket, out var m2) ? m2.Missing : dMetrics.MapMiss;

            int totalItems = (files.Count * 3) + (tocOk + tocMiss) + (mapOk + mapMiss);
            int okItems = dMetrics.NavOk + dMetrics.FootOk + dMetrics.CopyOk + tocOk + mapOk;
            double healthPct = totalItems == 0 ? 100.0 : (okItems * 100.0) / totalItems;

            sumFiles += files.Count;
            sumNavOk += dMetrics.NavOk; sumNavMiss += dMetrics.NavMiss;
            sumFootOk += dMetrics.FootOk; sumFootMiss += dMetrics.FootMiss;
            sumCopyOk += dMetrics.CopyOk; sumCopyMiss += dMetrics.CopyMiss;
            sumTocOk += tocOk; sumTocMiss += tocMiss;
            sumMapOk += mapOk; sumMapMiss += mapMiss;

            var subGroups = files
                .GroupBy(f =>
                {
                    string relToDomain = f[(bucket.Length + 1)..];
                    int slash = relToDomain.LastIndexOf('/');
                    return slash < 0 ? "" : relToDomain[..slash];
                }, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();

            bool hasChildren = foldersOnly
                ? subGroups.Any(g => !string.IsNullOrEmpty(g.Key))
                : subGroups.Any(g => g.Any(f => HasAnyMissing(f, missingNavSet, missingFootSet, missingCopySet, missingTocSet, missingMapSet)));

            if (hasChildren && !lastWasClosedByDivider)
                sb.AppendLine(domainDivider);

            // НИВО 1: Домейн
            sb.AppendLine(FormatRow(
                Truncate(bucket, Col1Width),
                files.Count,
                dMetrics.NavOk, dMetrics.NavMiss,
                dMetrics.FootOk, dMetrics.FootMiss,
                dMetrics.CopyOk, dMetrics.CopyMiss,
                tocOk, tocMiss,
                mapOk, mapMiss,
                healthPct));

            if (hasChildren)
                sb.AppendLine(domainDivider);

            int subGroupPrinted = 0;
            foreach (var grp in subGroups)
            {
                var grpFiles = grp.ToList();
                var brokenFiles = grpFiles
                    .Where(f => HasAnyMissing(f, missingNavSet, missingFootSet, missingCopySet, missingTocSet, missingMapSet))
                    .ToList();

                if (foldersOnly)
                {
                    if (string.IsNullOrEmpty(grp.Key)) continue;
                    var sMetrics = ComputeMetrics(grpFiles, missingNavSet, missingFootSet, missingCopySet, hasTocSet, missingTocSet, hasMapSet, missingMapSet);
                    sb.AppendLine(FormatRow(
                        "  ├─ " + Truncate(grp.Key + "/", Col1Width - 5),
                        grpFiles.Count,
                        sMetrics.NavOk, sMetrics.NavMiss,
                        sMetrics.FootOk, sMetrics.FootMiss,
                        sMetrics.CopyOk, sMetrics.CopyMiss,
                        sMetrics.TocOk, sMetrics.TocMiss,
                        sMetrics.MapOk, sMetrics.MapMiss,
                        sMetrics.HealthPct));
                    subGroupPrinted++;
                    continue;
                }

                if (brokenFiles.Count == 0) continue;

                if (subGroupPrinted > 0)
                    sb.AppendLine("  " + new string(' ', Col1Width - 2) + " |       |             |             |             |             |             |");

                // НИВО 2: Подпапка
                if (!string.IsNullOrEmpty(grp.Key))
                {
                    var sMetrics = ComputeMetrics(grpFiles, missingNavSet, missingFootSet, missingCopySet, hasTocSet, missingTocSet, hasMapSet, missingMapSet);
                    sb.AppendLine(FormatRow(
                        "  ├─ " + Truncate(grp.Key + "/", Col1Width - 5),
                        grpFiles.Count,
                        sMetrics.NavOk, sMetrics.NavMiss,
                        sMetrics.FootOk, sMetrics.FootMiss,
                        sMetrics.CopyOk, sMetrics.CopyMiss,
                        sMetrics.TocOk, sMetrics.TocMiss,
                        sMetrics.MapOk, sMetrics.MapMiss,
                        sMetrics.HealthPct));
                    sb.AppendLine(subFolderDivider);
                }

                // НИВО 3: Файлове с липси (···└─)
                string fileIndent = string.IsNullOrEmpty(grp.Key) ? "  ···└─ " : "  ······└─ ";
                int idx = 1;
                foreach (var bf in brokenFiles)
                {
                    string fileName = Path.GetFileName(bf);
                    int navO = missingNavSet.Contains(bf) ? 0 : 1, navM = 1 - navO;
                    int footO = missingFootSet.Contains(bf) ? 0 : 1, footM = 1 - footO;
                    int copyO = missingCopySet.Contains(bf) ? 0 : 1, copyM = 1 - copyO;

                    bool tocApplicable = hasTocSet.Contains(bf) || missingTocSet.Contains(bf);
                    int tocO = hasTocSet.Contains(bf) ? 1 : 0;
                    int tocM = missingTocSet.Contains(bf) ? 1 : 0;

                    bool mapApplicable = hasMapSet.Contains(bf) || missingMapSet.Contains(bf);
                    int mapO = hasMapSet.Contains(bf) ? 1 : 0;
                    int mapM = missingMapSet.Contains(bf) ? 1 : 0;

                    int fTotal = 3 + (tocApplicable ? 1 : 0) + (mapApplicable ? 1 : 0);
                    int fOk = navO + footO + copyO + tocO + mapO;
                    double fHealth = (fOk * 100.0) / fTotal;

                    string label = Truncate($"{fileIndent}{idx}. {fileName}", Col1Width);
                    sb.AppendLine(string.Format("{0,-" + Col1Width + "} | {1,5} | {2,5}/{3,-5} | {4,5}/{5,-5} | {6,5}/{7,-5} | {8,11} | {9,11} | {10,6:F1}%",
                        label,
                        1,
                        navO, navM,
                        footO, footM,
                        copyO, copyM,
                        tocApplicable ? $"{tocO,5}/{tocM,-5}" : "     -     ",
                        mapApplicable ? $"{mapO,5}/{mapM,-5}" : "     -     ",
                        fHealth));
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

        sb.AppendLine(FormatRow(
            "ОБЩО ЗА БИБЛИОТЕКАТА",
            sumFiles,
            sumNavOk, sumNavMiss,
            sumFootOk, sumFootMiss,
            sumCopyOk, sumCopyMiss,
            sumTocOk, sumTocMiss,
            sumMapOk, sumMapMiss,
            grandHealth(sumFiles, sumNavOk, sumFootOk, sumCopyOk, sumTocOk, sumTocMiss, sumMapOk, sumMapMiss)));
        sb.AppendLine(domainDivider);
        sb.AppendLine(foldersOnly
            ? "  *Съкратен Pivot: === Домейн === -> ├─ Подпапка/ (Модул) | За списък по файлове виж детайлния отчет"
            : "  *Пълен Pivot: === Домейн === -> ├─ Подпапка/ (---) -> ···└─ Номериран файл | Формат: Налични / Липсващи");
        sb.AppendLine();
    }

    private static double grandHealth(int sumFiles, int navO, int footO, int copyO, int tocO, int tocM, int mapO, int mapM)
    {
        int grandItems = (sumFiles * 3) + (tocO + tocM) + (mapO + mapM);
        int grandOk = navO + footO + copyO + tocO + mapO;
        return grandItems == 0 ? 100.0 : (grandOk * 100.0) / grandItems;
    }

    private static bool HasAnyMissing(
        string rel,
        HashSet<string> nav,
        HashSet<string> foot,
        HashSet<string> copy,
        HashSet<string> toc,
        HashSet<string> map) =>
        nav.Contains(rel) || foot.Contains(rel) || copy.Contains(rel) || toc.Contains(rel) || map.Contains(rel);

    private static (int NavOk, int NavMiss, int FootOk, int FootMiss, int CopyOk, int CopyMiss, int TocOk, int TocMiss, int MapOk, int MapMiss, double HealthPct)
        ComputeMetrics(
            List<string> files,
            HashSet<string> nav,
            HashSet<string> foot,
            HashSet<string> copy,
            HashSet<string> hasToc,
            HashSet<string> missToc,
            HashSet<string> hasMap,
            HashSet<string> missMap)
    {
        int navM = files.Count(nav.Contains), navO = files.Count - navM;
        int footM = files.Count(foot.Contains), footO = files.Count - footM;
        int copyM = files.Count(copy.Contains), copyO = files.Count - copyM;
        int tocO = files.Count(hasToc.Contains), tocM = files.Count(missToc.Contains);
        int mapO = files.Count(hasMap.Contains), mapM = files.Count(missMap.Contains);

        int total = (files.Count * 3) + (tocO + tocM) + (mapO + mapM);
        int ok = navO + footO + copyO + tocO + mapO;
        double health = total == 0 ? 100.0 : (ok * 100.0) / total;
        return (navO, navM, footO, footM, copyO, copyM, tocO, tocM, mapO, mapM, health);
    }

    private static string FormatRow(
        string label, int files,
        int navO, int navM,
        int footO, int footM,
        int copyO, int copyM,
        int tocO, int tocM,
        int mapO, int mapM,
        double health) =>
        string.Format("{0,-" + Col1Width + "} | {1,5} | {2,5}/{3,-5} | {4,5}/{5,-5} | {6,5}/{7,-5} | {8,5}/{9,-5} | {10,5}/{11,-5} | {12,6:F1}%",
            label, files, navO, navM, footO, footM, copyO, copyM, tocO, tocM, mapO, mapM, health);

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}


