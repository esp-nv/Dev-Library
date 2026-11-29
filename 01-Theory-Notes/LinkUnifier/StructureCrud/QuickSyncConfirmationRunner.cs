using System;
using System.IO;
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
        string configPath = Path.Combine(paths.ProjectDir, "linkunifier.config.json");

        while (true)
        {
            PrintCurrentParameters(cfg, configPath, paths.RootNotesDir);

            Console.WriteLine("⚠️  ВНИМАНИЕ: Тази операция е масова и ще обнови Navbar, Footer и README.md в ЦЯЛАТА библиотека!");
            Console.WriteLine("    Промените върху файловете са директни (използвай Git за връщане при нужда).");
            Console.Write("👉 Продължи? [Y = Да, стартирай | P = Промени параметрите (JSON) | N = Не / Отказ]: ");

            string ans = (Console.ReadLine() ?? "").Trim().ToUpperInvariant();
            if (ans == "N" || ans == "0" || string.IsNullOrEmpty(ans))
            {
                Console.WriteLine("↩️  Авто-синхронизацията е отменена.");
                return;
            }

            if (ans == "P")
            {
                EditAndSaveConfig(cfg, configPath);
                continue;
            }

            if (ans == "Y")
            {
                var tree = TreeScanner.BuildAndSaveTree(paths.RootNotesDir, paths.JsonMapPath, paths.MdMapPath, cfg);
                NavigationSyncer.SyncAll(tree, paths.RootNotesDir, stats);
                MenuDispatcher.SaveAll(paths, stats, cfg);
                Console.WriteLine("✅ Бързата авто-синхронизация завърши успешно и отчетите са обновени!");
                return;
            }

            Console.WriteLine("⚠️ Невалиден избор. Въведи Y, P или N.");
        }
    }

    private static void PrintCurrentParameters(LinkUnifierConfig cfg, string configPath, string rootNotesDir)
    {
        bool hasJson = File.Exists(configPath);
        Console.WriteLine();
        Console.WriteLine("=====================================================================================");
        Console.WriteLine($"⚙️  АКТИВНИ ПАРАМЕТРИ ЗА АВТО-СИНХРОНИЗАЦИЯ ({(hasJson ? "от linkunifier.config.json" : "по подразбиране")})");
        Console.WriteLine("=====================================================================================");
        Console.WriteLine($"  • Целева директория:       {rootNotesDir}");
        Console.WriteLine($"  • Кодиране на файловете:   {cfg.FileEncoding}");
        Console.WriteLine($"  • Copyright © подпис:      {cfg.CopyrightText}");
        Console.WriteLine($"  • Маркер 'в разработка':   {cfg.InProgressMarker}");
        Console.WriteLine($"  • Секция допълн. файлове:  {cfg.AdditionalFilesSectionHeader}");
        Console.WriteLine($"  • Праг за здраве домейн:   {cfg.HealthyDomainThreshold:F0}%");
        Console.WriteLine($"  • Игнорирани папки:        {string.Join(", ", cfg.IgnoredFolders)}");
        Console.WriteLine($"  • Конфигурационен файл:    {configPath}");
        Console.WriteLine("=====================================================================================");
    }

    private static void EditAndSaveConfig(LinkUnifierConfig cfg, string configPath)
    {
        Console.WriteLine("\n🛠️  РЕДАКЦИЯ НА ПАРАМЕТРИ (натисни Enter за запазване на текущата стойност):");

        Console.Write($"  1. Copyright © текст [{cfg.CopyrightText}]: ");
        string copy = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(copy)) cfg.CopyrightText = copy;

        Console.Write($"  2. Маркер 'в разработка' [{cfg.InProgressMarker}]: ");
        string marker = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(marker)) cfg.InProgressMarker = marker;

        Console.Write($"  3. Секция допълн. файлове [{cfg.AdditionalFilesSectionHeader}]: ");
        string header = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(header)) cfg.AdditionalFilesSectionHeader = header;

        Console.Write($"  4. Кодиране (utf-8 / utf-8-bom) [{cfg.FileEncoding}]: ");
        string encStr = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(encStr)) cfg.FileEncoding = encStr;

        var json = JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(configPath, json, new UTF8Encoding(false));
        Console.WriteLine($"💾 Параметрите са запазени в {configPath}");
    }
}
