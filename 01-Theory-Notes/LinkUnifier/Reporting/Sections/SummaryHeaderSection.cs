using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LinkUnifier;

public static class SummaryHeaderSection
{
    public static void Append(
        StringBuilder sb,
        string toolName,
        string timestamp,
        FolderNode rootTree,
        AuditStats stats,
        LibraryHealthSnapshot health,
        LinkUnifierConfig cfg)
    {
        var m = LibraryHealthMetrics.Compute(rootTree, stats, health);

        int totalNonEmptyFolders = m.TotalDomains + m.TotalModules - m.EmptyFoldersCount;
        double readmeHealth = totalNonEmptyFolders <= 0
            ? 100.0
            : ((totalNonEmptyFolders - health.MissingReadmeFolders.Count) * 100.0) / totalNonEmptyFolders;

        int structFull = stats.NavbarTotals.Full + stats.FooterTotals.Full + stats.CopyrightTotals.Full + stats.TocTotals.Full + stats.MapTotals.Full;
        int structMiss = stats.NavbarTotals.Missing + stats.FooterTotals.Missing + stats.CopyrightTotals.Missing + stats.TocTotals.Missing + stats.MapTotals.Missing;
        int structSkip = stats.NavbarTotals.Skipped + stats.FooterTotals.Skipped + stats.CopyrightTotals.Skipped + stats.TocTotals.Skipped + stats.MapTotals.Skipped;
        int structApp = stats.NavbarTotals.Approved + stats.FooterTotals.Approved + stats.CopyrightTotals.Approved + stats.TocTotals.Approved + stats.MapTotals.Approved;
        int structTotal = structFull + structMiss + structSkip;
        double structHealth = structTotal <= 0 ? 100.0 : ((structFull + structApp) * 100.0) / structTotal;

        var missingFileIssues = stats.LastAuditIssues
            .Where(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува"))
            .ToList();

        var wrongPathIssues = stats.LastAuditIssues
            .Where(i => !i.IsAnchorOnly && !i.Reason.Contains("не съществува"))
            .ToList();

        var brokenAnchorIssues = stats.LastAuditIssues
            .Where(i => i.IsAnchorOnly)
            .ToList();

        string rep = cfg.ReportsFolderName + "/";

        sb.AppendLine("========================================================================================================================");
        sb.AppendLine($"ОБЩО ОДИТНО РЕЗЮМЕ ОТ {toolName} — {timestamp}");
        sb.AppendLine("========================================================================================================================");
        sb.AppendLine(string.Format("  {0,-35} | {1,-14} | {2,-8} | {3}",
            "Категория", "Брой", "Здраве", "Къде да намерим инфо"));
        sb.AppendLine("------------------------------------------------------------------------------------------------------------------------");

        AppendRow(sb, "Домейни (основни папки)", $"{m.TotalDomains} бр.", $"{m.DomainsHealth:F1}%",
            $"{rep}{cfg.TreeMapReportFile} (секция 'Домейни')");

        AppendRow(sb, "Модули (подпапки)", $"{m.TotalModules} бр.", $"{m.ModulesHealth:F1}%",
            $"{rep}{cfg.TreeMapReportFile} (секция 'Йерархия')");

        AppendRow(sb, "Уроци (.md файлове)", $"{m.TotalLessons} бр.", $"{m.LessonsHealth:F1}%",
            $"{rep}{cfg.TreeMapReportFile}");

        AppendRow(sb, "Преименувани *-Syntax.md", $"{stats.RenamedSyntaxFiles} бр.", "100.0%",
            $"{rep}{cfg.SummaryReportFile}");

        AppendRow(sb, "Създадени липсващи README.md", $"{stats.CreatedReadmes} бр.", "100.0%",
            $"{rep}{cfg.TreeMapReportFile}");

        AppendRow(sb, "Папки без README.md", $"{health.MissingReadmeFolders.Count} бр.", $"{readmeHealth:F1}%",
            FormatPathLocation($"{rep}{cfg.SummaryReportFile} (секция 'Препоръки')", health.MissingReadmeFolders));

        AppendRow(sb, "Синхронизирани Navbar / Footer", $"{stats.UpdatedNavFiles} бр.", $"{m.NavbarHealth:F1}%",
            $"{rep}{cfg.NavSyncReportFile}");

        AppendRow(sb, "Оправени при текущата сесия", $"{stats.ApprovedLog.Count} бр.", "100.0%",
            $"{rep}{cfg.ApprovedReportFile}");

        AppendRow(sb, "Маркирани 'в разработка' (нови)", $"{m.InProgressNewCount} бр.", "—",
            $"{rep}{cfg.InProgressReportFile}");

        AppendRow(sb, "Линкове към несъществуващи файлове", $"{m.MissingFilesCount} бр.", $"{m.MissingFilesHealth:F1}%",
            FormatIssueLocation($"{rep}{cfg.MissingFilesReportFile}", missingFileIssues));

        AppendRow(sb, "Линкове с грешен относителен път", $"{m.WrongPathsCount} бр.", $"{m.WrongPathsHealth:F1}%",
            FormatIssueLocation($"{rep}{cfg.GroupedAuditReportFile}", wrongPathIssues));

        AppendRow(sb, "Невалидни #anchor котви", $"{m.BrokenAnchorsCount} бр.", $"{m.AnchorsHealth:F1}%",
            FormatIssueLocation($"{rep}{cfg.GroupedAuditReportFile}", brokenAnchorIssues));

        AppendRow(sb, "Отказани / пропуснати при одита", $"{stats.SkippedLog.Count} бр.", "—",
            $"{rep}{cfg.SummaryReportFile}");

        AppendRow(sb, "Изтрити остарели редове", $"{stats.DeletedLinesLog.Count} бр.", "—",
            $"{rep}{cfg.DeletedReportFile}");

        AppendRow(sb, "Празни папки от DFS обхождането", $"{m.EmptyFoldersCount} бр.", $"{m.ModulesHealth:F1}%",
            FormatPathLocation($"{rep}{cfg.EmptyFoldersReportFile}", health.EmptyDirs));

        AppendRow(sb, "CRUD операции по файлове/папки", $"{stats.CrudLog.Count} бр.", "—",
            $"{rep}{cfg.CrudReportFile}");

        AppendRow(sb, "Неиндексирани уроци в README.md", $"{health.UnindexedFiles.Count} бр.", $"{m.IndexedHealth:F1}%",
            FormatPathLocation($"{rep}{cfg.SummaryReportFile} (секция 'Препоръки')", health.UnindexedFiles));

        AppendRow(sb, "Структура (Nav/Foot/©/TOC/Map)",
            $"{structFull}/{structMiss}/{structSkip}/{structApp}",
            $"{structHealth:F1}%",
            $"{rep}{cfg.SummaryReportFile} (таблица 'Структура')");

        sb.AppendLine();
    }

    private static void AppendRow(StringBuilder sb, string label, string countText, string healthText, string location)
    {
        sb.AppendLine(string.Format("• {0,-35} | {1,-14} | {2,-8} | {3}",
            label, countText, healthText, location));
    }

    private static string FormatIssueLocation(string reportFile, List<LinkIssue> issues)
    {
        if (issues.Count == 0) return $"{reportFile} (няма проблеми)";
        var first = issues.First();
        return $"{reportFile} -> {first.RelativeFile}:{first.LineNumber}" +
               (issues.Count > 1 ? $" (+ още {issues.Count - 1})" : "");
    }

    private static string FormatPathLocation(string reportFile, List<string> paths)
    {
        if (paths.Count == 0) return $"{reportFile} (няма проблеми)";
        return $"{reportFile} -> {paths.First()}:1" +
               (paths.Count > 1 ? $" (+ още {paths.Count - 1})" : "");
    }
}
