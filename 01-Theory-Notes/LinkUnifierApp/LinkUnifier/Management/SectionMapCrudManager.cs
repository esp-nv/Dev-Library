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
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        while (true)
        {
            writer.WriteLine("\n" + new string('=', 85));
            writer.WriteLine("🧭 ОДИТ И CRUD НА 'СЪДЪРЖАНИЕ НА ТЕМАТА' И 'КАРТА НА ПОДМОДУЛИТЕ'");
            writer.WriteLine(new string('=', 85));
            writer.WriteLine("  1. 📊 Одит (проверка на налични, липсващи и умишлено пропуснати + таблица в reports/)");
            writer.WriteLine("  2. ✏️  (E) Създай / Редактирай / Допълни списъка вътре в секцията");
            writer.WriteLine("  3. 🗑️  (D) Изтрий изцяло секцията от файла (с преглед и потвърждение)");
            writer.WriteLine("  4. ⏭️  (S) Маркирай / отмаркирай файл като умишлено пропуснат в одита");
            writer.WriteLine("  0. 🔙 (N) Не пипай нищо / Изход към главното меню");
            writer.Write("👉 Избери действие (1, 2, 3, 4 или 0): ");

            string choice = (reader.ReadLine() ?? "").Trim().ToUpperInvariant();
            if (choice == "0" || choice == "N")
            {
                writer.WriteLine("👋 Изход от модула без промени.");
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
                writer.WriteLine("\nИзбери целева секция:");
                writer.WriteLine("  1. 🧭 ## 🧭 Съдържание на темата");
                writer.WriteLine("  2. 🗺️  ## N. Карта на Подмодулите");
                writer.WriteLine("  0. Изход (назад)");
                writer.Write("👉 Избор (1, 2 или 0): ");

                string secChoice = (reader.ReadLine() ?? "").Trim();
                if (secChoice != "1" && secChoice != "2") continue;
                bool isTocMode = secChoice == "1";

                string targetFile = SelectTargetMarkdownFile(rootNotesDir, cfg, reader, writer);
                if (string.IsNullOrEmpty(targetFile)) continue;

                if (choice == "3" || choice == "D")
                {
                    DeleteWholeSectionDirect(targetFile, rootNotesDir, isTocMode, stats, cfg, reader, writer);
                }
                else
                {
                    ProcessSingleFile(targetFile, rootNotesDir, isTocMode, stats, cfg, reader, writer);
                }
                continue;
            }

            writer.WriteLine("⚠️ Невалиден избор. Въведи 1, 2, 3, 4 или 0.");
        }
    }

    private static void DeleteWholeSectionDirect(
        string filePath,
        string rootNotesDir,
        bool isTocMode,
        AuditStats stats,
        LinkUnifierConfig cfg,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        string relFile = Path.GetRelativePath(rootNotesDir, filePath).Replace('\\', '/');
        var originalLines = File.ReadAllLines(filePath, enc).ToList();

        var (headerIdx, items) = isTocMode
            ? TocSectionService.Extract(originalLines)
            : SubmoduleMapService.Extract(originalLines);

        if (headerIdx == -1)
        {
            writer.WriteLine($"ℹ️ Във файла {relFile} няма такава секция за изтриване.");
            return;
        }

        writer.WriteLine($"\n📋 Преглед на секцията за изтриване в {relFile}: {originalLines[headerIdx].Trim()}");
        PrintCurrentItems(items, writer);
        writer.Write("⚠️ Потвърждаваш ли пълното изтриване на тази секция? (y = Да / n = Отказ): ");
        if ((reader.ReadLine() ?? "").Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
        {
            if (isTocMode) TocSectionService.RemoveSection(filePath, relFile, originalLines, headerIdx, enc, stats);
            else SubmoduleMapService.RemoveSection(filePath, relFile, originalLines, headerIdx, enc, stats);
        }
        else
        {
            writer.WriteLine("↩️ Изтриването е отменено. Файлът не е променян.");
        }
    }

    private static string SelectTargetMarkdownFile(
        string rootNotesDir,
        LinkUnifierConfig cfg,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        writer.WriteLine("\n📂 Избор на целеви Markdown файл:");
        writer.WriteLine("  1. Въведи част от името или пътя на файла (напр. 01-02-00 или CSS-Box-Model)");
        writer.WriteLine("  2. Сканирай всички въвеждащи файлове (*-00-*.md)");
        writer.WriteLine("  0. Изход (назад)");
        writer.Write("👉 Избор: ");

        string choice = (reader.ReadLine() ?? "").Trim();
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
                writer.WriteLine("ℹ️ Няма намерени *-00-*.md файлове.");
                return "";
            }
            for (int i = 0; i < intros.Count; i++)
                writer.WriteLine($"  {i + 1}. {Path.GetRelativePath(rootNotesDir, intros[i]).Replace('\\', '/')}");

            writer.Write($"👉 Избери номер (1-{intros.Count}) или 0 за изход: ");
            if (int.TryParse(reader.ReadLine(), out int idx) && idx >= 1 && idx <= intros.Count)
                return intros[idx - 1];
            return "";
        }

        writer.Write("🔎 Въведи текст за търсене на файл (или 0 за изход): ");
        string query = (reader.ReadLine() ?? "").Trim();
        if (query == "0" || string.IsNullOrWhiteSpace(query)) return "";

        var matches = allMd
            .Where(f => Path.GetRelativePath(rootNotesDir, f).Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0) { writer.WriteLine("⚠️ Няма намерени файлове по това търсене."); return ""; }
        if (matches.Count == 1) return matches[0];

        writer.WriteLine("\n📋 Намерени файлове:");
        for (int i = 0; i < matches.Count; i++)
            writer.WriteLine($"  {i + 1}. {Path.GetRelativePath(rootNotesDir, matches[i]).Replace('\\', '/')}");

        writer.Write($"👉 Избери номер (1-{matches.Count}) или 0 за изход: ");
        if (int.TryParse(reader.ReadLine(), out int pick) && pick >= 1 && pick <= matches.Count)
            return matches[pick - 1];

        return "";
    }

    private static void ProcessSingleFile(
        string filePath,
        string rootNotesDir,
        bool isTocMode,
        AuditStats stats,
        LinkUnifierConfig cfg,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        string relFile = Path.GetRelativePath(rootNotesDir, filePath).Replace('\\', '/');
        var originalLines = File.ReadAllLines(filePath, enc).ToList();

        string sectionLabel = isTocMode ? "🧭 Съдържание на темата" : "🗺️ Карта на Подмодулите";
        var (headerIdx, items) = isTocMode
            ? TocSectionService.Extract(originalLines)
            : SubmoduleMapService.Extract(originalLines);

        writer.WriteLine("\n" + new string('-', 80));
        writer.WriteLine($"📄 Файл: {relFile}");

        if (headerIdx == -1)
        {
            writer.WriteLine($"ℹ️ Във файла НЯМА секция '{sectionLabel}'.");
            writer.Write("❓ Искаш ли да я създадем сега? (y = Да / n = Не, изход): ");
            if (!(reader.ReadLine() ?? "").Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
            {
                writer.WriteLine("⏭️ Пропуснато по твой избор. Изход към менюто.");
                return;
            }
        }
        else
        {
            writer.WriteLine($"✅ Открита секция: {originalLines[headerIdx].Trim()} ({items.Count} елемента):");
            PrintCurrentItems(items, writer);
            writer.WriteLine("\n  1. ✏️  Редактирай / допълни елементите в секцията");
            writer.WriteLine("  2. 🗑️  Изтрий ИЗЦЯЛО тази секция от файла");
            writer.WriteLine("  0. ⏭️  Не пипай нищо (изход към менюто)");
            writer.Write("👉 Избери (1, 2 или 0): ");

            string existingChoice = (reader.ReadLine() ?? "").Trim();
            if (existingChoice == "2")
            {
                writer.Write($"⚠️ Сигурна ли си, че искаш да изтриеш изцяло '{originalLines[headerIdx].Trim()}'? (y = Да / n = Отказ): ");
                if ((reader.ReadLine() ?? "").Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
                {
                    if (isTocMode) TocSectionService.RemoveSection(filePath, relFile, originalLines, headerIdx, enc, stats);
                    else SubmoduleMapService.RemoveSection(filePath, relFile, originalLines, headerIdx, enc, stats);
                }
                else
                {
                    writer.WriteLine("↩️ Изтриването е отменено. Файлът не е променян.");
                }
                return;
            }

            if (existingChoice != "1")
            {
                writer.WriteLine("⏭️ Запазено без промяна. Изход към менюто.");
                return;
            }
        }

        var workingItems = items.Select(x => new SectionLinkItem { Title = x.Title, Link = x.Link }).ToList();

        while (true)
        {
            writer.WriteLine("\n" + new string('=', 75));
            writer.WriteLine($"🛠️  РЕДАКЦИЯ НА '{sectionLabel}' в {relFile}");
            PrintCurrentItems(workingItems, writer);
            writer.WriteLine("\n  1. ➕ Добави нови елементи от списък с предложения");
            writer.WriteLine("  2. 🗑️  Изтрий елемент по номер");
            writer.WriteLine("  3. ✏️  Редактирай име или линк/котва на елемент");
            writer.WriteLine("  4. 🔀 Сортирай / пренареди (стар номер -> нов номер)");
            writer.WriteLine("  0. ✅ Край на редакцията (преглед и потвърждение за запис)");
            writer.Write("👉 Избери действие (1, 2, 3, 4 или 0): ");

            string action = (reader.ReadLine() ?? "").Trim();

            if (action == "1")
            {
                if (isTocMode) TocSectionService.AddItemsInteractive(originalLines, workingItems);
                else SubmoduleMapService.AddItemsInteractive(filePath, rootNotesDir, cfg, workingItems);
            }
            else if (action == "2") DeleteItemInteractive(workingItems, reader, writer);
            else if (action == "3") EditItemInteractive(workingItems, reader, writer);
            else if (action == "4") SortItemsInteractive(workingItems, reader, writer);
            else if (action == "0")
            {
                writer.WriteLine("\n" + new string('*', 75));
                writer.WriteLine("📋 ФИНАЛЕН ПРЕГЛЕД НА СПИСЪКА ПРЕДИ ЗАПИС:");
                PrintCurrentItems(workingItems, writer);
                writer.WriteLine("\n  1. 💾 Запази промените във файла");
                writer.WriteLine("  2. ❌ Отхвърли промените (върни стария списък и излез)");
                writer.WriteLine("  3. 🔙 Върни се назад към редактирането на списъка");
                writer.Write("👉 Избери (1, 2 или 3): ");

                string confirm = (reader.ReadLine() ?? "").Trim();
                if (confirm == "1")
                {
                    if (isTocMode) TocSectionService.Save(filePath, relFile, originalLines, headerIdx, workingItems, enc, stats);
                    else SubmoduleMapService.Save(filePath, relFile, originalLines, headerIdx, workingItems, enc, stats);
                    return;
                }
                if (confirm == "2")
                {
                    writer.WriteLine("↩️ Промените са отхвърлени. Оригиналният файл не е променян.");
                    return;
                }
            }
            else
            {
                writer.WriteLine("⚠️ Невалиден избор. Въведи 1, 2, 3, 4 или 0.");
            }
        }
    }

    private static void DeleteItemInteractive(List<SectionLinkItem> items, ConsoleReader reader, ConsoleWriter writer)
    {
        if (items.Count == 0) { writer.WriteLine("ℹ️ Списъкът е празен."); return; }
        writer.Write($"🗑️ Въведи номер за изтриване (1-{items.Count}) или 0 за отказ: ");
        if (int.TryParse(reader.ReadLine(), out int idx) && idx >= 1 && idx <= items.Count)
        {
            var removed = items[idx - 1];
            items.RemoveAt(idx - 1);
            writer.WriteLine($"✅ Изтрит: [{removed.Title}]({removed.Link})");
        }
    }

    private static void EditItemInteractive(List<SectionLinkItem> items, ConsoleReader reader, ConsoleWriter writer)
    {
        if (items.Count == 0) { writer.WriteLine("ℹ️ Списъкът е празен."); return; }
        writer.Write($"✏️ Въведи номер за редакция (1-{items.Count}) или 0 за отказ: ");
        if (!int.TryParse(reader.ReadLine(), out int idx) || idx < 1 || idx > items.Count) return;

        var item = items[idx - 1];
        writer.WriteLine($"Текущо: [{item.Title}]({item.Link})");
        writer.Write("Нов текст [Enter за без промяна]: ");
        string newTitle = (reader.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(newTitle)) item.Title = newTitle;

        writer.Write("Нов линк/котва [Enter за без промяна]: ");
        string newLink = (reader.ReadLine() ?? "").Trim();
        if (!string.IsNullOrEmpty(newLink))
        {
            if (!items.Where((_, i) => i != idx - 1).Any(x => x.Link.Equals(newLink, StringComparison.OrdinalIgnoreCase)))
                item.Link = newLink;
            else
                writer.WriteLine("⚠️ Този линк вече съществува в списъка (забранени са повторенията).");
        }
        writer.WriteLine($"✅ Обновено: [{item.Title}]({item.Link})");
    }

    private static void SortItemsInteractive(List<SectionLinkItem> items, ConsoleReader reader, ConsoleWriter writer)
    {
        if (items.Count < 2) { writer.WriteLine("ℹ️ Нужни са поне 2 елемента за пренареждане."); return; }

        while (true)
        {
            PrintCurrentItems(items, writer);
            writer.Write($"🔀 Стар номер (1-{items.Count}) или 0 за край на подреждането: ");
            if (!int.TryParse(reader.ReadLine(), out int oldPos) || oldPos == 0) break;
            if (oldPos < 1 || oldPos > items.Count) { writer.WriteLine("⚠️ Невалиден номер."); continue; }

            writer.Write($"🎯 Нова позиция (1-{items.Count}): ");
            if (!int.TryParse(reader.ReadLine(), out int newPos) || newPos < 1 || newPos > items.Count)
            {
                writer.WriteLine("⚠️ Невалидна позиция.");
                continue;
            }

            var moved = items[oldPos - 1];
            items.RemoveAt(oldPos - 1);
            items.Insert(newPos - 1, moved);
            writer.WriteLine($"✅ Преместено '{moved.Title}' от позиция {oldPos} на {newPos}.");
        }
    }

    internal static void PrintCurrentItems(List<SectionLinkItem> items, ConsoleWriter? writer = null)
    {
        writer ??= new ConsoleWriter();
        if (items.Count == 0)
        {
            writer.WriteLine("   (Списъкът в момента е празен)");
            return;
        }
        for (int i = 0; i < items.Count; i++)
            writer.WriteLine($"   {i + 1}. [{items[i].Title}]({items[i].Link})");
    }

    internal static bool IsExcluded(string fullPath, string rootDir, HashSet<string> excluded)
    {
        string rel = Path.GetRelativePath(rootDir, fullPath);
        var parts = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Any(p => excluded.Contains(p));
    }
}
