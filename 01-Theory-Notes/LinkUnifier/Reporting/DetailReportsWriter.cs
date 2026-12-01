using System.Text;

namespace LinkUnifier;

public sealed class DetailReportsWriter : BaseReportWriter
{
    public static void WriteAll(FolderNode rootTree, AuditStats stats, string reportsDir, LinkUnifierConfig? cfg = null)
        => new DetailReportsWriter().GenerateAll(rootTree, stats, reportsDir, cfg ?? new LinkUnifierConfig());

    public void GenerateAll(FolderNode rootTree, AuditStats stats, string reportsDir, LinkUnifierConfig cfg)
    {
        Directory.CreateDirectory(reportsDir);

        foreach (var oldFile in Directory.GetFiles(reportsDir))
        {
            string name = Path.GetFileName(oldFile);
            if (name.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (name.StartsWith("skipped-", System.StringComparison.OrdinalIgnoreCase)) continue;
            File.Delete(oldFile);
        }


        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        string toolDir = Directory.GetParent(reportsDir)?.FullName ?? "";
        string rootNotesDir = Directory.GetParent(toolDir)?.FullName ?? Directory.GetCurrentDirectory();
        var health = LibraryHealthAnalyzer.Analyze(rootTree, stats, rootNotesDir, reportsDir, enc);

        string ts = GetBulgarianTimestamp();
        var emptyDirs = new List<string>();
        TreeScanner.CollectEmptyNodes(rootTree, emptyDirs);

        var inProgressList = stats.RejectedLog
            .Where(r => r.Contains(LibraryConstants.InProgressMarkerUpper))
            .ToList();

        var documents = new List<CategoryReportDocument>
        {
            SummaryOverviewCategory.Build(rootTree, stats, health, ts),
            LibraryTreeMapCategory.Build(rootTree, ts),
            SimpleListCategoryFactory.FromItems("01-approved-links", "01/ Одобрени промени", $"ОДОБРЕНИ И ПРИЛОЖЕНИ ПРОМЕНИ — {ts}", "Промяна", stats.ApprovedLog, "Няма одобрени промени при това пускане."),
            SimpleListCategoryFactory.FromItems("02-deleted-lines", "02/ Изтрити редове", $"ИЗТРИТИ ОСТАРЕЛИ РЕДОВЕ — {ts}", "Изтрит ред", stats.DeletedLinesLog, "Няма изтрити редове при това пускане."),
            GroupedAuditCategory.Build(stats, ts),
            SimpleListCategoryFactory.FromItems("05-empty-folders-report", "05/ Празни папки", $"ПРАЗНИ ПАПКИ ОТ DFS ОБХОЖДАНЕТО — {ts}", "Директория", emptyDirs, "🎉 Няма празни директории в библиотеката!"),
            SimpleListCategoryFactory.FromItems("06-crud-operations-report", "06/ CRUD операции", $"CRUD ОПЕРАЦИИ ПО ФАЙЛОВЕ И ПАПКИ — {ts}", "Операция", stats.CrudLog, "Няма извършени CRUD операции при това пускане."),
            SimpleListCategoryFactory.FromItems("07-nav-sync-report", "07/ Navbar и Footer", $"СИНХРОНИЗИРАНИ NAVBAR И FOOTER — {ts}", "Синхронизиран файл", stats.NavSyncLog, "Няма променени Navbar/Footer файлове."),
            SimpleListCategoryFactory.FromItems("08-in-progress-report", "08/ В разработка", $"МАРКИРАНИ В ПРОЦЕС / ЗА ДОБАВЯНЕ — {ts}", "Елемент", inProgressList, "Няма маркирани елементи 'в процес'."),
            MissingTargetsCategory.Build(stats, ts)
        };

        ReportsCoordinator.ExportBatchAllFormats(documents, reportsDir);
    }
}