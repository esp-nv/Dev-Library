using System;
using System.Linq;
using System.Text;

namespace LinkUnifier;

public static class DomainBreakdownTableBuilder
{
    public static void Append(StringBuilder sb, FolderNode rootTree, AuditStats stats, LibraryHealthSnapshot health)
    {
        sb.AppendLine("-------------------------------------------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine("🌐 РАЗБИВКА ПО ДОМЕЙНИ (МОДУЛИ | ФАЙЛОВЕ | УРОЦИ | ПРЕПОР. | ВАЛИДНИ | В РАЗР. | СЧУПЕНИ | СЪДЪРЖ. | КАРТА | ОБЩО | ЗДРАВЕ %)");
        sb.AppendLine("-------------------------------------------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine(string.Format("{0,-34} | {1,4} | {2,7} | {3,5} | {4,7} | {5,7} | {6,8} | {7,11} | {8,11} | {9,11} | {10,6} | {11,7}",
            "Домейн (Папка)", "Мод.", "Файлове", "Уроци", "Препор.", "Валидни", "В разр.", "Счуп.(Л/#)", "Съдърж.", "Карта", "Общо", "Здраве"));
        sb.AppendLine(new string('-', 151));

        var allRecPaths = health.UnindexedFiles.Union(health.MissingNavOrFooterFiles, StringComparer.OrdinalIgnoreCase).ToList();
        int totalModules = 0, totalFilesAll = 0, totalLessons = 0;

        foreach (var d in rootTree.SubFolders.Where(f => !f.FolderName.Equals("LinkUnifier", StringComparison.OrdinalIgnoreCase)))

        {
            var (mods, less) = TreeScanner.CountDomainItems(d);
            int dFiles = LibraryPathHelper.CountAllMdFiles(d);
            totalModules += mods;
            totalFilesAll += dFiles;
            totalLessons += less;

            string prefix = d.FolderName + "/";
            int dRecs = allRecPaths.Count(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dValid = stats.ValidRefs.Count(v => v.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dWip = stats.InProgressRefs.Count(w => w.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dLinks = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && i.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly && i.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dBroken = dLinks + dAnchors;
            int dTotal = dValid + dWip + dBroken;

            double dHealth = (dValid + dBroken) == 0 ? 100.0 : (dValid * 100.0) / (dValid + dBroken);
            var dt = stats.DomainTocStats.TryGetValue(d.FolderName, out var dtVal) ? dtVal : default;
            var dm = stats.DomainMapStats.TryGetValue(d.FolderName, out var dmVal) ? dmVal : default;

            sb.AppendLine(string.Format("{0,-34} | {1,4} | {2,7} | {3,5} | {4,7} | {5,7} | {6,8} | {7,11} | {8,11} | {9,11} | {10,6} | {11,6:F1}%",
                d.FolderName, mods, dFiles, less, dRecs, dValid, dWip,
                $"{dBroken} ({dLinks}/{dAnchors})",
                $"{dt.Full}/{dt.Missing}/{dt.Skipped}/{dt.Approved}",
                $"{dm.Full}/{dm.Missing}/{dm.Skipped}/{dm.Approved}",
                dTotal, dHealth));
        }

        // Ред за кореновата директория
        var domainPrefixes = rootTree.SubFolders.Select(d => d.FolderName + "/").ToList();
        int rRecs = allRecPaths.Count(p => !domainPrefixes.Any(pr => p.StartsWith(pr, StringComparison.OrdinalIgnoreCase)));
        int rValid = stats.ValidRefs.Count(v => !domainPrefixes.Any(p => v.RelativeFile.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
        int rWip = stats.InProgressRefs.Count(w => !domainPrefixes.Any(p => w.RelativeFile.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
        int rLinks = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && !domainPrefixes.Any(p => i.RelativeFile.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
        int rAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly && !domainPrefixes.Any(p => i.RelativeFile.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
        int rBroken = rLinks + rAnchors;
        int rTotal = rValid + rWip + rBroken;
        int rFiles = rootTree.Lessons.Count + (rootTree.HasReadme ? 1 : 0);
        totalFilesAll += rFiles;
        totalLessons += rootTree.Lessons.Count;

        double rHealth = (rValid + rBroken) == 0 ? 100.0 : (rValid * 100.0) / (rValid + rBroken);
        sb.AppendLine(string.Format("{0,-34} | {1,4} | {2,7} | {3,5} | {4,7} | {5,7} | {6,8} | {7,11} | {8,11} | {9,11} | {10,6} | {11,6:F1}%",
            $"(Корен на {rootTree.FolderName})", 0, rFiles, rootTree.Lessons.Count, rRecs, rValid, rWip,
            $"{rBroken} ({rLinks}/{rAnchors})", "-", "-", rTotal, rHealth));

        // Общ ред за цялата библиотека
        int totalValid = stats.ValidRefs.Count;
        int totalWip = stats.InProgressRefs.Count;
        int totalLinks = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly);
        int totalAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);
        int totalBroken = totalLinks + totalAnchors;
        int grandTotal = totalValid + totalWip + totalBroken;
        double totalHealth = (totalValid + totalBroken) == 0 ? 100.0 : (totalValid * 100.0) / (totalValid + totalBroken);

        sb.AppendLine(new string('-', 151));
        sb.AppendLine(string.Format("{0,-34} | {1,4} | {2,7} | {3,5} | {4,7} | {5,7} | {6,8} | {7,11} | {8,11} | {9,11} | {10,6} | {11,6:F1}%",
            "ОБЩО ЗА БИБЛИОТЕКАТА", totalModules, totalFilesAll, totalLessons, allRecPaths.Count, totalValid, totalWip,
            $"{totalBroken} ({totalLinks}/{totalAnchors})",
            $"{stats.TocTotals.Full}/{stats.TocTotals.Missing}/{stats.TocTotals.Skipped}/{stats.TocTotals.Approved}",
            $"{stats.MapTotals.Full}/{stats.MapTotals.Missing}/{stats.MapTotals.Skipped}/{stats.MapTotals.Approved}",
            grandTotal, totalHealth));
        sb.AppendLine();
    }
}
