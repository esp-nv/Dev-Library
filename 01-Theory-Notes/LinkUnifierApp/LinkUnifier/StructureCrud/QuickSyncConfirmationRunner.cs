using System.Text;
using System.Text.Json;

namespace LinkUnifier;

public static class QuickSyncConfirmationRunner
{
    public static void RunWithPreviewAndConfirm(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        FolderNode? rootTree,
        Encoding enc)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();
        string configPath = Path.Combine(paths.ProjectDir, "linkunifier.config.json");

        while (true)
        {
            PrintCurrentParameters(cfg, configPath, paths.RootNotesDir, writer);

            writer.WriteLine("⚠️  ВНИМАНИЕ: Тази операция е масова и ще обнови Navbar, Footer и README.md в ЦЯЛАТА библиотека!");
            writer.WriteLine("    Промените върху файловете са директни (използвай Git за връщане при нужда).");
            writer.Write("👉 Продължи? [Y = Да, стартирай | P = Промени параметрите (JSON) | N = Не / Отказ]: ");

            string ans = (reader.ReadLine() ?? "").Trim().ToUpperInvariant();
            if (ans == "N" || ans == "0" || string.IsNullOrEmpty(ans))
            {
                writer.WriteLine("↩️  Авто-синхронизацията е отменена.");
                return;
            }

            if (ans == "P")
            {
                EditAndSaveConfig(cfg, configPath, reader, writer);
                continue;
            }

            if (ans == "Y")
            {
                var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
                NavigationSyncer.SyncAll(tree, paths.RootNotesDir, stats);
                MenuDispatcher.SaveAll(paths, stats, cfg);
                writer.WriteLine("✅ Бързата авто-синхронизация завърши успешно и отчетите са обновени!");
                return;
            }

            writer.WriteLine("⚠️ Невалиден избор. Въведи Y, P или N.");
        }
    }

    private static void PrintCurrentParameters(LinkUnifierConfig cfg, string configPath, string rootNotesDir, ConsoleWriter writer)
    {
        bool hasJson = File.Exists(configPath);
        writer.WriteLine();
        writer.WriteLine("=====================================================================================");
        writer.WriteLine($"⚙️  АКТИВНИ ПАРАМЕТРИ ЗА АВТО-СИНХРОНИЗАЦИЯ ({(hasJson ? "от linkunifier.config.json" : "по подразбиране")})");
        writer.WriteLine("=====================================================================================");
        writer.WriteLine($"  • Целева директория:       {rootNotesDir}");
        writer.WriteLine($"  • Кодиране на файловете:   {cfg.FileEncoding}");
        writer.WriteLine($"  • Copyright © подпис:      {cfg.CopyrightText}");
        writer.WriteLine($"  • Маркер 'в разработка':   {cfg.InProgressMarker}");
        writer.WriteLine($"  • Секция допълн. файлове:  {cfg.AdditionalFilesSectionHeader}");
        writer.WriteLine($"  • Праг за здраве домейн:   {cfg.HealthyDomainThreshold:F0}%");
        writer.WriteLine($"  • Игнорирани папки:        {string.Join(", ", cfg.IgnoredFolders)}");
        writer.WriteLine($"  • Конфигурационен файл:    {configPath}");
        writer.WriteLine("=====================================================================================");
    }

    private static void EditAndSaveConfig(LinkUnifierConfig cfg, string configPath, ConsoleReader reader, ConsoleWriter writer)
    {
        writer.WriteLine("\n🛠️  РЕДАКЦИЯ НА ПАРАМЕТРИ (натисни Enter за запазване на текущата стойност):");

        writer.Write($"  1. Copyright © текст [{cfg.CopyrightText}]: ");
        string copy = (reader.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(copy)) cfg.CopyrightText = copy;

        writer.Write($"  2. Маркер 'в разработка' [{cfg.InProgressMarker}]: ");
        string marker = (reader.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(marker)) cfg.InProgressMarker = marker;

        writer.Write($"  3. Секция допълн. файлове [{cfg.AdditionalFilesSectionHeader}]: ");
        string header = (reader.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(header)) cfg.AdditionalFilesSectionHeader = header;

        writer.Write($"  4. Кодиране (utf-8 / utf-8-bom) [{cfg.FileEncoding}]: ");
        string encStr = (reader.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(encStr)) cfg.FileEncoding = encStr;

        var json = JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(configPath, json, new UTF8Encoding(false));
        writer.WriteLine($"💾 Параметрите са запазени в {configPath}");
    }
}
