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
        var writer = new ConsoleWriter();
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);
        ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);

        var sb = new StringBuilder();
        SummaryHeaderSection.Append(sb, paths.ToolFolderName.ToUpperInvariant(), ts, tree, stats, snapshot.Health, cfg);
        writer.WriteLine();
        writer.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot, writer);
        writer.WriteLine();
        writer.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        writer.WriteLine();
    }

    public static void PrintStructureTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var writer = new ConsoleWriter();
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {ts}");
        StructureCategoryTableBuilder.Append(sb, stats, snapshot.Health);
        writer.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot, writer);
        writer.WriteLine();
        writer.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        writer.WriteLine();
    }

    public static void PrintStructureDomainTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var writer = new ConsoleWriter();
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {ts}");
        StructureDomainTableBuilder.Append(sb, tree, stats, snapshot.Health, paths.RootNotesDir, enc, foldersOnly: true);
        writer.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot, writer);
        writer.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        writer.WriteLine();
    }

    public static void PrintModuleSingleStat(string moduleLabel, (int Full, int Missing, int Skipped, int Approved) stat)
    {
        var writer = new ConsoleWriter();
        int total = stat.Full + stat.Missing + stat.Skipped;
        double health = total == 0 ? 100.0 : ((stat.Full + stat.Approved) * 100.0) / total;
        writer.WriteLine();
        writer.WriteLine($"🕒 Генериран: {GetTimestamp()}");
        writer.WriteLine($"📊 СТАТИСТИКА ЗА '{moduleLabel}': Пълни: {stat.Full} | Липсващи: {stat.Missing} | Приети: {stat.Skipped} | Одобрени: {stat.Approved} | Здраве: {health:F1}%");
    }

    public static void PrintLinksTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var writer = new ConsoleWriter();
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);
        ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {ts}");
        LinksCategoryTableBuilder.Append(sb, stats);
        writer.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot, writer);
        writer.WriteLine();
        writer.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        writer.WriteLine();
    }

    public static void PrintLinksDomainTable(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var writer = new ConsoleWriter();
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        string ts = GetTimestamp();
        var snapshot = UnifiedAuditEngine.Run(tree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine($"🕒 Генериран: {ts}");
        DomainBreakdownTableBuilder.Append(sb, tree, stats, snapshot.Health, foldersOnly: true);
        writer.Write(sb.ToString());
        PrintQaWarningsIfAny(snapshot, writer);
        writer.WriteLine();
        writer.WriteLine($"💾 Отчетите са обновени и запазени в: {paths.ToolFolderName}/{cfg.ReportsFolderName}/{cfg.SummaryReportFile}");
        writer.WriteLine();
    }

    private static void PrintQaWarningsIfAny(UnifiedAuditSnapshot snapshot, ConsoleWriter writer)
    {
        if (snapshot.QaConsistencyWarnings.Count == 0) return;
        writer.WriteLine();
        foreach (var w in snapshot.QaConsistencyWarnings)
            writer.WriteLine($"⚠️ {w}");
    }
}
