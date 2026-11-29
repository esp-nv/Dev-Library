using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace LinkUnifier;

internal sealed class SectionLinkItem
{
    public string Title { get; set; } = "";
    public string Link { get; set; } = "";
}

public static class SectionMapCrudManager
{
      public static void Run(string rootNotesDir, AuditStats stats, LinkUnifierConfig cfg)
    {
        while (true)
        {
            Console.WriteLine("\n" + new string('=', 85));
            Console.WriteLine("🧭 ОДИТ И CRUD НА 'СЪДЪРЖАНИЕ НА ТЕМАТА' И 'КАРТА НА ПОДМОДУЛИТЕ'");
            Console.WriteLine(new string('=', 85));
            Console.WriteLine("  1. 📊 Одит (проверка на налични, липсващи и умишлено пропуснати + таблица в reports/)");
            Console.WriteLine("  2. ✏️  (E) Създай / Редактирай / Допълни списъка вътре в секцията");
            Console.WriteLine("  3. 🗑️  (D) Изтрий изцяло секцията от файла (с преглед и потвърждение)");
            Console.WriteLine("  4. ⏭️  (S) Маркирай / отмаркирай файл като умишлено пропуснат в одита");
            Console.WriteLine("  0. 🔙 (N) Не пипай нищо / Изход към главното меню");
            Console.Write("👉 Избери действие (1, 2, 3, 4 или 0): ");

            string choice = (Console.ReadLine() ?? "").Trim().ToUpperInvariant();
            if (choice == "0" || choice == "N")
            {
                Console.WriteLine("👋 Изход от модула без промени.");
                return;
            }

            if (choice == "1")
            {
                SectionMapAuditService.RunAuditAndGenerateReport(rootNotesDir, cfg, stats);
                continue;
            }

            if (choice == "4" || choice == "S")
            {
                SectionMapAuditService.ToggleSkipInteractive(rootNotesDir, cfg, stats);
                continue;
            }

            if (choice == "2" || choice == "E" || choice == "3" || choice == "D")
            {
                Console.WriteLine("\nИзбери целева секция:");
                Console.WriteLine("  1. 🧭 ## 🧭 Съдържание на темата");
                Console.WriteLine("  2. 🗺️  ## N. Карта на Подмодулите");
                Console.WriteLine("  0. Изход (назад)");
                Console.Write("👉 Избор (1, 2 или 0): ");

                string secChoice = (Console.ReadLine() ?? "").Trim();
                if (secChoice != "1" && secChoice != "2") continue;
                bool isTocMode = secChoice == "1";

                string targetFile = SelectTargetMarkdownFile(rootNotesDir, cfg);
                if (string.IsNullOrEmpty(targetFile)) continue;

                if (choice == "3" || choice == "D")
                {
                    DeleteWholeSectionDirect(targetFile, rootNotesDir, isTocMode, stats, cfg);
                }
                else
                {
                    ProcessSingleFile(targetFile, rootNotesDir, isTocMode, stats, cfg);
                }
                continue;
            }

            Console.WriteLine("⚠️ Невалиден избор. Въведи 1, 2, 3, 4 или 0.");
        }
    }

