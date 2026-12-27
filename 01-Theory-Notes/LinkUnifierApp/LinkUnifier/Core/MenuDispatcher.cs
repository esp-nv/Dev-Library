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
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        while (true)
        {
            PrintMenu(paths, cfg, writer);
            var exitKey = MainMenu.ById[MenuId.Exit].Key;
            var visibleKeys = MainMenu.Root.Children
                .Where(item => item.Id is not (MenuId.ClearScreen or MenuId.RebuildAndRestart or MenuId.Exit))
                .Where(item => item.Id != MenuId.ResetTestFiles || cfg.ExperimentMode)
                .Select(item => item.Key)
                .ToList();

            string prompt = $"\n👉 Избери опция [{exitKey}, {visibleKeys.FirstOrDefault()}-{visibleKeys.LastOrDefault()}]: ";
            string choice = ConsolePromptHelper.ReadChoice(prompt, paths, stats, cfg);

            if (choice == "__CLEAR__")
                continue;

            if (choice == exitKey)
            {
                SaveAll(paths, stats, cfg);
                writer.WriteLine($"\n👋 Довиждане! Всички отчети са запазени в: {paths.ReportsDir}");
                return;
            }

            ExecuteOption(choice, ref paths, stats, ref cfg, ref rootTree, originalRootNotesDir, reader, writer);
        }
    }

    private static void PrintMenu(AppContextPaths paths, LinkUnifierConfig cfg, ConsoleWriter writer)
    {
        writer.WriteLine();
        if (cfg.ExperimentMode)
            writer.WriteLine($"  🧪 АКТИВЕН РЕЖИМ: EXPERIMENTAL (SANDBOX) -> {paths.RootNotesDir}");
        else
            writer.WriteLine($"  🟢 АКТИВЕН РЕЖИМ: ORIGINAL -> {paths.RootNotesDir}");

        writer.WriteLine();
        foreach (var item in MainMenu.Root.Children)
        {
            if (item.Id is MenuId.ClearScreen or MenuId.RebuildAndRestart or MenuId.Exit)
                continue;

            if (item.Id == MenuId.ResetTestFiles && !cfg.ExperimentMode)
                continue;

            if (item.Id == MenuId.AuditHistory)
                writer.WriteLine();

            writer.WriteLine($" {item.Key,2}. {item.Label}");
        }

        writer.WriteLine();
        ConsolePromptHelper.PrintGlobalCommands();

        var exitItem = MainMenu.ById[MenuId.Exit];
        writer.WriteLine($"  {exitItem.Key}. ❌ {exitItem.Label}");
        writer.WriteLine("=====================================================================================");
    }

    private static void ExecuteOption(
        string choice,
        ref AppContextPaths paths,
        AuditStats stats,
        ref LinkUnifierConfig cfg,
        ref FolderNode? rootTree,
        string originalRootNotesDir,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        var selected = MainMenu.Root.Children.FirstOrDefault(x => x.Key == choice);
        if (selected is null)
        {
            writer.WriteLine("⚠️ Невалиден избор. Моля, въведи опция от менюто.");
            return;
        }

        switch (selected.Id)
        {
            case MenuId.StructureAudit:
                rootTree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
                writer.WriteLine("✅ Дървото и картата са обновени!");
                break;

            case MenuId.StructureCrud:
                CrudManager.RunCrudSubmenu(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, stats, ref rootTree);
                SaveAll(paths, stats, cfg);
                break;

            case MenuId.TemplatesAndSync:
                StructureHubMenu.Show(paths, stats, cfg, rootTree, Encoding.UTF8);
                break;

            case MenuId.LinkAuditHub:
                LinkAuditHubMenu.Show(paths, stats, cfg, Encoding.UTF8);
                break;

            case MenuId.GenerateAllReports:
                LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                SaveAll(paths, stats, cfg);
                writer.WriteLine($"✅ Всички отчети са генерирани в {paths.ToolFolderName}/{cfg.ReportsFolderName}/!");
                break;

            case MenuId.FullExtendedCycle:
                RunGuidedFullCycle(paths, stats, cfg, ref rootTree, reader, writer);
                break;

            case MenuId.FullShortCycle:
                writer.WriteLine("⚡ Стартиране на пълен САМО-ОДИТ цикъл (Read-Only — без промяна на файлове)...");
                LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
                SaveAll(paths, stats, cfg);
                ConsoleReportPreviewer.PrintGeneralSummary(paths, stats, cfg, Encoding.UTF8);
                writer.WriteLine("✅ Съкратеният Read-Only одит завърши! Нито един файл в библиотеката не е променен.");
                break;

            case MenuId.ExtraReadmes:
                ScaffoldGenerator.RunInteractiveScaffolding(paths.RootNotesDir, paths.JsonMapPath, stats, ref rootTree);
                SaveAll(paths, stats, cfg);
                break;

            case MenuId.ResetHistoryAndReports:
                ResetReportsAndHistory(paths, stats, cfg, ref rootTree, reader, writer);
                break;

            case MenuId.DemoMode:
                RunDemoAudit(paths, cfg, writer);
                break;

            case MenuId.AuditHistory:
                AuditHistoryManager.RunInteractiveHistoryMenu(paths.ProjectDir, paths.RootNotesDir, stats);
                break;

            case MenuId.SandboxHub:
                SandboxHubMenu.Show(ref paths, stats, ref cfg, ref rootTree, originalRootNotesDir);
                break;

            default:
                writer.WriteLine("⚠️ Невалиден избор. Моля, въведи опция от менюто.");
                break;
        }
    }

    private static void RunGuidedFullCycle(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        ref FolderNode? rootTree,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        rootTree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);

        writer.Write($"👉 Стъпка 2/5: Да стартирам ли CRUD управление (Опция {MainMenu.ById[MenuId.StructureCrud].Key})? (y/n): ");
        if ((reader.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            CrudManager.RunCrudSubmenu(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, stats, ref rootTree);

        writer.Write($"👉 Стъпка 3/5: Да синхронизирам ли Navbar и Footer (Опция {MainMenu.ById[MenuId.TemplatesAndSync].Key})? (y/n): ");
        if ((reader.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            NavigationSyncer.SyncAll(rootTree!, paths.RootNotesDir, stats);

        writer.Write($"👉 Стъпка 4/5: Да пусна ли интерактивен одит на счупени линкове и котви (Опция {MainMenu.ById[MenuId.LinkAuditHub].Key})? (y/n): ");
        if ((reader.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            InteractiveAuditRunner.Run(paths.RootNotesDir, stats, cfg, reader, writer, anchorsOnly: false);

        writer.Write($"👉 Стъпка 5/5: Да отворя ли генератора за нови секции/файлове Scaffolding (Опция {MainMenu.ById[MenuId.ExtraReadmes].Key})? (y/n): ");
        if ((reader.ReadLine()?.Trim().ToLowerInvariant() ?? "n") == "y")
            ScaffoldGenerator.RunInteractiveScaffolding(paths.RootNotesDir, paths.JsonMapPath, stats, ref rootTree);

        SaveAll(paths, stats, cfg);
    }

    private static void ResetReportsAndHistory(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        ref FolderNode? rootTree,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        writer.Write("⚠️ Сигурен ли си, че искаш да изтриеш всички отчети, логове и картата? (y/n): ");
        if ((reader.ReadLine()?.Trim().ToLowerInvariant() ?? "n") != "y")
        {
            writer.WriteLine("ℹ️ Операцията е отменена.");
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
        writer.WriteLine("✅ Историята е изчистена! Генерирана е чиста начална структура за текущата директория.");
    }

    private static void RunDemoAudit(AppContextPaths paths, LinkUnifierConfig cfg, ConsoleWriter writer)
    {
        string demoRoot = Path.Combine(paths.ProjectDir, "samples", "demo-library");
        string demoReports = Path.Combine(paths.ProjectDir, "samples", "demo-reports");

        if (!Directory.Exists(demoRoot))
        {
            writer.WriteLine($"⚠️ Демо папката не съществува: {demoRoot}");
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
        writer.WriteLine($"✅ Демо одитът приключи! Виж генерираните примери в: {demoReports}");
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
