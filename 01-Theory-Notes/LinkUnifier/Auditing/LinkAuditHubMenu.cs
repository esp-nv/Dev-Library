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
            Console.WriteLine();
            Console.WriteLine("=====================================================================================");
            Console.WriteLine("🔍 ОПЦИЯ 4: ЦЕНТЪР ЗА ОДИТ И ПОПРАВКА НА ЛИНКОВЕ, #ANCHOR КОТВИ И ВЪНШНИ URL");
            Console.WriteLine("=====================================================================================");
            Console.WriteLine("  1. 📊 Одит на линкове и котви (Read-Only):");
            Console.WriteLine("       • [10]         -> Пълен + Съкратен заедно (и двете таблици)");
            Console.WriteLine("       • [1 или 11] -> Съкратен одит по категории (1/ Линкове, 2/ #anchor, 3/ Външни URL)");
            Console.WriteLine("       • [12]         -> Пълен одит по домейни (подробна разбивка по папки)");
            Console.WriteLine("  2. 🔍 Поправка на ВСИЧКИ счупени линкове + #anchor котви (пълен интерактивен одит)");
            Console.WriteLine("  3. ⚓ Поправка САМО на вътрешни котви (#anchors)");
            Console.WriteLine("  4. 🧩 Поправка САМО на линкове към несъществуващи файлове (текст + път)");
            Console.WriteLine("  5. 🌐 Външни URL линкове (http/https — преглед на списъка + проверка за невалидни)");
            Console.WriteLine("  6. 🏷️  Одит по категории (филтриране по избрани одитни категории — съкратен/пълен)");
            Console.WriteLine("  7. 📂 Одит по домейн / папка / файл (навигация + всички проблеми по категории)");
            Console.WriteLine();
            ConsolePromptHelper.PrintGlobalCommands();
            Console.WriteLine("  0. 🔙 Изход към главното меню");
            Console.WriteLine("=====================================================================================");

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
                    InteractiveAuditRunner.Run(paths.RootNotesDir, stats, cfg, anchorsOnly: false);
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    cachedTree = null;
                    ConsoleReportPreviewer.PrintLinksTable(paths, stats, cfg, enc);
                    break;

                case "3":
                    InteractiveAuditRunner.Run(paths.RootNotesDir, stats, cfg, anchorsOnly: true);
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    cachedTree = null;
                    ConsoleReportPreviewer.PrintLinksTable(paths, stats, cfg, enc);
                    break;

                case "4":
                    InteractiveAuditRunner.Run(paths.RootNotesDir, stats, cfg, anchorsOnly: false, missingFilesOnly: true);
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    cachedTree = null;
                    ConsoleReportPreviewer.PrintLinksTable(paths, stats, cfg, enc);
                    break;

                case "5":
                    LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                    ExternalLinkCollector.CollectAll(paths.RootNotesDir, stats, cfg, enc);
                    PrintExternalLinksOverview(stats);
                    break;

                case "6":
                    AuditScopeAndCategoryFilter.RunFilterByCategories(paths, stats, cfg, ref cachedTree);
                    break;

                case "7":
                    AuditScopeAndCategoryFilter.RunFilterByScope(paths, stats, cfg, ref cachedTree);
                    break;

                default:
                    Console.WriteLine("⚠️ Невалиден избор. Въведи 10, 11, 12, 2, 3, 4, 5, 6, 7 или 0.");
                    break;
            }
        }
    }

    private static void PrintExternalLinksOverview(AuditStats stats)
    {
        int uniqueCount = stats.ExternalLinks.Select(e => e.Url).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var invalid = stats.ExternalLinks.Where(e => !e.IsValidSyntax).ToList();

        Console.WriteLine();
        Console.WriteLine($"🕒 Генериран: {ConsoleReportPreviewer.GetTimestamp()}");
        Console.WriteLine($"🌐 ВЪНШНИ URL ЛИНКОВЕ: {stats.ExternalLinks.Count} общо | {uniqueCount} уникални | {invalid.Count} с невалиден синтаксис");
        Console.WriteLine(new string('-', 95));

        foreach (var item in stats.ExternalLinks)
        {
            string status = item.IsValidSyntax ? "[OK]" : "[НЕВАЛИДЕН]";
            Console.WriteLine($"  {status} {item.RelativeFile}:{item.LineNumber} -> {item.Url}");
        }
        Console.WriteLine(new string('-', 95));
    }
}
