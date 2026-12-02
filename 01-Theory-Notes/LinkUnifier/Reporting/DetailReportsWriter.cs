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
            if (name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
            if (name.StartsWith("skipped-", StringComparison.OrdinalIgnoreCase)) continue;
            File.Delete(oldFile);
        }

        string toolDir = Directory.GetParent(reportsDir)?.FullName ?? "";
        string rootNotesDir = Directory.GetParent(toolDir)?.FullName ?? Directory.GetCurrentDirectory();
        string ts = GetBulgarianTimestamp();

        // Единствен източник на истината (Single Source of Truth)
        var snapshot = UnifiedAuditEngine.Run(rootTree, stats, rootNotesDir, reportsDir, cfg, ts);

        foreach (var warning in snapshot.QaConsistencyWarnings)
            Console.WriteLine($"⚠️ {warning}");

        var inProgressList = stats.RejectedLog
            .Where(r => r.Contains(LibraryConstants.InProgressMarkerUpper))
            .ToList();

        var documents = new List<CategoryReportDocument>
        {
            SummaryOverviewCategory.Build(snapshot, stats),
            LibraryTreeMapCategory.Build(rootTree, ts),
            SimpleListCategoryFactory.FromItems("01-approved-links", "01/ Одобрени промени", $"ОДОБРЕНИ И ПРИЛОЖЕНИ ПРОМЕНИ — {ts}", "Промяна", stats.ApprovedLog, "Няма одобрени промени при това пускане."),
            SimpleListCategoryFactory.FromItems("02-deleted-lines", "02/ Изтрити редове", $"ИЗТРИТИ ОСТАРЕЛИ РЕДОВЕ — {ts}", "Изтрит ред", stats.DeletedLinesLog, "Няма изтрити редове при това пускане."),
            GroupedAuditCategory.Build(stats, ts),
            SimpleListCategoryFactory.FromItems("06-crud-operations-report", "06/ CRUD операции", $"CRUD ОПЕРАЦИИ ПО ФАЙЛОВЕ И ПАПКИ — {ts}", "Операция", stats.CrudLog, "Няма извършени CRUD операции при това пускане."),
            SimpleListCategoryFactory.FromItems("07-nav-sync-report", "07/ Navbar и Footer", $"СИНХРОНИЗИРАНИ NAVBAR И FOOTER — {ts}", "Синхронизиран файл", stats.NavSyncLog, "Няма променени Navbar/Footer файлове."),
            SimpleListCategoryFactory.FromItems("08-in-progress-report", "08/ В разработка", $"МАРКИРАНИ В ПРОЦЕС / ЗА ДОБАВЯНЕ — {ts}", "Елемент", inProgressList, "Няма маркирани елементи 'в процес'."),
            RecommendationsCategory.Build(stats, snapshot.Health, ts)
        };

        // Генерира автоматично всички 9 ООП категории (04, 04b, 05, 05b, 05c, 07a, 07b, 07c, 09)
        foreach (var cat in snapshot.AllCategories)
            documents.Add(cat.ToReportDocument(ts));

        ReportsCoordinator.ExportBatchAllFormats(documents, reportsDir);
    }
}
