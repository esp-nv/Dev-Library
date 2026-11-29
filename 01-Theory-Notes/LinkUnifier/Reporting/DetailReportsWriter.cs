using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LinkUnifier;

public sealed class DetailReportsWriter : BaseReportWriter
{
    public static void WriteAll(FolderNode rootTree, AuditStats stats, string reportsDir, LinkUnifierConfig? cfg = null)
        => new DetailReportsWriter().GenerateAll(rootTree, stats, reportsDir, cfg ?? new LinkUnifierConfig());

    public void GenerateAll(FolderNode rootTree, AuditStats stats, string reportsDir, LinkUnifierConfig cfg)
    {
        Directory.CreateDirectory(reportsDir);
        SummaryReportWriter.Write(rootTree, stats, reportsDir, cfg);

        string ts = GetBulgarianTimestamp();
        var emptyDirs = new List<string>();
        TreeScanner.CollectEmptyNodes(rootTree, emptyDirs);

        var inProgressList = stats.RejectedLog
            .Where(r => r.Contains(LibraryConstants.InProgressMarkerUpper))
            .ToList();

        WriteListReport(
            Path.Combine(reportsDir, cfg.ApprovedReportFile),
            $"ОДОБРЕНИ И ПРИЛОЖЕНИ ПРОМЕНИ ({stats.ApprovedLog.Count}) — {ts}",
            stats.ApprovedLog,
            "Няма одобрени промени при това пускане.");

        WriteListReport(
            Path.Combine(reportsDir, cfg.DeletedReportFile),
            $"ИЗТРИТИ ОСТАРЕЛИ РЕДОВЕ ({stats.DeletedLinesLog.Count}) — {ts}",
            stats.DeletedLinesLog,
            "Няма изтрити редове при това пускане.");

        WriteGroupedAuditReport(stats, reportsDir, cfg.GroupedAuditReportFile, ts);

        WriteListReport(
            Path.Combine(reportsDir, cfg.EmptyFoldersReportFile),
            $"ПРАЗНИ ПАПКИ ОТ POST-ORDER DFS ОБХОЖДАНЕТО ({emptyDirs.Count}) — {ts}",
            emptyDirs.Select(d => $"📂 {d}"),
            "🎉 Няма празни директории в библиотеката!");

        WriteListReport(
            Path.Combine(reportsDir, cfg.CrudReportFile),
            $"CRUD ОПЕРАЦИИ ПО ФАЙЛОВЕ И ПАПКИ ({stats.CrudLog.Count}) — {ts}",
            stats.CrudLog,
            "Няма извършени CRUD операции при това пускане.");

        WriteListReport(
            Path.Combine(reportsDir, cfg.NavSyncReportFile),
            $"СИНХРОНИЗИРАНИ NAVBAR И FOOTER ФАЙЛОВЕ ({stats.NavSyncLog.Count}) — {ts}",
            stats.NavSyncLog,
            "Няма променени Navbar/Footer файлове (всички са актуални).");

        WriteListReport(
            Path.Combine(reportsDir, cfg.InProgressReportFile),
            $"МАРКИРАНИ В ПРОЦЕС / ЗА ДОБАВЯНЕ ПРИ СЕСИЯТА ({inProgressList.Count}) — {ts}",
            inProgressList,
            "Няма маркирани елементи 'в процес / за добавяне' при текущата сесия.");

        WriteMissingTargetFilesReport(stats, reportsDir, cfg.MissingFilesReportFile, ts);
    }

    private void WriteGroupedAuditReport(AuditStats stats, string reportsDir, string fileName, string ts)
    {
        int linkCount = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly);
        int anchorCount = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);

        var sb = new StringBuilder();
        AppendBannerHeader(sb, $"ГРУПИРАН ОДИТ ПО ФАЙЛ (1/ ЛИНКОВЕ: {linkCount} | 2/ #ANCHOR: {anchorCount} | ОБЩО: {stats.LastAuditIssues.Count}) — {ts}");

        if (stats.LastAuditIssues.Count == 0)
        {
            sb.AppendLine("🎉 Няма открити счупени линкове или невалидни котви!");
        }
        else
        {
            foreach (var fg in stats.LastAuditIssues.GroupBy(i => i.RelativeFile))
            {
                sb.AppendLine();
                sb.AppendLine($"📄 {fg.Key}:");
                var links = fg.Where(x => !x.IsAnchorOnly).ToList();
                var anchors = fg.Where(x => x.IsAnchorOnly).ToList();

                if (links.Count > 0)
                {
                    sb.AppendLine($"   1/ Линкове ({links.Count}):");
                    foreach (var l in links)
                        sb.AppendLine($"      • [#{l.Id}] ред {l.LineNumber}: {l.OriginalLink}  (Предложено: {l.ProposedReplacement})");
                }
                if (anchors.Count > 0)
                {
                    sb.AppendLine($"   2/ #anchor котви ({anchors.Count}):");
                    foreach (var a in anchors)
                        sb.AppendLine($"      • [#{a.Id}] ред {a.LineNumber}: {a.OriginalLink}  (Предложено: {a.ProposedReplacement})");
                }
            }
        }

        SaveReportFile(Path.Combine(reportsDir, fileName), sb.ToString());
    }

    private void WriteMissingTargetFilesReport(AuditStats stats, string reportsDir, string fileName, string ts)
    {
        var missingFiles = stats.LastAuditIssues
            .Where(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува"))
            .ToList();

        var sb = new StringBuilder();
        AppendBannerHeader(sb, $"ЛИНКОВЕ КЪМ НЕСЪЩЕСТВУВАЩИ ФАЙЛОВЕ (ИМА ЛИНК, НО НЯМА ФАЙЛ: {missingFiles.Count}) — {ts}");

        if (missingFiles.Count == 0)
        {
            sb.AppendLine("🎉 Всички линкове сочат към съществуващи файлове!");
        }
        else
        {
            var uniqueTargets = missingFiles
                .GroupBy(m => m.LinkTarget)
                .OrderByDescending(g => g.Count())
                .ToList();

            sb.AppendLine($"📌 Уникални липсващи целеви пътища: {uniqueTargets.Count}");
            sb.AppendLine("--------------------------------------------------------------------------------");
            foreach (var ug in uniqueTargets)
                sb.AppendLine($"   • {ug.Key}  (споменат {ug.Count()} пъти)");

            sb.AppendLine();
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("📂 РАЗБИВКА ПО ИЗХОДЕН ФАЙЛ (КЪДЕ СЕ НАМИРА ЛИНКЪТ):");
            sb.AppendLine("--------------------------------------------------------------------------------");

            foreach (var fg in missingFiles.GroupBy(m => m.RelativeFile))
            {
                sb.AppendLine();
                sb.AppendLine($"📄 {fg.Key} ({fg.Count()}):");
                foreach (var item in fg)
                    sb.AppendLine($"   • [#{item.Id}] ред {item.LineNumber}: {item.OriginalLink}");
            }
        }

        SaveReportFile(Path.Combine(reportsDir, fileName), sb.ToString());
    }
}
