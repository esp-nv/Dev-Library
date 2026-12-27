using System.Text;
using System.Text.RegularExpressions;

namespace LinkUnifier;

internal static class SubmoduleMapService
{
    public static (int headerIdx, List<SectionLinkItem> items) Extract(List<string> lines)
    {
        int headerIdx = lines.FindIndex(l => Regex.IsMatch(l.Trim(), @"^##\s+(\d+\.\s*)?Карта на Подмодулите", RegexOptions.IgnoreCase));
        var items = new List<SectionLinkItem>();
        if (headerIdx == -1) return (-1, items);

        for (int i = headerIdx + 1; i < lines.Count; i++)
        {
            string t = lines[i].Trim();
            if (t.StartsWith("## ") || t == "---") break;
            var m = Regex.Match(t, @"^[\*\-]\s+\[([^\]]+)\]\(([^)]+)\)");
            if (m.Success)
                items.Add(new SectionLinkItem { Title = m.Groups[1].Value, Link = m.Groups[2].Value });
        }
        return (headerIdx, items);
    }

    public static void AddItemsInteractive(string currentFilePath, string rootNotesDir, LinkUnifierConfig cfg, List<SectionLinkItem> workingItems)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();
        var existingLinks = new HashSet<string>(workingItems.Select(x => x.Link), StringComparer.OrdinalIgnoreCase);
        var excluded = new HashSet<string>(cfg.IgnoredFolders, StringComparer.OrdinalIgnoreCase);
        string currentDir = Path.GetDirectoryName(currentFilePath)!;

        while (true)
        {
            writer.WriteLine("\n📂 Избери обхват за търсене на файлове за Карта на Подмодулите:");
            writer.WriteLine("  31. Същата директория (текущата папка)");
            writer.WriteLine("  32. Поддиректория вътре в текущата папка (./подпапка/...)");
            writer.WriteLine("  33. 1 директория назад (../)");
            writer.WriteLine("  34. 2 директории назад (../../)");
            writer.WriteLine("  35. 3 директории назад (../../../)");
            writer.WriteLine("   0. Край с добавянето (назад)");
            writer.Write("👉 Въведи код (31, 32, 33, 34, 35 или 0): ");

            string scope = (reader.ReadLine() ?? "").Trim();
            if (scope == "0") break;

            string searchDir = currentDir;
            SearchOption searchOption = SearchOption.TopDirectoryOnly;

            if (scope == "31")
            {
                searchDir = currentDir;
                searchOption = SearchOption.TopDirectoryOnly;
            }
            else if (scope == "32")
            {
                searchDir = currentDir;
                searchOption = SearchOption.AllDirectories;
            }
            else if (scope.Length == 2 && scope[0] == '3' && char.IsDigit(scope[1]) && scope[1] >= '3')
            {
                int stepsUp = (scope[1] - '0') - 2;
                DirectoryInfo? di = new DirectoryInfo(currentDir);
                for (int s = 0; s < stepsUp && di.Parent != null; s++)
                    di = di.Parent;

                searchDir = di.FullName;
                searchOption = SearchOption.AllDirectories;
            }
            else
            {
                writer.WriteLine("⚠️ Невалиден код. Използвай 31, 32, 33, 34, 35 или 0.");
                continue;
            }

            if (!Directory.Exists(searchDir))
            {
                writer.WriteLine("⚠️ Директорията не съществува.");
                continue;
            }

            var available = Directory.GetFiles(searchDir, "*.md", searchOption)
                .Where(f => !SectionMapCrudManager.IsExcluded(f, rootNotesDir, excluded))
                .Where(f => !f.Equals(currentFilePath, StringComparison.OrdinalIgnoreCase))
                .Where(f => scope != "32" || !Path.GetDirectoryName(f)!.Equals(currentDir, StringComparison.OrdinalIgnoreCase))
                .Select(f =>
                {
                    string relLink = Path.GetRelativePath(currentDir, f).Replace('\\', '/');
                    string defaultTitle = Path.GetFileNameWithoutExtension(f);
                    if (defaultTitle.Equals("README", StringComparison.OrdinalIgnoreCase))
                        defaultTitle = Path.GetFileName(Path.GetDirectoryName(f)!) + " (Хъб)";
                    return new SectionLinkItem { Title = defaultTitle, Link = relLink };
                })
                .Where(item => !existingLinks.Contains(item.Link))
                .OrderBy(item => item.Link, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (available.Count == 0)
            {
                writer.WriteLine("ℹ️ Няма нови недобавени файлове в избрания обхват.");
                continue;
            }

            while (available.Count > 0)
            {
                writer.WriteLine($"\n📄 Налични файлове (обхват {scope}):");
                for (int i = 0; i < available.Count; i++)
                    writer.WriteLine($"  {i + 1}. {available[i].Link}");
                writer.WriteLine("  A. Добави ВСИЧКИ от този списък");
                writer.WriteLine("  0. Назад към избор на директория (31/32/33...)");
                writer.Write($"👉 Избери номер (1-{available.Count}), A или 0: ");

                string pickInput = (reader.ReadLine() ?? "").Trim();
                if (pickInput == "0") break;

                if (pickInput.Equals("a", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var item in available)
                    {
                        if (existingLinks.Add(item.Link))
                            workingItems.Add(item);
                    }
                    writer.WriteLine($"✅ Добавени всички ({available.Count}) файла.");
                    available.Clear();
                    break;
                }

                if (int.TryParse(pickInput, out int idx) && idx >= 1 && idx <= available.Count)
                {
                    var picked = available[idx - 1];
                    writer.Write($"✏️ Име на връзката в списъка [Enter за '{picked.Title}']: ");
                    string customName = (reader.ReadLine() ?? "").Trim();
                    if (!string.IsNullOrEmpty(customName))
                        picked.Title = customName;

                    if (existingLinks.Add(picked.Link))
                        workingItems.Add(picked);

                    available.RemoveAt(idx - 1);
                    writer.WriteLine($"✅ Добавено: [{picked.Title}]({picked.Link}) — остават {available.Count} в списъка.");
                }
                else
                {
                    writer.WriteLine("⚠️ Невалиден избор.");
                }
            }
        }
    }

