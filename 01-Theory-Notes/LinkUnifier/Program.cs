using System;
using System.IO;
using System.Linq;
using System.Text;

namespace LinkUnifier;

internal static class Program
{
    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        string projectDir = FindProjectDirByCsproj(Directory.GetCurrentDirectory())
                            ?? FindProjectDirByCsproj(AppContext.BaseDirectory)
                            ?? Directory.GetCurrentDirectory();
        string rootNotesDir = Directory.GetParent(projectDir)?.FullName ?? Directory.GetCurrentDirectory();
        string toolFolderName = Path.GetFileName(projectDir);

        var cfg = LinkUnifierConfig.LoadOrCreate(projectDir);
        if (!cfg.IgnoredFolders.Contains(toolFolderName, StringComparer.OrdinalIgnoreCase))
            cfg.IgnoredFolders.Add(toolFolderName);

        string jsonMapPath = Path.Combine(projectDir, cfg.JsonMapFileName);
        string reportsDir = Path.Combine(projectDir, cfg.ReportsFolderName);
        string mdMapPath = Path.Combine(reportsDir, cfg.TreeMapReportFile);

        Directory.CreateDirectory(reportsDir);
        var stats = new AuditStats();
        FolderNode? rootTree = TreeScanner.BuildAndSaveTree(rootNotesDir, jsonMapPath, mdMapPath, cfg);

