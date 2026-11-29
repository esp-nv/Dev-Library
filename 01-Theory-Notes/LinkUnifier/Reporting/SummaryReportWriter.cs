using System.IO;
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
        string rootNotesDir = Directory.GetParent(toolDir)?.FullName ?? Directory.GetCurrentDirectory();

        var health = LibraryHealthAnalyzer.Analyze(rootTree, stats, rootNotesDir, reportsDir, enc);
        ExternalLinkCollector.CollectAll(rootNotesDir, stats, cfg, enc);

        var sb = new StringBuilder();
        SummaryHeaderSection.Append(sb, toolName, ts, rootTree, stats, health, cfg);
        LinksCategoryTableBuilder.Append(sb, stats);
        StructureCategoryTableBuilder.Append(sb, stats, health);
        DomainBreakdownTableBuilder.Append(sb, rootTree, stats, health);
        RecommendationsSectionBuilder.Append(sb, stats, health);

        SaveReportFile(Path.Combine(reportsDir, cfg.SummaryReportFile), sb.ToString(), enc);
    }
}
