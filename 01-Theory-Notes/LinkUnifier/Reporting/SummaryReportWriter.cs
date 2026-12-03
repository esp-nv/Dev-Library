using System.Text;

namespace LinkUnifier;

public sealed class SummaryReportWriter : BaseReportWriter
{
    public static void Write(FolderNode rootTree, AuditStats stats, string reportsDir, LinkUnifierConfig? cfg = null)
        => new SummaryReportWriter().Generate(rootTree, stats, reportsDir, cfg ?? new LinkUnifierConfig());

    public void Generate(FolderNode rootTree, AuditStats stats, string reportsDir, LinkUnifierConfig cfg)
    {
        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        string ts = GetBulgarianTimestamp();
        string toolDir = Directory.GetParent(reportsDir)?.FullName ?? "LINKUNIFIER";
        string toolName = Path.GetFileName(toolDir).ToUpperInvariant();
        string rootNotesDir = !string.IsNullOrWhiteSpace(rootTree.FullPath) && Directory.Exists(rootTree.FullPath)
    ? rootTree.FullPath
    : (Directory.GetParent(toolDir)?.FullName ?? Directory.GetCurrentDirectory());


        var snapshot = UnifiedAuditEngine.Run(rootTree, stats, rootNotesDir, reportsDir, cfg, ts);
        ExternalLinkCollector.CollectAll(rootNotesDir, stats, cfg, enc);

        var sb = new StringBuilder();
        SummaryHeaderSection.Append(sb, toolName, ts, rootTree, stats, snapshot.Health, cfg);
        LinksCategoryTableBuilder.Append(sb, stats);
        StructureCategoryTableBuilder.Append(sb, stats, snapshot.Health);
        DomainBreakdownTableBuilder.Append(sb, rootTree, stats, snapshot.Health, foldersOnly: true);
        StructureDomainTableBuilder.Append(sb, rootTree, stats, snapshot.Health, rootNotesDir, enc, foldersOnly: true);
        RecommendationsSectionBuilder.Append(sb, stats, snapshot.Health);

        if (snapshot.QaConsistencyWarnings.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("?? QA опедсопефдемхъ гю йнмяхяремрмняр:");
            foreach (var warning in snapshot.QaConsistencyWarnings)
                sb.AppendLine($"   - {warning}");
        }

        SaveReportFile(Path.Combine(reportsDir, cfg.SummaryReportFile), sb.ToString(), enc);
    }
}
