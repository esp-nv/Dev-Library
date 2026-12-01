using System;
using System.Globalization;
using System.Text;

namespace LinkUnifier;

public static class ConsoleReportPreviewer
{
    public static string GetTimestamp()
    {
        var bg = CultureInfo.GetCultureInfo("bg-BG");
        return DateTime.Now.ToString("dddd, yyyy-MM-dd HH:mm:ss", bg);
    }

    public static void PrintGeneralSummary(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        var health = LibraryHealthAnalyzer.Analyze(tree, stats, paths.RootNotesDir, paths.ReportsDir, enc);
        ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);

        var sb = new StringBuilder();
        SummaryHeaderSection.Append(sb, paths.ToolFolderName.ToUpperInvariant(), GetTimestamp(), tree, stats, health, cfg);
        Console.WriteLine();
        Console.Write(sb.ToString());
        Console.WriteLine();
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();

    }

    public static void PrintStructureTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        var health = LibraryHealthAnalyzer.Analyze(tree, stats, paths.RootNotesDir, paths.ReportsDir, enc);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {GetTimestamp()}");
        StructureCategoryTableBuilder.Append(sb, stats, health);
        Console.Write(sb.ToString());
        Console.WriteLine();
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();
    }
    public static void PrintStructureDomainTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        var health = LibraryHealthAnalyzer.Analyze(tree, stats, paths.RootNotesDir, paths.ReportsDir, enc);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {GetTimestamp()}");
        StructureDomainTableBuilder.Append(sb, tree, stats, health, paths.RootNotesDir, enc);
        Console.Write(sb.ToString());
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();

    }

    public static void PrintModuleSingleStat(string moduleLabel, (int Full, int Missing, int Skipped, int Approved) stat)
    {
        int total = stat.Full + stat.Missing + stat.Skipped;
        double health = total == 0 ? 100.0 : ((stat.Full + stat.Approved) * 100.0) / total;
        Console.WriteLine();
        Console.WriteLine($"🕒 Генериран: {GetTimestamp()}");
        Console.WriteLine($"📊 СТАТИСТИКА ЗА '{moduleLabel}': Пълни: {stat.Full} | Липсващи: {stat.Missing} | Приети: {stat.Skipped} | Одобрени: {stat.Approved} | Здраве: {health:F1}%");
    }

    public static void PrintLinksTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {GetTimestamp()}");
        LinksCategoryTableBuilder.Append(sb, stats);
        Console.Write(sb.ToString());
        Console.WriteLine();
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();
    }

    public static void PrintLinksDomainTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        var health = LibraryHealthAnalyzer.Analyze(tree, stats, paths.RootNotesDir, paths.ReportsDir, enc);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {GetTimestamp()}");
        DomainBreakdownTableBuilder.Append(sb, tree, stats, health);
        Console.Write(sb.ToString());
        Console.WriteLine();
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();
    }

}