    public static void Save(
        string filePath,
        string relFile,
        List<string> originalLines,
        int headerIdx,
        List<SectionLinkItem> items,
        Encoding enc,
        AuditStats stats)
    {
        var writer = new ConsoleWriter();
        var lines = new List<string>(originalLines);
        var bullets = items.Select(x => $"* [{x.Title}]({x.Link})").ToList();

        if (headerIdx >= 0)
        {
            int endIdx = headerIdx + 1;
            while (endIdx < lines.Count && !lines[endIdx].Trim().StartsWith("## ") && lines[endIdx].Trim() != "---")
                endIdx++;

            lines.RemoveRange(headerIdx + 1, endIdx - (headerIdx + 1));
            var replacement = new List<string> { "" };
            replacement.AddRange(bullets);
            replacement.Add("");
            lines.InsertRange(headerIdx + 1, replacement);
        }
        else
        {
            int maxChapter = 0;
            foreach (var l in lines)
            {
                var m = Regex.Match(l.Trim(), @"^##\s+(\d+)\.");
                if (m.Success && int.TryParse(m.Groups[1].Value, out int num) && num > maxChapter)
                    maxChapter = num;
            }
            int nextNum = maxChapter + 1;
            string headingText = $"{nextNum}. Карта на Подмодулите";
            string anchor = "#" + AnchorHelper.ToGitHubSlug(headingText);

            int tocIdx = lines.FindIndex(l => Regex.IsMatch(l.Trim(), @"^##\s+.*Съдържание", RegexOptions.IgnoreCase));
            if (tocIdx >= 0)
            {
                int tocEnd = tocIdx + 1;
                while (tocEnd < lines.Count && (string.IsNullOrWhiteSpace(lines[tocEnd]) || lines[tocEnd].TrimStart().StartsWith("*") || lines[tocEnd].TrimStart().StartsWith("-")))
                    tocEnd++;
                lines.Insert(tocEnd, $"* [{headingText}]({anchor})");
            }

            int footerIdx = -1;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                if (lines[i].Trim() == "---" && i >= lines.Count - 8)
                {
                    footerIdx = i;
                    break;
                }
            }

            var block = new List<string> { "", "---", "", $"## {headingText}", "" };
            block.AddRange(bullets);
            block.Add("");

            if (footerIdx >= 0)
                lines.InsertRange(footerIdx, block);
            else
                lines.AddRange(block);
        }

        File.WriteAllLines(filePath, lines, enc);
        stats.CrudLog.Add($"🗺️ Обновено 'Карта на Подмодулите' ({items.Count} елемента) в {relFile}");
        writer.WriteLine($"💾 Промените в 'Карта на Подмодулите' са записани успешно в {relFile}!");
    }

    public static void RemoveSection(string filePath, string relFile, List<string> originalLines, int headerIdx, Encoding enc, AuditStats stats)
    {
        if (headerIdx < 0) return;
        var writer = new ConsoleWriter();
        var lines = new List<string>(originalLines);

        string removedTitle = lines[headerIdx].Trim().TrimStart('#').Trim();
        string removedAnchor = "#" + AnchorHelper.ToGitHubSlug(removedTitle);

        int endIdx = headerIdx + 1;
        while (endIdx < lines.Count && !lines[endIdx].Trim().StartsWith("## ") && lines[endIdx].Trim() != "---")
            endIdx++;

        int startIdx = headerIdx;
        while (startIdx > 0 && string.IsNullOrWhiteSpace(lines[startIdx - 1]))
            startIdx--;

        // Ако точно преди секцията има разделител '---' (който не е на горния Navbar), махаме и него
        if (startIdx > 4 && lines[startIdx - 1].Trim() == "---")
        {
            startIdx--;
            while (startIdx > 0 && string.IsNullOrWhiteSpace(lines[startIdx - 1]))
                startIdx--;
        }

        lines.RemoveRange(startIdx, endIdx - startIdx);

        // Почистваме и линка към изтритата глава от Съдържанието горе, ако го има
        lines.RemoveAll(l => l.Contains($"({removedAnchor})", StringComparison.OrdinalIgnoreCase));

        File.WriteAllLines(filePath, lines, enc);
        stats.CrudLog.Add($"🗑️ Изтрита секция '{removedTitle}' от {relFile}");
        writer.WriteLine($"🗑️ Секцията '{removedTitle}' (и връзката към нея в Съдържанието) беше изтрита от {relFile}!");
    }
}

