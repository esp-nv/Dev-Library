using System;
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
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=====================================================================================");
            Console.WriteLine("🧭 ОПЦИЯ 3: ЦЕНТЪР ЗА СТРУКТУРА И ШАБЛОНИ (NAVBAR / FOOTER / © / TOC / MAP)");
            Console.WriteLine("=====================================================================================");
            Console.WriteLine("  1. 📊 Одит (Read-Only):");
            Console.WriteLine("       • [10]         -> Пълен + Съкратен заедно (и двете таблици)");
            Console.WriteLine("       • [1 или 11] -> Съкратен одит по категории (Navbar, Footer, ©, TOC, Карта)");
            Console.WriteLine("       • [12]         -> Пълен одит по домейни (подробна разбивка по папки)");
            Console.WriteLine("  2. ⚡ Бърза авто-синхронизация на цялата библиотека (с преглед на параметри и потвърждение)");
            Console.WriteLine("  3. 🧭 Интерактивен CRUD: Navbar + Footer (избор на файл/папка/домейн, изглед, одит, изтриване)");
            Console.WriteLine("  4. 📑 Интерактивен CRUD: Съдържание на темата (TOC)");
            Console.WriteLine("  5. 🗺️  Интерактивен CRUD: Карта на Подмодулите (MAP)");
            Console.WriteLine("  6. ©️  Интерактивен CRUD: Copyright © подпис");
            Console.WriteLine();
            ConsolePromptHelper.PrintGlobalCommands();
            Console.WriteLine("  0. 🔙 Изход към главното меню");
            Console.WriteLine("=====================================================================================");

            string choice = ConsolePromptHelper.ReadChoice("👉 Избери опция (10, 11, 12 или 2-6 / 0): ", paths, stats, cfg);
            if (choice == "__CLEAR__") continue;

            switch (choice)
            {
                case "0":
                    return;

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
                    Console.WriteLine("⚠️ Невалиден избор. Въведи 10, 11, 12, 2, 3, 4, 5, 6 или 0.");
                    break;
            }
        }
    }
}
