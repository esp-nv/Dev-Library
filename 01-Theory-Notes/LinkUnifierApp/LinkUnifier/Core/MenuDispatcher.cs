using System;
using System.IO;
using System.Text;

namespace LinkUnifier;

public sealed class AppContextPaths
{
    public required string ProjectDir { get; init; }
    public required string RootNotesDir { get; init; }
    public required string ToolFolderName { get; init; }
    public required string JsonMapPath { get; init; }
    public required string ReportsDir { get; init; }
    public required string MdMapPath { get; init; }
}

public static class MenuDispatcher
{
    public static void RunLoop(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, FolderNode? rootTree, string originalRootNotesDir)
    {
        while (true)
        {
            PrintMenu(paths, cfg);
            string prompt = "\n👉 Избери опция [0-12]: ";
            string choice = ConsolePromptHelper.ReadChoice(prompt, paths, stats, cfg);

            if (choice == "__CLEAR__")
                continue;

            if (choice == "0")
            {
                SaveAll(paths, stats, cfg);
                Console.WriteLine($"\n👋 Довиждане! Всички отчети са запазени в: {paths.ReportsDir}");
                return;
            }

            ExecuteOption(choice, ref paths, stats, ref cfg, ref rootTree, originalRootNotesDir);
        }
    }

    private static void PrintMenu(AppContextPaths paths, LinkUnifierConfig cfg)
    {
        Console.WriteLine();
        if (cfg.ExperimentMode)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  🧪 АКТИВЕН РЕЖИМ: EXPERIMENTAL (SANDBOX) -> {paths.RootNotesDir}");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  🟢 АКТИВЕН РЕЖИМ: ORIGINAL -> {paths.RootNotesDir}");
            Console.ResetColor();
        }

        Console.WriteLine();
        Console.WriteLine($"  1. 🌲 Пълен одит на структурата ({cfg.JsonMapFileName} + визуална таблица/йерархия .md)");
        Console.WriteLine("  2. 🛠️  CRUD управление на файлове и папки (подменю: одит, създаване, редакция, преименуване, изтриване)");
        Console.WriteLine("  3. 🧭 Управление на структура и шаблони (Navbar, Footer, Copyright ©, TOC, Карта + авто-синхронизация)");
        Console.WriteLine("  4. 🔍 Одит и поправка на линкове, #anchor котви и външни URL (всички, само котви, липсващи файлове, http)");
        Console.WriteLine($"  5. 📊 Генериране на всички отделни отчети в папка {cfg.ReportsFolderName}/");
        Console.WriteLine("  6. 🚀 Пълен разширен цикъл (1 -> 2 -> 3 -> 4 -> 5 -> 8 с избор на всяка стъпка)");
        Console.WriteLine("  7. ⚡ Пълен съкратен цикъл (САМО одит на всичко + генериране на всички отчети)");
        Console.WriteLine("  8. 📑 Допълнителни README.md / # 01-00. Intro подмодули с авто-номер и котва");
        Console.WriteLine("  9. 🧹 Изчистване на историята и отчетите (Reset за нова библиотека / чист старт)");
        Console.WriteLine(" 10. 🧪 Демо режим (сканиране на samples/demo-library -> samples/demo-reports)");
        Console.WriteLine();
        Console.WriteLine(" 11. 📜 История на одитите и поправките по дати (преглед, търсене и прогрес във времето)");
        Console.WriteLine($" 12. 🧪 Sandbox & Experimental център (текущ: {(cfg.ExperimentMode ? "EXPERIMENTAL" : "ORIGINAL")})");
        if (cfg.ExperimentMode)
            Console.WriteLine(" 13. 🔄 Нулирай тестовите файлове (ActiveNotes <- TemplateBrokenNotes)");
        Console.WriteLine();
        ConsolePromptHelper.PrintGlobalCommands();
        Console.WriteLine("  0. ❌ Изход");
        Console.WriteLine("=====================================================================================");
    }

    private static void ExecuteOption(
        string choice,
        ref AppContextPaths paths,
        AuditStats stats,
        ref LinkUnifierConfig cfg,
        ref FolderNode? rootTree,
        string originalRootNotesDir)
    {
        switch (choice)
        {
            case "1":
                rootTree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
                Console.WriteLine("✅ Дървото и картата са обновени!");
                break;

            case "2":
                CrudManager.RunCrudSubmenu(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, stats, ref rootTree);
                SaveAll(paths, stats, cfg);
                break;

            case "3":
                StructureHubMenu.Show(paths, stats, cfg, rootTree, Encoding.UTF8);
                break;

            case "4":
                LinkAuditHubMenu.Show(paths, stats, cfg, Encoding.UTF8);
                break;

            case "5":
                LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                SaveAll(paths, stats, cfg);
                Console.WriteLine($"✅ Всички отчети са генерирани в {paths.ToolFolderName}/{cfg.ReportsFolderName}/!");
                break;

            case "6":
                RunGuidedFullCycle(paths, stats, cfg, ref rootTree);
                break;

            case "7":
                Console.WriteLine("⚡ Стартиране на пълен САМО-ОДИТ цикъл (Read-Only — без промяна на файлове)...");
                LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                SaveAll(paths, stats, cfg);
                ConsoleReportPreviewer.PrintGeneralSummary(paths, stats, cfg, Encoding.UTF8);
                Console.WriteLine("✅ Съкратеният Read-Only одит завърши! Нито един файл в библиотеката не е променен.");
                break;

            case "8":
                ScaffoldGenerator.RunInteractiveScaffolding(paths.RootNotesDir, paths.JsonMapPath, stats, ref rootTree);
                SaveAll(paths, stats, cfg);
                break;

            case "9":
                ResetReportsAndHistory(paths, stats, cfg, ref rootTree);
                break;

            case "10":
                RunDemoAudit(paths, cfg);
                break;

            case "11":
                AuditHistoryManager.RunInteractiveHistoryMenu(paths.ProjectDir, paths.RootNotesDir, stats);
                break;

            case "12":
                SandboxHubMenu.Show(ref paths, stats, ref cfg, ref rootTree, originalRootNotesDir);
                break;
         

            default:
                Console.WriteLine("⚠️ Невалиден избор. Моля, въведи опция от менюто.");
                break;
        }
    }

    private static void RunGuidedFullCycle(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, ref FolderNode? rootTree)
    {
        rootTree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);

        Console.Write("👉 Стъпка 2/5: Да стартирам ли CRUD управление (Опция 2)? (y/n): ");
        if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            CrudManager.RunCrudSubmenu(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, stats, ref rootTree);

        Console.Write("👉 Стъпка 3/5: Да синхронизирам ли Navbar и Footer (Опция 3)? (y/n): ");
        if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            NavigationSyncer.SyncAll(rootTree!, paths.RootNotesDir, stats);

        Console.Write("👉 Стъпка 4/5: Да пусна ли интерактивен одит на счупени линкове и котви (Опция 4)? (y/n): ");
        if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            InteractiveAuditRunner.Run(paths.RootNotesDir, stats, cfg, anchorsOnly: false);

        Console.Write("👉 Стъпка 5/5: Да отворя ли генератора за нови секции/файлове Scaffolding (Опция 8)? (y/n): ");
        if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            ScaffoldGenerator.RunInteractiveScaffolding(paths.RootNotesDir, paths.JsonMapPath, stats, ref rootTree);

        SaveAll(paths, stats, cfg);
    }

    private static void ResetReportsAndHistory(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, ref FolderNode? rootTree)
    {
        Console.Write("⚠️ Сигурен ли си, че искаш да изтриеш всички отчети, логове и картата? (y/n): ");
        if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") != "y")
        {
            Console.WriteLine("ℹ️ Операцията е отменена.");
            return;
        }

        stats.Reset();
        if (File.Exists(paths.JsonMapPath)) File.Delete(paths.JsonMapPath);
        if (Directory.Exists(paths.ReportsDir))
        {
            foreach (var file in Directory.GetFiles(paths.ReportsDir))
            {
                if (!Path.GetFileName(file).Equals(".gitkeep", StringComparison.OrdinalIgnoreCase))
                    File.Delete(file);
            }
        }

        Directory.CreateDirectory(paths.ReportsDir);
        rootTree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        DetailReportsWriter.WriteAll(rootTree, stats, paths.ReportsDir, cfg);
        Console.WriteLine("✅ Историята е изчистена! Генерирана е чиста начална структура за текущата директория.");
    }

        private static void RunDemoAudit(AppContextPaths paths, LinkUnifierConfig cfg)
    {
        string demoRoot = Path.Combine(paths.ProjectDir, "samples", "demo-library");
        string demoReports = Path.Combine(paths.ProjectDir, "samples", "demo-reports");

        if (!Directory.Exists(demoRoot))
        {
            Console.WriteLine($"⚠️ Демо папката не съществува: {demoRoot}");
            return;
        }

        var demoPaths = new AppContextPaths
        {
            ProjectDir = paths.ProjectDir,
            RootNotesDir = demoRoot,
            ToolFolderName = paths.ToolFolderName,
            ReportsDir = demoReports,
            JsonMapPath = Path.Combine(demoReports, cfg.JsonMapFileName),
            MdMapPath = Path.Combine(demoReports, cfg.TreeMapReportFile)
        };

        var demoStats = new AuditStats();
        LinkScanner.ScanAll(demoRoot, demoStats, cfg);
        SaveAll(demoPaths, demoStats, cfg);
        Console.WriteLine($"✅ Демо одитът приключи! Виж генерираните примери в: {demoReports}");
    }

    public static void SaveAll(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg)
    {
        Directory.CreateDirectory(paths.ReportsDir);
        if (stats.ValidRefs.Count == 0 && stats.ExternalLinks.Count == 0)
            LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);

        SectionMapAuditService.RunAuditAndGenerateReport(paths.RootNotesDir, cfg, stats);
        var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
        DetailReportsWriter.WriteAll(tree, stats, paths.ReportsDir, cfg);
    }
}