    private static void DeleteWholeSectionDirect(string filePath, string rootNotesDir, bool isTocMode, AuditStats stats, LinkUnifierConfig cfg)
    {
        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        string relFile = Path.GetRelativePath(rootNotesDir, filePath).Replace('\\', '/');
        var originalLines = File.ReadAllLines(filePath, enc).ToList();

        var (headerIdx, items) = isTocMode
            ? TocSectionService.Extract(originalLines)
            : SubmoduleMapService.Extract(originalLines);

        if (headerIdx == -1)
        {
            Console.WriteLine($"ℹ️ Във файла {relFile} няма такава секция за изтриване.");
            return;
        }

        Console.WriteLine($"\n📋 Преглед на секцията за изтриване в {relFile}: {originalLines[headerIdx].Trim()}");
        PrintCurrentItems(items);
        Console.Write("⚠️ Потвърждаваш ли пълното изтриване на тази секция? (y = Да / n = Отказ): ");
        if ((Console.ReadLine() ?? "").Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
        {
            if (isTocMode) TocSectionService.RemoveSection(filePath, relFile, originalLines, headerIdx, enc, stats);
            else SubmoduleMapService.RemoveSection(filePath, relFile, originalLines, headerIdx, enc, stats);
        }
        else
        {
            Console.WriteLine("↩️ Изтриването е отменено. Файлът не е променян.");
        }
    }


    private static string SelectTargetMarkdownFile(string rootNotesDir, LinkUnifierConfig cfg)
    {
        Console.WriteLine("\n📂 Избор на целеви Markdown файл:");
        Console.WriteLine("  1. Въведи част от името или пътя на файла (напр. 01-02-00 или CSS-Box-Model)");
        Console.WriteLine("  2. Сканирай всички въвеждащи файлове (*-00-*.md)");
        Console.WriteLine("  0. Изход (назад)");
        Console.Write("👉 Избор: ");

        string choice = (Console.ReadLine() ?? "").Trim();
        if (choice == "0") return "";

        var excluded = new HashSet<string>(cfg.IgnoredFolders, StringComparer.OrdinalIgnoreCase);
        var allMd = Directory.GetFiles(rootNotesDir, "*.md", SearchOption.AllDirectories)
            .Where(f => !IsExcluded(f, rootNotesDir, excluded))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (choice == "2")
        {
            var intros = allMd.Where(f => Regex.IsMatch(Path.GetFileName(f), @"^\d{2}-\d{2}-00-.*\.md$", RegexOptions.IgnoreCase)).ToList();
            if (intros.Count == 0)
            {
                Console.WriteLine("ℹ️ Няма намерени *-00-*.md файлове.");
                return "";
            }
            for (int i = 0; i < intros.Count; i++)
                Console.WriteLine($"  {i + 1}. {Path.GetRelativePath(rootNotesDir, intros[i]).Replace('\\', '/')}");

            Console.Write($"👉 Избери номер (1-{intros.Count}) или 0 за изход: ");
            if (int.TryParse(Console.ReadLine(), out int idx) && idx >= 1 && idx <= intros.Count)
                return intros[idx - 1];
            return "";
        }

        Console.Write("🔎 Въведи текст за търсене на файл (или 0 за изход): ");
        string query = (Console.ReadLine() ?? "").Trim();
        if (query == "0" || string.IsNullOrWhiteSpace(query)) return "";

        var matches = allMd
            .Where(f => Path.GetRelativePath(rootNotesDir, f).Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0) { Console.WriteLine("⚠️ Няма намерени файлове по това търсене."); return ""; }
        if (matches.Count == 1) return matches[0];


        Console.WriteLine("\n📋 Намерени файлове:");
        for (int i = 0; i < matches.Count; i++)
            Console.WriteLine($"  {i + 1}. {Path.GetRelativePath(rootNotesDir, matches[i]).Replace('\\', '/')}");

        Console.Write($"👉 Избери номер (1-{matches.Count}) или 0 за изход: ");
        if (int.TryParse(Console.ReadLine(), out int pick) && pick >= 1 && pick <= matches.Count)
            return matches[pick - 1];

        return "";
    }

    private static void ProcessSingleFile(string filePath, string rootNotesDir, bool isTocMode, AuditStats stats, LinkUnifierConfig cfg)
    {
        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        string relFile = Path.GetRelativePath(rootNotesDir, filePath).Replace('\\', '/');
        var originalLines = File.ReadAllLines(filePath, enc).ToList();

        string sectionLabel = isTocMode ? "🧭 Съдържание на темата" : "🗺️ Карта на Подмодулите";
        var (headerIdx, items) = isTocMode
            ? TocSectionService.Extract(originalLines)
            : SubmoduleMapService.Extract(originalLines);

        Console.WriteLine("\n" + new string('-', 80));
        Console.WriteLine($"📄 Файл: {relFile}");

        if (headerIdx == -1)
        {
            Console.WriteLine($"ℹ️ Във файла НЯМА секция '{sectionLabel}'.");
            Console.Write("❓ Искаш ли да я създадем сега? (y = Да / n = Не, изход): ");
            if (!(Console.ReadLine() ?? "").Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("⏭️ Пропуснато по твой избор. Изход към менюто.");
                return;
            }
        }
                else
        {
            Console.WriteLine($"✅ Открита секция: {originalLines[headerIdx].Trim()} ({items.Count} елемента):");
            PrintCurrentItems(items);
            Console.WriteLine("\n  1. ✏️  Редактирай / допълни елементите в секцията");
            Console.WriteLine("  2. 🗑️  Изтрий ИЗЦЯЛО тази секция от файла");
            Console.WriteLine("  0. ⏭️  Не пипай нищо (изход към менюто)");
            Console.Write("👉 Избери (1, 2 или 0): ");

            string existingChoice = (Console.ReadLine() ?? "").Trim();
            if (existingChoice == "2")
            {
                Console.Write($"⚠️ Сигурна ли си, че искаш да изтриеш изцяло '{originalLines[headerIdx].Trim()}'? (y = Да / n = Отказ): ");
                if ((Console.ReadLine() ?? "").Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
                {
                    if (isTocMode) TocSectionService.RemoveSection(filePath, relFile, originalLines, headerIdx, enc, stats);
                    else SubmoduleMapService.RemoveSection(filePath, relFile, originalLines, headerIdx, enc, stats);
                }
                else
                {
                    Console.WriteLine("↩️ Изтриването е отменено. Файлът не е променян.");
                }
                return;
            }

            if (existingChoice != "1")
            {
                Console.WriteLine("⏭️ Запазено без промяна. Изход към менюто.");
                return;
            }
        }


        var workingItems = items.Select(x => new SectionLinkItem { Title = x.Title, Link = x.Link }).ToList();

        while (true)
        {
            Console.WriteLine("\n" + new string('=', 75));
            Console.WriteLine($"🛠️  РЕДАКЦИЯ НА '{sectionLabel}' в {relFile}");
            PrintCurrentItems(workingItems);
            Console.WriteLine("\n  1. ➕ Добави нови елементи от списък с предложения");
            Console.WriteLine("  2. 🗑️  Изтрий елемент по номер");
            Console.WriteLine("  3. ✏️  Редактирай име или линк/котва на елемент");
            Console.WriteLine("  4. 🔀 Сортирай / пренареди (стар номер -> нов номер)");
            Console.WriteLine("  0. ✅ Край на редакцията (преглед и потвърждение за запис)");
            Console.Write("👉 Избери действие (1, 2, 3, 4 или 0): ");

            string action = (Console.ReadLine() ?? "").Trim();

            if (action == "1")
            {
                if (isTocMode) TocSectionService.AddItemsInteractive(originalLines, workingItems);
                else SubmoduleMapService.AddItemsInteractive(filePath, rootNotesDir, cfg, workingItems);
            }
            else if (action == "2") DeleteItemInteractive(workingItems);
            else if (action == "3") EditItemInteractive(workingItems);
            else if (action == "4") SortItemsInteractive(workingItems);
            else if (action == "0")
            {
                Console.WriteLine("\n" + new string('*', 75));
                Console.WriteLine("📋 ФИНАЛЕН ПРЕГЛЕД НА СПИСЪКА ПРЕДИ ЗАПИС:");
                PrintCurrentItems(workingItems);
                Console.WriteLine("\n  1. 💾 Запази промените във файла");
                Console.WriteLine("  2. ❌ Отхвърли промените (върни стария списък и излез)");
                Console.WriteLine("  3. 🔙 Върни се назад към редактирането на списъка");
                Console.Write("👉 Избери (1, 2 или 3): ");

                string confirm = (Console.ReadLine() ?? "").Trim();
                if (confirm == "1")
                {
                    if (isTocMode) TocSectionService.Save(filePath, relFile, originalLines, headerIdx, workingItems, enc, stats);
                    else SubmoduleMapService.Save(filePath, relFile, originalLines, headerIdx, workingItems, enc, stats);
                    return;
                }
                if (confirm == "2")
                {
                    Console.WriteLine("↩️ Промените са отхвърлени. Оригиналният файл не е променян.");
                    return;
                }
            }
            else
            {
                Console.WriteLine("⚠️ Невалиден избор. Въведи 1, 2, 3, 4 или 0.");
            }
        }
    }

    private static void DeleteItemInteractive(List<SectionLinkItem> items)
    {
        if (items.Count == 0) { Console.WriteLine("ℹ️ Списъкът е празен."); return; }
        Console.Write($"🗑️ Въведи номер за изтриване (1-{items.Count}) или 0 за отказ: ");
        if (int.TryParse(Console.ReadLine(), out int idx) && idx >= 1 && idx <= items.Count)
        {
            var removed = items[idx - 1];
            items.RemoveAt(idx - 1);
            Console.WriteLine($"✅ Изтрит: [{removed.Title}]({removed.Link})");
        }
    }

       private static void EditItemInteractive(List<SectionLinkItem> items)
    {
        if (items.Count == 0) { Console.WriteLine("ℹ️ Списъкът е празен."); return; }
        Console.Write($"✏️ Въведи номер за редакция (1-{items.Count}) или 0 за отказ: ");
        if (!int.TryParse(Console.ReadLine(), out int idx) || idx < 1 || idx > items.Count) return;

        var item = items[idx - 1];
        Console.WriteLine($"Текущо: [{item.Title}]({item.Link})");
        Console.Write("Нов текст [Enter за без промяна]: ");
        string newTitle = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(newTitle)) item.Title = newTitle;

        Console.Write("Нов линк/котва [Enter за без промяна]: ");
        string newLink = (Console.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(newLink))
        {
            if (!items.Where((_, i) => i != idx - 1).Any(x => x.Link.Equals(newLink, StringComparison.OrdinalIgnoreCase)))
                item.Link = newLink;
            else
                Console.WriteLine("⚠️ Този линк вече съществува в списъка (забранени са повторенията).");
        }
        Console.WriteLine($"✅ Обновено: [{item.Title}]({item.Link})");
    }

    private static void SortItemsInteractive(List<SectionLinkItem> items)
    {
        if (items.Count < 2) { Console.WriteLine("ℹ️ Нужни са поне 2 елемента за пренареждане."); return; }

        while (true)
        {
            PrintCurrentItems(items);
            Console.Write($"🔀 Стар номер (1-{items.Count}) или 0 за край на подреждането: ");
            if (!int.TryParse(Console.ReadLine(), out int oldPos) || oldPos == 0) break;
            if (oldPos < 1 || oldPos > items.Count) { Console.WriteLine("⚠️ Невалиден номер."); continue; }

            Console.Write($"🎯 Нова позиция (1-{items.Count}): ");
            if (!int.TryParse(Console.ReadLine(), out int newPos) || newPos < 1 || newPos > items.Count)
            {
                Console.WriteLine("⚠️ Невалидна позиция.");
                continue;
            }

            var moved = items[oldPos - 1];
            items.RemoveAt(oldPos - 1);
            items.Insert(newPos - 1, moved);
            Console.WriteLine($"✅ Преместено '{moved.Title}' от позиция {oldPos} на {newPos}.");
        }
    }

    internal static void PrintCurrentItems(List<SectionLinkItem> items)
    {
        if (items.Count == 0)
        {
            Console.WriteLine("   (Списъкът в момента е празен)");
            return;
        }
        for (int i = 0; i < items.Count; i++)
            Console.WriteLine($"   {i + 1}. [{items[i].Title}]({items[i].Link})");
    }

    internal static bool IsExcluded(string fullPath, string rootDir, HashSet<string> excluded)
    {
        string rel = Path.GetRelativePath(rootDir, fullPath);
        var parts = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Any(p => excluded.Contains(p));
    }
}
