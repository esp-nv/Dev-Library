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
        while (true)
        {
            string sandboxRoot = Path.Combine(paths.ProjectDir, cfg.SandboxFolderName);
            string templateDir = Path.Combine(sandboxRoot, "TemplateBrokenNotes");
            string customDropInDir = SandboxCustomDropInService.GetCustomDropInDir(paths.ProjectDir, cfg);
            Directory.CreateDirectory(customDropInDir);

            Console.WriteLine();
            Console.WriteLine("=====================================================================================");
            Console.WriteLine("🧪 SANDBOX CRUD УПРАВЛЕНИЕ НА ТЕСТОВИ ФАЙЛОВЕ И ПАПКИ — ПОДМЕНЮ");
            Console.WriteLine("=====================================================================================");
            Console.WriteLine($"  Текущ режим       : {(cfg.ExperimentMode ? "🧪 EXPERIMENTAL (Sandbox)" : "🟢 ORIGINAL (Реална библиотека)")}");
            Console.WriteLine($"  Активна папка     : {paths.RootNotesDir}");
            Console.WriteLine($"  Папка за добавяне : {customDropInDir}");
            Console.WriteLine("-------------------------------------------------------------------------------------");
            Console.WriteLine("  1. 🔎 Одит на Sandbox (съкратен или пълен одит + отчети в Sandbox/reports)");
            Console.WriteLine("  2. ➕ Добави папки, подпапки или файлове в Sandbox (от библиотеката)");
            Console.WriteLine("  3. 🗑️  Изтрий папка или файл от Sandbox (по номер от списъка)");
            Console.WriteLine("  4. 📥 Презареди и одитирай ръчно добавени папки/файлове от CustomDropIn -> в теста");
            Console.WriteLine("  5. 🔄 Нулирай тестовите файлове (ActiveNotes <- TemplateBrokenNotes)");
            Console.WriteLine("  6. ⚙️  Настройки на Sandbox (превключване Original ↔ Experimental, име на папка, JSON)");
            Console.WriteLine();
            Console.WriteLine("-------------------------------------------------------------------------------------");
            ConsolePromptHelper.PrintGlobalCommands();
            Console.WriteLine("  0. 🔙 Назад към главното меню");
            Console.WriteLine("=====================================================================================");

            string choice = ConsolePromptHelper.ReadChoice("\n👉 Избери опция [0-6]: ", paths, stats, cfg, "0", "1", "2", "3", "4", "5", "6");
            if (choice is "__CLEAR__" or "__INVALID__") continue;

            switch (choice)
            {
                case "0":
                    return;

                case "1":
                    RunSandboxAuditSubMenu(paths, stats, cfg, templateDir, ref rootTree);
                    break;

                case "2":
                    if (SandboxTreeSelector.BrowseAndSelect(paths, stats, cfg, originalRootNotesDir))
                        rootTree = null;
                    break;

                case "3":
                    if (SandboxDeleteSelector.BrowseAndDelete(paths, stats, cfg))
                        rootTree = null;
                    break;

                case "4":
                    SandboxCustomDropInService.RescanAuditAndInclude(paths.ProjectDir, cfg);
                    stats.Reset();
                    rootTree = null;
                    break;

                case "5":
                    SandboxFolderCopier.ResetActiveNotesFromTemplate(paths.ProjectDir, cfg);
                    stats.Reset();
                    rootTree = null;
                    break;

                case "6":
                    EditSandboxSettings(ref paths, stats, ref cfg, ref rootTree, originalRootNotesDir);
                    break;

                default:
                    Console.WriteLine("⚠️ Невалиден избор.");
                    break;
            }
        }
    }

    private static void RunSandboxAuditSubMenu(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        string templateDir,
        ref FolderNode? rootTree)
    {
        Console.WriteLine();
        Console.WriteLine("🔎 ОДИТ НА SANDBOX:");
        Console.WriteLine("  1. ⚡ Съкратен одит (бърз преглед на ActiveNotes в 1 компактна таблица)");
        Console.WriteLine("  2. 📊 Пълен одит (всички пълни таблици в конзолата + генериране на отчети в 5 формата)");
        Console.WriteLine("  0. 🔙 Назад");
        Console.Write("👉 Избор [0-2]: ");

        string sub = (Console.ReadLine() ?? "").Trim();
        if (sub == "1")
        {
            string activeLabel = Path.GetFileName(paths.RootNotesDir);
            SandboxAuditPreviewer.PrintSingleDirectoryAudit(paths.RootNotesDir, cfg, $"СЪКРАТЕН ОДИТ НА SANDBOX ({activeLabel})");
        }
        else if (sub == "2")
        {
            Console.WriteLine("🔄 Сканиране на активните тестови бележки и генериране на пълни таблици и отчети...");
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
            DomainBreakdownTableBuilder.Append(sb, rootTree, stats, snapshot.Health);
            StructureDomainTableBuilder.Append(sb, rootTree, stats, snapshot.Health, paths.RootNotesDir, enc);
            RecommendationsSectionBuilder.Append(sb, stats, snapshot.Health);

            Console.WriteLine();
            Console.Write(sb.ToString());
            Console.WriteLine($"✅ Пълният одит завърши! Отчетите в 5 формата са обновени в: {paths.ReportsDir}");
        }
    }

    private static void EditSandboxSettings(
        ref AppContextPaths paths,
        AuditStats stats,
        ref LinkUnifierConfig cfg,
        ref FolderNode? rootTree,
        string originalRootNotesDir)
    {
        Console.WriteLine();
        Console.WriteLine("⚙️  НАСТРОЙКИ НА SANDBOX:");
        Console.WriteLine($"  1. 🔀 Превключи режим: {(cfg.ExperimentMode ? "EXPERIMENTAL -> ORIGINAL" : "ORIGINAL -> EXPERIMENTAL (Sandbox)")}");
        Console.WriteLine($"  2. 📁 Смени името на Sandbox папката (текущо: {cfg.SandboxFolderName})");
        Console.WriteLine("  3. 🔄 Синхронизирай linkunifier.experimental.json <- linkunifier.original.json");
        Console.WriteLine("  0. 🔙 Назад");
        Console.Write("👉 Избор: ");

        string sub = (Console.ReadLine() ?? "").Trim();
        if (sub == "1")
        {
            SandboxModeManager.ToggleMode(ref paths, stats, ref cfg, ref rootTree, originalRootNotesDir);
            Console.WriteLine($"✅ Активен режим: {(cfg.ExperimentMode ? "EXPERIMENTAL" : "ORIGINAL")}");
        }
        else if (sub == "2")
        {
            Console.Write("👉 Ново име на папката (без интервали): ");
            string newName = (Console.ReadLine() ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(newName))
            {
                cfg.SandboxFolderName = newName;
                SandboxModeManager.SaveActiveConfig(paths.ProjectDir, cfg);
                Console.WriteLine($"✅ Запазено: {cfg.SandboxFolderName}");
            }
        }
        else if (sub == "3")
        {
            string sandboxRoot = Path.Combine(paths.ProjectDir, cfg.SandboxFolderName);
            string orig = Path.Combine(sandboxRoot, "Configs", "linkunifier.original.json");
            string exp = Path.Combine(sandboxRoot, "Configs", "linkunifier.experimental.json");
            if (File.Exists(orig))
            {
                File.Copy(orig, exp, overwrite: true);
                Console.WriteLine("✅ Experimental JSON е обновен от Original JSON.");
            }
            else
            {
                Console.WriteLine("⚠️ Няма запазен linkunifier.original.json.");
            }
        }
    }
}
