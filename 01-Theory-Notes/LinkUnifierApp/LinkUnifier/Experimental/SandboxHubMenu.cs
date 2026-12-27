using System.Text;

namespace LinkUnifier;

public static class SandboxHubMenu
{
    public static void Show(
        ref AppContextPaths paths,
        AuditStats stats,
        ref LinkUnifierConfig cfg,
        ref FolderNode? rootTree,
        string originalRootNotesDir)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();
        RunSandboxAuditSubMenu(paths, stats, cfg, originalRootNotesDir, ref rootTree, reader, writer);
    }

    private static void RunSandboxAuditSubMenu(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        string templateDir,
        ref FolderNode? rootTree,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        var hubNode = MainMenu.ById[MenuId.SandboxHub];
        var backNode = MainMenu.ById[MenuId.Exit];

        while (true)
        {
            writer.WriteLine();
            writer.WriteLine("=====================================================================================");
            writer.WriteLine($"🔎 {hubNode.Label}");
            writer.WriteLine("=====================================================================================");
            foreach (var child in hubNode.Children)
            {
                writer.WriteLine($"  {child.Key}. {child.Label}");
            }

            writer.WriteLine($"  {backNode.Key}. 🔙 Назад");

            var firstKey = hubNode.Children.FirstOrDefault()?.Key ?? "1";
            var lastKey = hubNode.Children.LastOrDefault()?.Key ?? "5";
            writer.Write($"👉 Избор [{backNode.Key}, {firstKey}-{lastKey}]: ");

            string sub = (reader.ReadLine() ?? "").Trim();
            if (sub == backNode.Key) return;

            int selectedIndex = -1;
            for (int i = 0; i < hubNode.Children.Count; i++)
            {
                if (hubNode.Children[i].Key == sub)
                {
                    selectedIndex = i;
                    break;
                }
            }

            switch (selectedIndex)
            {
                case 0:
                    string activeLabel = Path.GetFileName(paths.RootNotesDir);
                    SandboxAuditPreviewer.PrintSingleDirectoryAudit(paths.RootNotesDir, cfg, $"СЪКРАТЕН ОДИТ НА SANDBOX ({activeLabel})");
                    break;

                case 1:
                    writer.WriteLine("🔄 Сканиране на активните тестови бележки и генериране на обобщени таблици и отчети...");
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

                    writer.WriteLine();
                    writer.Write(sb.ToString());
                    writer.WriteLine($"✅ Пълният одит завърши! Отчетите в 4 формата са обновени в: {paths.ReportsDir}");
                    break;

                case 2:
                    AuditScopeAndCategoryFilter.RunFilterByCategories(paths, stats, cfg, ref rootTree);
                    break;

                case 3:
                    AuditScopeAndCategoryFilter.RunFilterByScope(paths, stats, cfg, ref rootTree);
                    break;

                case 4:
                    ResetSandboxState(paths, stats, cfg, ref rootTree, reader, writer);
                    break;

                default:
                    writer.WriteLine("⚠️ Невалиден избор.");
                    break;
            }
        }
    }

    private static void ResetSandboxState(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        ref FolderNode? rootTree,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        writer.Write("Сигурен ли си, че искаш да изчистиш кеша и генерираните отчети в Sandbox? [y/n]: ");
        string confirm = (reader.ReadLine() ?? "").Trim();
        if (!confirm.Equals("y", StringComparison.OrdinalIgnoreCase) &&
            !confirm.Equals("yes", StringComparison.OrdinalIgnoreCase) &&
            !confirm.Equals("д", StringComparison.OrdinalIgnoreCase))
        {
            writer.WriteLine("↩️ Ресетът е отменен.");
            return;
        }

        stats.Reset();
        rootTree = null;

        if (Directory.Exists(paths.ReportsDir))
        {
            foreach (var dir in Directory.GetDirectories(paths.ReportsDir))
            {
                try { Directory.Delete(dir, recursive: true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }

            foreach (var file in Directory.GetFiles(paths.ReportsDir))
            {
                try { File.Delete(file); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
        rootTree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        MenuDispatcher.SaveAll(paths, stats, cfg);

        writer.WriteLine("✅ Ресетът завърши: старите отчети са изчистени, а статистиката и дървото са презаредени на чисто.");
    }
}
