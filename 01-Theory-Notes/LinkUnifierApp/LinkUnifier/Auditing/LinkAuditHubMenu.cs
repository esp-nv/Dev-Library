using System.Text;

namespace LinkUnifier;

public static class LinkAuditHubMenu
{
    public static void Show(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        Encoding enc)
    {
        FolderNode? cachedTree = null;

        while (true)
        {
            var writer = new ConsoleWriter();
            var menu = MainMenu.ById[MenuId.LinkAuditHub];
            var backItem = menu.Children.FirstOrDefault(x => x.Id == MenuId.LinkAuditBack);

            writer.WriteLine();
            writer.WriteLine("========================================================================");
            writer.WriteLine($"🔍 ОПЦИЯ {menu.Key}: {menu.Label}");
            writer.WriteLine("========================================================================");
            foreach (var item in menu.Children)
            {
                if (item.Id == MenuId.LinkAuditBack)
                    continue;

                writer.WriteLine($" {item.Key,2}. {item.Label}");
                foreach (var child in item.Children)
                    writer.WriteLine($"       • [{child.Key}] -> {child.Label}");
            }
            writer.WriteLine();
            ConsolePromptHelper.PrintGlobalCommands();
            if (backItem is not null)
                writer.WriteLine($"  {backItem.Key}. 🔙 {backItem.Label}");
            writer.WriteLine("========================================================================");

            string choice = ConsolePromptHelper.ReadChoice("👉 Избери опция (10, 11, 12 или 2-7 / 0): ", paths, stats, cfg);
            if (choice == "__CLEAR__") continue;

            switch (choice)
            {
                case "0":
                    return;

                case "1":
                case "11":
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    ConsoleReportPreviewer.PrintLinksTable(paths, stats, cfg, enc);
                    break;

                case "12":
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    ConsoleReportPreviewer.PrintLinksDomainTable(paths, stats, cfg, enc);
                    break;

                case "10":
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    ConsoleReportPreviewer.PrintLinksTable(paths, stats, cfg, enc);
                    ConsoleReportPreviewer.PrintLinksDomainTable(paths, stats, cfg, enc);
                    break;

                case "2":
                    InteractiveAuditRunner.Run(paths.RootNotesDir, stats, cfg, new ConsoleReader(), new ConsoleWriter(), anchorsOnly: false);
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    cachedTree = null;
                    ConsoleReportPreviewer.PrintLinksTable(paths, stats, cfg, enc);
                    break;

                case "3":
                    InteractiveAuditRunner.Run(paths.RootNotesDir, stats, cfg, new ConsoleReader(), new ConsoleWriter(), anchorsOnly: true);
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    cachedTree = null;
                    ConsoleReportPreviewer.PrintLinksTable(paths, stats, cfg, enc);
                    break;

                case "4":
                    InteractiveAuditRunner.Run(paths.RootNotesDir, stats, cfg, new ConsoleReader(), new ConsoleWriter(), anchorsOnly: false, missingFilesOnly: true);
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    cachedTree = null;
                    ConsoleReportPreviewer.PrintLinksTable(paths, stats, cfg, enc);
                    break;

                case "5":
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);
                    PrintExternalLinksOverview(stats, writer);
                    break;

                case "6":
                    AuditScopeAndCategoryFilter.RunFilterByCategories(paths, stats, cfg, ref cachedTree);
                    break;

                case "7":
                    AuditScopeAndCategoryFilter.RunFilterByScope(paths, stats, cfg, ref cachedTree);
                    break;

                default:
                    writer.WriteLine("⚠️ Невалиден избор. Въведи 10, 11, 12, 2, 3, 4, 5, 6, 7 или 0.");
                    break;
            }
        }
    }

    private static void PrintExternalLinksOverview(AuditStats stats, ConsoleWriter writer)
    {
        int uniqueCount = stats.ExternalLinks.Select(e => e.Url).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var invalid = stats.ExternalLinks.Where(e => !e.IsValidSyntax).ToList();

        writer.WriteLine();
        writer.WriteLine($"🕒 Генериран: {ConsoleReportPreviewer.GetTimestamp()}");
        writer.WriteLine($"🌐 ВЪНШНИ URL ЛИНКОВЕ: {stats.ExternalLinks.Count} общо | {uniqueCount} уникални | {invalid.Count} с невалиден синтаксис");
        writer.WriteLine(new string('-', 95));

        foreach (var item in stats.ExternalLinks)
        {
            string status = item.IsValidSyntax ? "[OK]" : "[НЕВАЛИДЕН]";
            writer.WriteLine($"  {status} {item.RelativeFile}:{item.LineNumber} -> {item.Url}");
        }
        writer.WriteLine(new string('-', 95));
    }
}
