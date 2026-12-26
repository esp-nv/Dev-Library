using System;
using System.Collections.Generic;
using System.Linq;

namespace LinkUnifier;

public sealed class LibraryHealthMetrics
{
    public int TotalDomains { get; init; }
    public int TotalModules { get; init; }
    public int TotalLessons { get; init; }
    public int EmptyFoldersCount { get; init; }

    public int MissingFilesCount { get; init; }
    public int WrongPathsCount { get; init; }
    public int BrokenAnchorsCount { get; init; }
    public int InProgressNewCount { get; init; }

    public double DomainsHealth { get; init; }
    public double ModulesHealth { get; init; }
    public double LessonsHealth { get; init; }
    public double IndexedHealth { get; init; }
    public double MissingFilesHealth { get; init; }
    public double WrongPathsHealth { get; init; }
    public double AnchorsHealth { get; init; }
    public double NavbarHealth { get; init; }
    public double FooterHealth { get; init; }
    public double CopyrightHealth { get; init; }
    public double TocHealth { get; init; }
    public double MapHealth { get; init; }

    public static LibraryHealthMetrics Compute(FolderNode rootTree, AuditStats stats, LibraryHealthSnapshot health)
    {
        int totalDomains = rootTree.SubFolders.Count;
        int totalModules = 0;
        int totalLessons = 0;

        foreach (var d in rootTree.SubFolders)
        {
            var (mods, less) = TreeScanner.CountDomainItems(d);
            totalModules += mods;
            totalLessons += less;
        }

        int totalFolders = totalDomains + totalModules;
        int emptyFolders = health.EmptyDirs.Count;

        int missingFiles = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува"));
        int wrongPaths = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && !i.Reason.Contains("не съществува"));
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);
        int inProgressNew = stats.RejectedLog.Count(r => r.Contains(LibraryConstants.InProgressMarkerUpper));

        int validLinks = stats.ValidRefs.Count(v => !v.IsAnchorOnly);
        int validAnchors = stats.ValidRefs.Count(v => v.IsAnchorOnly);
        int allLinks = validLinks + missingFiles + wrongPaths;
        int allAnchors = validAnchors + brokenAnchors;

        var unhealthyLessons = health.UnindexedFiles
            .Union(health.MissingNavbarFiles, StringComparer.OrdinalIgnoreCase)
            .Union(health.MissingFooterFiles, StringComparer.OrdinalIgnoreCase)
            .Union(health.MissingCopyrightFiles, StringComparer.OrdinalIgnoreCase)
            .Count();

        int navTotal = stats.NavbarTotals.Full + stats.NavbarTotals.Missing + stats.NavbarTotals.Skipped;
        int footTotal = stats.FooterTotals.Full + stats.FooterTotals.Missing + stats.FooterTotals.Skipped;
        int copyTotal = stats.CopyrightTotals.Full + stats.CopyrightTotals.Missing + stats.CopyrightTotals.Skipped;
        int tocTotal = stats.TocTotals.Full + stats.TocTotals.Missing + stats.TocTotals.Skipped;
        int mapTotal = stats.MapTotals.Full + stats.MapTotals.Missing + stats.MapTotals.Skipped;

        return new LibraryHealthMetrics
        {
            TotalDomains = totalDomains,
            TotalModules = totalModules,
            TotalLessons = totalLessons,
            EmptyFoldersCount = emptyFolders,

            MissingFilesCount = missingFiles,
            WrongPathsCount = wrongPaths,
            BrokenAnchorsCount = brokenAnchors,
            InProgressNewCount = inProgressNew,

            DomainsHealth = Pct(totalDomains - health.LowHealthDomains.Count, totalDomains),
            ModulesHealth = Pct(totalFolders - emptyFolders, totalFolders),
            LessonsHealth = Pct(totalLessons - unhealthyLessons, totalLessons),
            IndexedHealth = Pct(totalLessons - health.UnindexedFiles.Count, totalLessons),
            MissingFilesHealth = Pct(allLinks - missingFiles, allLinks),
            WrongPathsHealth = Pct(allLinks - wrongPaths, allLinks),
            AnchorsHealth = Pct(allAnchors - brokenAnchors, allAnchors),
            NavbarHealth = Pct(stats.NavbarTotals.Full + stats.NavbarTotals.Approved, navTotal),
            FooterHealth = Pct(stats.FooterTotals.Full + stats.FooterTotals.Approved, footTotal),
            CopyrightHealth = Pct(stats.CopyrightTotals.Full + stats.CopyrightTotals.Approved, copyTotal),
            TocHealth = Pct(stats.TocTotals.Full + stats.TocTotals.Approved, tocTotal),
            MapHealth = Pct(stats.MapTotals.Full + stats.MapTotals.Approved, mapTotal)
        };
    }

    private static double Pct(int healthy, int total)
    {
        if (total <= 0) return 100.0;
        int clamped = Math.Max(0, Math.Min(healthy, total));
        return (clamped * 100.0) / total;
    }
}
