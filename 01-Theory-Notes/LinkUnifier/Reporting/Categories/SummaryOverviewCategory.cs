namespace LinkUnifier;

public static class SummaryOverviewCategory
{
    public static CategoryReportDocument Build(FolderNode rootTree, AuditStats stats, LibraryHealthSnapshot health, string timestamp)
    {
        var m = LibraryHealthMetrics.Compute(rootTree, stats, health);
        int structFull = stats.NavbarTotals.Full + stats.FooterTotals.Full + stats.CopyrightTotals.Full + stats.TocTotals.Full + stats.MapTotals.Full;
        int structMiss = stats.NavbarTotals.Missing + stats.FooterTotals.Missing + stats.CopyrightTotals.Missing + stats.TocTotals.Missing + stats.MapTotals.Missing;
        int structSkip = stats.NavbarTotals.Skipped + stats.FooterTotals.Skipped + stats.CopyrightTotals.Skipped + stats.TocTotals.Skipped + stats.MapTotals.Skipped;
        int structApp = stats.NavbarTotals.Approved + stats.FooterTotals.Approved + stats.CopyrightTotals.Approved + stats.TocTotals.Approved + stats.MapTotals.Approved;
        int structTotal = structFull + structMiss + structSkip;
        double structHealth = structTotal <= 0 ? 100.0 : ((structFull + structApp) * 100.0) / structTotal;

        var rows = new List<List<string>>
        {
            new() { "Домейни (основни папки)", $"{m.TotalDomains} бр.", $"{m.DomainsHealth:F1}%", "00-library-tree-map" },
            new() { "Модули (подпапки)", $"{m.TotalModules} бр.", $"{m.ModulesHealth:F1}%", "00-library-tree-map" },
            new() { "Уроци (.md файлове)", $"{m.TotalLessons} бр.", $"{m.LessonsHealth:F1}%", "00-library-tree-map" },
            new() { "Папки без README.md", $"{health.MissingReadmeFolders.Count} бр.", "—", "05-empty-folders-report" },
            new() { "Синхронизирани Navbar / Footer", $"{stats.UpdatedNavFiles} бр.", $"{m.NavbarHealth:F1}%", "07-nav-sync-report" },
            new() { "Оправени при текущата сесия", $"{stats.ApprovedLog.Count} бр.", "100.0%", "01-approved-links" },
            new() { "Маркирани 'в разработка' (нови)", $"{m.InProgressNewCount} бр.", "—", "08-in-progress-report" },
            new() { "Линкове към несъществуващи файлове", $"{m.MissingFilesCount} бр.", $"{m.MissingFilesHealth:F1}%", "09-missing-target-files" },
            new() { "Линкове с грешен относителен път", $"{m.WrongPathsCount} бр.", $"{m.WrongPathsHealth:F1}%", "04-grouped-audit-report" },
            new() { "Невалидни #anchor котви", $"{m.BrokenAnchorsCount} бр.", $"{m.AnchorsHealth:F1}%", "04-grouped-audit-report" },
            new() { "Изтрити остарели редове", $"{stats.DeletedLinesLog.Count} бр.", "—", "02-deleted-lines" },
            new() { "Празни папки от DFS обхождането", $"{m.EmptyFoldersCount} бр.", $"{m.ModulesHealth:F1}%", "05-empty-folders-report" },
            new() { "CRUD операции по файлове/папки", $"{stats.CrudLog.Count} бр.", "—", "06-crud-operations-report" },
            new() { "Неиндексирани уроци в README.md", $"{health.UnindexedFiles.Count} бр.", $"{m.IndexedHealth:F1}%", "00-summary-report" },
            new() { "Структура (Nav/Foot/©/TOC/Map)", $"{structFull}/{structMiss}/{structSkip}/{structApp}", $"{structHealth:F1}%", "00-summary-report" }
        };

        return new CategoryReportDocument
        {
            FileSlug = "00-summary-report",
            CategoryName = "00/ Общо одитно резюме",
            Title = $"ОБЩО ОДИТНО РЕЗЮМЕ — {timestamp}",
            Subtitle = "Обобщена таблица по всички категории на библиотеката",
            Headers = new List<string> { "Категория", "Брой", "Здраве", "Детайлен отчет" },
            Rows = rows
        };
    }
}
