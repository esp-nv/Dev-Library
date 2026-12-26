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
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);
        ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);

        var sb = new StringBuilder();
        SummaryHeaderSection.Append(sb, paths.ToolFolderName.ToUpperInvariant(), ts, tree, stats, snapshot.Health, cfg);
        Console.WriteLine();
        Console.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot);
        Console.WriteLine();
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();
    }

    public static void PrintStructureTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {ts}");
        StructureCategoryTableBuilder.Append(sb, stats, snapshot.Health);
        Console.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot);
        Console.WriteLine();
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();
    }

    public static void PrintStructureDomainTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {ts}");
        StructureDomainTableBuilder.Append(sb, tree, stats, snapshot.Health, paths.RootNotesDir, enc, foldersOnly: true);
        Console.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot);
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
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);
        ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {ts}");
        LinksCategoryTableBuilder.Append(sb, stats);
        Console.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot);
        Console.WriteLine();
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();
    }

    public static void PrintLinksDomainTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {ts}");
        DomainBreakdownTableBuilder.Append(sb, tree, stats, snapshot.Health, foldersOnly: true);
        Console.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot);
        Console.WriteLine();
        Console.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        Console.WriteLine();
    }

    private static void PrintQaWarningsIfAny(UnifiedAuditSnapshot snapshot)
    {
        if (snapshot.QaConsistencyWarnings.Count == 0) return;
        Console.WriteLine();
        foreach (var w in snapshot.QaConsistencyWarnings)
            Console.WriteLine($"⚠️ {w}");
    }
}
