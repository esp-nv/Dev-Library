using System.Text;

namespace LinkUnifier;

public static class StructureHubMenu
{
    public static void Show(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        FolderNode? rootTree,
        Encoding enc)
    {
        var writer = new ConsoleWriter();
        var hubNode = MainMenu.ById[MenuId.TemplatesAndSync];
        var exitNode = MainMenu.ById[MenuId.Exit];

        while (true)
        {
            writer.WriteLine();
            writer.WriteLine("=====================================================================================");
            writer.WriteLine($"🧭 ОПЦИЯ {hubNode.Key}: {hubNode.Label}");
            writer.WriteLine("=====================================================================================");
            foreach (var child in hubNode.Children)
            {
                writer.WriteLine($"  {child.Key}. {child.Label}");
                foreach (var sub in child.Children)
                {
                    writer.WriteLine($"       • [{sub.Key}] -> {sub.Label}");
                }
            }

            writer.WriteLine();
            ConsolePromptHelper.PrintGlobalCommands();
            writer.WriteLine($"  {exitNode.Key}. 🔙 Изход към главното меню");
            writer.WriteLine("=====================================================================================");

            string choice = ConsolePromptHelper.ReadChoice($"👉 Избери опция (10, 11, 12 или 2-6 / {exitNode.Key}): ", paths, stats, cfg);
            if (choice == "__CLEAR__") continue;

            if (choice == exitNode.Key)
                return;

            switch (choice)
            {
                case "1":
                case "11":
                    SectionMapAuditService.RunAuditAndGenerateReport(paths.RootNotesDir, cfg, stats);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    ConsoleReportPreviewer.PrintStructureTable(paths, stats, cfg, enc);
                    break;

                case "12":
                    SectionMapAuditService.RunAuditAndGenerateReport(paths.RootNotesDir, cfg, stats);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    ConsoleReportPreviewer.PrintStructureDomainTable(paths, stats, cfg, enc);
                    break;

                case "10":
                    SectionMapAuditService.RunAuditAndGenerateReport(paths.RootNotesDir, cfg, stats);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    ConsoleReportPreviewer.PrintStructureTable(paths, stats, cfg, enc);
                    ConsoleReportPreviewer.PrintStructureDomainTable(paths, stats, cfg, enc);
                    break;

                case "2":
                    QuickSyncConfirmationRunner.RunWithPreviewAndConfirm(paths, stats, cfg, rootTree, enc);
                    break;

                case "3":
                    NavFooterCrudHandler.Run(StructuralTargetType.NavbarAndFooter, paths, stats, cfg, enc);
                    ConsoleReportPreviewer.PrintModuleSingleStat("Navbar + Footer", stats.NavbarTotals);
                    break;

                case "4":
                    SectionMapCrudManager.Run(paths.RootNotesDir, stats, cfg);
                    ConsoleReportPreviewer.PrintModuleSingleStat("Съдържание (TOC)", stats.TocTotals);
                    break;

                case "5":
                    SectionMapCrudManager.Run(paths.RootNotesDir, stats, cfg);
                    ConsoleReportPreviewer.PrintModuleSingleStat("Карта Подмодули (MAP)", stats.MapTotals);
                    break;

                case "6":
                    NavFooterCrudHandler.Run(StructuralTargetType.Copyright, paths, stats, cfg, enc);
                    ConsoleReportPreviewer.PrintModuleSingleStat("Copyright ©", stats.CopyrightTotals);
                    break;

                default:
                    writer.WriteLine($"⚠️ Невалиден избор. Въведи 10, 11, 12, 2, 3, 4, 5, 6 или {exitNode.Key}.");
                    break;
            }
        }
    }
}
