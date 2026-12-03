using System.Text;

namespace LinkUnifier;

public static class SummaryOverviewCategory
{
    public static CategoryReportDocument Build(
        UnifiedAuditSnapshot snapshot,
        FolderNode rootTree,
        AuditStats stats,
        string rootNotesDir,
        Encoding enc)
    {
        var missingFilesCat = snapshot.GetCategory<MissingTargetFilesCategory>();
        var wrongPathsCat = snapshot.GetCategory<WrongRelativePathsCategory>();
        var brokenAnchorsCat = snapshot.GetCategory<BrokenAnchorsCategory>();
        var emptyFoldersCat = snapshot.GetCategory<EmptyFoldersCategory>();
        var missingReadmeCat = snapshot.GetCategory<MissingReadmeCategory>();
        var unindexedCat = snapshot.GetCategory<UnindexedLessonsCategory>();
        var navbarCat = snapshot.GetCategory<NavbarHealthCategory>();

        int structFull = stats.NavbarTotals.Full + stats.FooterTotals.Full + stats.CopyrightTotals.Full + stats.TocTotals.Full + stats.MapTotals.Full;
        int structMiss = stats.NavbarTotals.Missing + stats.FooterTotals.Missing + stats.CopyrightTotals.Missing + stats.TocTotals.Missing + stats.MapTotals.Missing;
        int structSkip = stats.NavbarTotals.Skipped + stats.FooterTotals.Skipped + stats.CopyrightTotals.Skipped + stats.TocTotals.Skipped + stats.MapTotals.Skipped;
        int structApp = stats.NavbarTotals.Approved + stats.FooterTotals.Approved + stats.CopyrightTotals.Approved + stats.TocTotals.Approved + stats.MapTotals.Approved;
        int structTotal = structFull + structMiss + structSkip;
        double structHealth = structTotal <= 0 ? 100.0 : ((structFull + structApp) * 100.0) / structTotal;

        int inProgressNewCount = stats.RejectedLog.Count(r => r.Contains(LibraryConstants.InProgressMarkerUpper));

        double domainsHealth = 100.0;
        double modulesHealth = snapshot.TotalModules == 0
            ? 100.0
            : ((snapshot.TotalModules - emptyFoldersCat.ProblemCount) * 100.0) / snapshot.TotalModules;

        var rows = new List<List<string>>
        {
            new() { "Домейни (основни папки)", $"{snapshot.TotalDomains} бр.", $"{domainsHealth:F1}%", "00-library-tree-map" },
            new() { "Модули (подпапки)", $"{snapshot.TotalModules} бр.", $"{modulesHealth:F1}%", "00-library-tree-map" },
            new() { "Уроци (.md файлове)", $"{snapshot.TotalLessons} бр.", $"{unindexedCat.HealthPercent:F1}%", "00-library-tree-map" },
            new() { "Папки без README.md", $"{missingReadmeCat.ProblemCount} бр.", $"{missingReadmeCat.HealthPercent:F1}%", missingReadmeCat.Slug },
            new() { "Синхронизирани Navbar / Footer", $"{stats.UpdatedNavFiles} бр.", $"{navbarCat.HealthPercent:F1}%", "07-nav-sync-report" },
            new() { "Оправени при текущата сесия", $"{stats.ApprovedLog.Count} бр.", "100.0%", "01-approved-links" },
            new() { "Маркирани 'в разработка' (нови)", $"{inProgressNewCount} бр.", "—", "08-in-progress-report" },
            new() { "Линкове към несъществуващи файлове", $"{missingFilesCat.ProblemCount} бр.", $"{missingFilesCat.HealthPercent:F1}%", missingFilesCat.Slug },
            new() { "Линкове с грешен относителен път", $"{wrongPathsCat.ProblemCount} бр.", $"{wrongPathsCat.HealthPercent:F1}%", wrongPathsCat.Slug },
            new() { "Невалидни #anchor котви", $"{brokenAnchorsCat.ProblemCount} бр.", $"{brokenAnchorsCat.HealthPercent:F1}%", brokenAnchorsCat.Slug },
            new() { "Изтрити остарели редове", $"{stats.DeletedLinesLog.Count} бр.", "—", "02-deleted-lines" },
            new() { "Празни папки от DFS обхождането", $"{emptyFoldersCat.ProblemCount} бр.", $"{emptyFoldersCat.HealthPercent:F1}%", emptyFoldersCat.Slug },
            new() { "CRUD операции по файлове/папки", $"{stats.CrudLog.Count} бр.", "—", "06-crud-operations-report" },
            new() { "Неиндексирани уроци в README.md", $"{unindexedCat.ProblemCount} бр.", $"{unindexedCat.HealthPercent:F1}%", unindexedCat.Slug },
            new() { "Структура (Nav/Foot/©/TOC/Map)", $"{structFull}/{structMiss}/{structSkip}/{structApp}", $"{structHealth:F1}%", "00-summary-report" }
        };

        // Съкратените таблици (единствено по категории, домейни и подпапки — без .md файлове)
        var compactSb = new StringBuilder();
        LinksCategoryTableBuilder.Append(compactSb, stats);
        StructureCategoryTableBuilder.Append(compactSb, stats, snapshot.Health);
        DomainBreakdownTableBuilder.Append(compactSb, rootTree, stats, snapshot.Health, foldersOnly: true);
        StructureDomainTableBuilder.Append(compactSb, rootTree, stats, snapshot.Health, rootNotesDir, enc, foldersOnly: true);
        RecommendationsSectionBuilder.Append(compactSb, stats, snapshot.Health);

        return new CategoryReportDocument
        {
            FileSlug = "00-summary-report",
            CategoryName = "00/ Общо одитно резюме",
            Title = $"ОБЩО ОДИТНО РЕЗЮМЕ — {snapshot.Timestamp}",
            Subtitle = "Обобщена таблица по категории + съкратени разбивки по домейни и подпапки",
            Headers = new List<string> { "Категория", "Брой", "Здраве", "Детайлен отчет" },
            Rows = rows,
            RawPreformattedBlocks = new List<string> { compactSb.ToString() }
        };
    }
}