        while (true)
        {
            Console.WriteLine($"  1. 🌲 Пълен одит на структурата ({cfg.JsonMapFileName} + визуална таблица/йерархия .md)");
            Console.WriteLine("  2. 🛠️  CRUD управление на файлове и папки (подменю: одит, създаване, редакция, преименуване, изтриване)");
            Console.WriteLine("  3. 🧭 Синхронизация само на Navbar и Footer в цялата библиотека + репорт");
            Console.WriteLine("  4. 🔍 Одит и поправка на ВСИЧКИ счупени линкове и #anchor котви (1/ линкове; 2/ #anchor)");
            Console.WriteLine("  5. ⚓ Одит и поправка САМО на вътрешните котви (#anchors)");
            Console.WriteLine($"  6. 📊 Генериране на всички отделни отчети в папка {cfg.ReportsFolderName}/");
            Console.WriteLine("  7. 🚀 Пълен разширен цикъл (1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 9 с избор на всяка стъпка)");
            Console.WriteLine("  8. ⚡ Пълен съкратен цикъл (САМО одит на всичко + генериране на всички отчети)");
            Console.WriteLine("  9. 📑 Допълнителни README.md / # 01-00. Intro подмодули с авто-номер и котва");
            Console.WriteLine(" 10. 🧩 Интерактивен одит САМО на линкове към несъществуващи файлове (текст + път)");
            Console.WriteLine(" 11. 🧹 Изчистване на историята и отчетите (Reset за нова библиотека / чист старт)");
            Console.WriteLine(" 12. 🧪 Демо режим (сканиране на samples/demo-library -> samples/demo-reports)");
            Console.WriteLine(" 13. 📜 История на одитите и поправките по дати (преглед, търсене и прогрес във времето)");
            Console.WriteLine("  0. ❌ Изход");

            Console.Write("\n👉 Избери опция [0-13]: ");

            string choice = Console.ReadLine()?.Trim() ?? "0";
            if (choice == "0")
            {
                SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                Console.WriteLine($"\n👋 Довиждане! Всички отчети са запазени в: {reportsDir}");
                break;
            }

            switch (choice)
            {
                case "1":
                    rootTree = TreeScanner.BuildAndSaveTree(rootNotesDir, jsonMapPath, mdMapPath, cfg);
                    Console.WriteLine("✅ Дървото и картата са обновени!");
                    break;

                case "2":
                    CrudManager.RunCrudSubmenu(rootNotesDir, jsonMapPath, mdMapPath, stats, ref rootTree);
                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    break;

                case "3":
                    rootTree = TreeScanner.BuildAndSaveTree(rootNotesDir, jsonMapPath, mdMapPath, cfg);
                    NavigationSyncer.SyncAll(rootTree, rootNotesDir, stats);
                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    break;

                case "4":
                    InteractiveAuditRunner.Run(rootNotesDir, stats, cfg, anchorsOnly: false);
                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    break;

                case "5":
                    InteractiveAuditRunner.Run(rootNotesDir, stats, cfg, anchorsOnly: true);
                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    break;

                case "6":
                    LinkScanner.ScanAll(rootNotesDir, stats, cfg);
                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    Console.WriteLine($"✅ Всички отчети са генерирани в {toolFolderName}/{cfg.ReportsFolderName}/!");
                    break;

                case "7":
                    rootTree = TreeScanner.BuildAndSaveTree(rootNotesDir, jsonMapPath, mdMapPath, cfg);
                    Console.Write("👉 Стъпка 2/5: Да стартирам ли CRUD управление (Опция 2)? (y/n): ");
                    if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
                        CrudManager.RunCrudSubmenu(rootNotesDir, jsonMapPath, mdMapPath, stats, ref rootTree);

                    Console.Write("👉 Стъпка 3/5: Да синхронизирам ли Navbar и Footer (Опция 3)? (y/n): ");
                    if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
                        NavigationSyncer.SyncAll(rootTree!, rootNotesDir, stats);

                    Console.Write("👉 Стъпка 4/5: Да пусна ли интерактивен одит на счупени линкове и котви (Опция 4)? (y/n): ");
                    if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
                        InteractiveAuditRunner.Run(rootNotesDir, stats, cfg, anchorsOnly: false);

                    Console.Write("👉 Стъпка 5/5: Да отворя ли генератора за нови секции/файлове Scaffolding (Опция 9)? (y/n): ");
                    if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
                        ScaffoldGenerator.RunInteractiveScaffolding(rootNotesDir, jsonMapPath, stats, ref rootTree);

                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    break;


                case "8":
                    Console.WriteLine("⚡ Стартиране на пълен САМО-ОДИТ цикъл (Read-Only — без промяна на файлове)...");
                    LinkScanner.ScanAll(rootNotesDir, stats, cfg);
                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    Console.WriteLine("✅ Съкратеният Read-Only одит завърши! Нито един файл в библиотеката не е променен.");
                    break;


                case "9":
                    ScaffoldGenerator.RunInteractiveScaffolding(rootNotesDir, jsonMapPath, stats, ref rootTree);
                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    break;

                case "10":
                    InteractiveAuditRunner.Run(rootNotesDir, stats, cfg, anchorsOnly: false, missingFilesOnly: true);
                    SaveAll(rootNotesDir, jsonMapPath, mdMapPath, reportsDir, stats, cfg);
                    break;

                case "11":
                    Console.Write("⚠️ Сигурен ли си, че искаш да изтриеш всички отчети, логове и картата? (y/n): ");
                    if ((Console.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
                    {
                        stats.Reset();
                        if (File.Exists(jsonMapPath)) File.Delete(jsonMapPath);
                        if (Directory.Exists(reportsDir))
                        {
                            foreach (var file in Directory.GetFiles(reportsDir))
                            {
                                if (!Path.GetFileName(file).Equals(".gitkeep", StringComparison.OrdinalIgnoreCase))
                                    File.Delete(file);
                            }
                        }
                        Directory.CreateDirectory(reportsDir);
                        rootTree = TreeScanner.BuildAndSaveTree(rootNotesDir, jsonMapPath, mdMapPath, cfg);
                        DetailReportsWriter.WriteAll(rootTree, stats, reportsDir, cfg);
                        Console.WriteLine("✅ Историята е изчистена! Генерирана е чиста начална структура за текущата директория.");
                    }
                    else
                    {
                        Console.WriteLine("ℹ️ Операцията е отменена.");
                    }
                    break;

                case "12":
                    {
                        string demoRoot = Path.Combine(projectDir, "samples", "demo-library");
                        string demoReports = Path.Combine(projectDir, "samples", "demo-reports");
                        string demoJson = Path.Combine(demoReports, cfg.JsonMapFileName);
                        string demoMd = Path.Combine(demoReports, cfg.TreeMapReportFile);

                        if (!Directory.Exists(demoRoot))
                        {
                            Console.WriteLine($"⚠️ Демо папката не съществува: {demoRoot}");
                            break;
                        }

                        Directory.CreateDirectory(demoReports);
                        var demoStats = new AuditStats();
                        LinkScanner.ScanAll(demoRoot, demoStats, cfg);
                        SaveAll(demoRoot, demoJson, demoMd, demoReports, demoStats, cfg);
                        Console.WriteLine($"✅ Демо одитът приключи! Виж генерираните примери в: {demoReports}");
                        break;
                    }
                case "13":
                    AuditHistoryManager.RunInteractiveHistoryMenu(projectDir, rootNotesDir, stats);
                    break;



                default:
                    Console.WriteLine("⚠️ Невалиден избор. Моля, въведи цифра от 0 до 12.");
                    break;
            }
        }
    }

    private static void SaveAll(string rootNotesDir, string jsonMapPath, string mdMapPath, string reportsDir, AuditStats stats, LinkUnifierConfig cfg)
    {
        Directory.CreateDirectory(reportsDir);
        var tree = TreeScanner.BuildAndSaveTree(rootNotesDir, jsonMapPath, mdMapPath, cfg);
        DetailReportsWriter.WriteAll(tree, stats, reportsDir, cfg);
    }

    private static string? FindProjectDirByCsproj(string startDir)
    {
        var dir = new DirectoryInfo(startDir);
        while (dir != null)
        {
            if (dir.GetFiles("*.csproj").Length > 0)
                return dir.FullName;

            var childWithCsproj = dir.GetDirectories()
    .FirstOrDefault(d => !d.Name.StartsWith(".") && d.GetFiles("*.csproj").Length > 0);
            if (childWithCsproj != null)
                return childWithCsproj.FullName;

            dir = dir.Parent;
        }
        return null;
    }
}
