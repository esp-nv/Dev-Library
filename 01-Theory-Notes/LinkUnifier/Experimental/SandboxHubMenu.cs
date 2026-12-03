using LinkUnifier;
using System.Text;

private static void RunSandboxAuditSubMenu(
       AppContextPaths paths,
       AuditStats stats,
       LinkUnifierConfig cfg,
       string templateDir,
       ref FolderNode? rootTree)
{
    while (true)
    {
        Console.WriteLine();
        Console.WriteLine("=====================================================================================");
        Console.WriteLine("🔎 ОДИТ НА SANDBOX — ПОДМЕНЮ");
        Console.WriteLine("=====================================================================================");
        Console.WriteLine("  1. ⚡ Съкратен одит (бърз преглед на ActiveNotes в 1 компактна таблица)");
        Console.WriteLine("  2. 📊 Пълен одит (обобщени таблици по домейни/подпапки + отчети в 4 формата)");
        Console.WriteLine("  3. 🏷️  По категории (филтриране по избрани одитни категории — съкратен/пълен)");
        Console.WriteLine("  4. 📂 По домейн / папка / файл (навигация + всички проблеми по категории)");
        Console.WriteLine("  0. 🔙 Назад");
        Console.Write("👉 Избор [0-4]: ");

        string sub = (Console.ReadLine() ?? "").Trim();
        if (sub == "0") return;

        if (sub == "1")
        {
            string activeLabel = Path.GetFileName(paths.RootNotesDir);
            SandboxAuditPreviewer.PrintSingleDirectoryAudit(paths.RootNotesDir, cfg, $"СЪКРАТЕН ОДИТ НА SANDBOX ({activeLabel})");
        }
        else if (sub == "2")
        {
            Console.WriteLine("🔄 Сканиране на активните тестови бележки и генериране на обобщени таблици и отчети...");
            stats.Reset();
            LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
            rootTree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
            MenuDispatcher.SaveAll(paths, stats, cfg);

            Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
            string ts = ConsoleReportPreviewer.GetTimestamp();
            var snapshot = UnifiedAuditEngine.Run(rootTree, stats, paths.RootNotesDir, paths.ReportsDir, cfg, ts);
            ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);

            var sb = new StringBuilder();
            SummaryHeaderSection.Append(sb, $"{paths.ToolFolderName.ToUpperInvariant()} (SANDBOX)", ts, rootTree, stats, snapshot.Health, cfg);
            LinksCategoryTableBuilder.Append(sb, stats);
            StructureCategoryTableBuilder.Append(sb, stats, snapshot.Health);
            DomainBreakdownTableBuilder.Append(sb, rootTree, stats, snapshot.Health, foldersOnly: true);
            StructureDomainTableBuilder.Append(sb, rootTree, stats, snapshot.Health, paths.RootNotesDir, enc, foldersOnly: true);
            RecommendationsSectionBuilder.Append(sb, stats, snapshot.Health);

            Console.WriteLine();
            Console.Write(sb.ToString());
            Console.WriteLine($"✅ Пълният одит завърши! Отчетите в 4 формата са обновени в: {paths.ReportsDir}");
        }
        else if (sub == "3")
        {
            AuditScopeAndCategoryFilter.RunFilterByCategories(paths, stats, cfg, ref rootTree);
        }
        else if (sub == "4")
        {
            AuditScopeAndCategoryFilter.RunFilterByScope(paths, stats, cfg, ref rootTree);
        }
        else
        {
            Console.WriteLine("⚠️ Невалиден избор.");
        }
    }
}