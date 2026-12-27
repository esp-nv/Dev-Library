using System.Text;
using System.Text.RegularExpressions;

namespace LinkUnifier;

internal static class TocSectionService
{
    public static (int headerIdx, List<SectionLinkItem> items) Extract(List<string> lines)
    {
        int headerIdx = lines.FindIndex(l => Regex.IsMatch(l.Trim(), @"^##\s+.*Съдържание", RegexOptions.IgnoreCase));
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

    public static void AddItemsInteractive(List<string> lines, List<SectionLinkItem> workingItems)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();
        var existingLinks = new HashSet<string>(workingItems.Select(x => x.Link), StringComparer.OrdinalIgnoreCase);
        var available = new List<SectionLinkItem>();
        bool inCode = false;

        foreach (var line in lines)
        {
            string t = line.Trim();
            if (t.StartsWith("```")) { inCode = !inCode; continue; }
            if (inCode) continue;

            var m = Regex.Match(t, @"^(#{2,4})\s+(.+)$");
            if (m.Success)
            {
                string title = m.Groups[2].Value.Trim();
                if (Regex.IsMatch(title, @"Съдържание", RegexOptions.IgnoreCase))
                    continue;

                string anchor = "#" + AnchorHelper.ToGitHubSlug(title);
                if (!existingLinks.Contains(anchor) && !available.Any(a => a.Link.Equals(anchor, StringComparison.OrdinalIgnoreCase)))
                    available.Add(new SectionLinkItem { Title = title, Link = anchor });
            }
        }

        if (available.Count == 0)
        {
            writer.WriteLine("ℹ️ Всички налични заглавия във файла вече са добавени в Съдържанието.");
            return;
        }

        while (available.Count > 0)
        {
            writer.WriteLine("\n📌 Налични заглавия / котви във файла (недобавени):");
            for (int i = 0; i < available.Count; i++)
                writer.WriteLine($"  {i + 1}. {available[i].Title}  ({available[i].Link})");
            writer.WriteLine("  A. Добави ВСИЧКИ");
            writer.WriteLine("  0. Край с добавянето (назад)");
            writer.Write($"👉 Избери номер (1-{available.Count}), A или 0: ");

            string input = (reader.ReadLine() ?? "").Trim();
            if (input == "0") break;

            if (input.Equals("a", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var item in available)
                {
                    if (existingLinks.Add(item.Link))
                        workingItems.Add(item);
                }
                writer.WriteLine($"✅ Добавени всички ({available.Count}) котви.");
                available.Clear();
                break;
            }

            if (int.TryParse(input, out int idx) && idx >= 1 && idx <= available.Count)
            {
                var picked = available[idx - 1];
                writer.Write($"✏️ Текст за показване [Enter за '{picked.Title}']: ");
                string customTitle = (reader.ReadLine() ?? "").Trim();
                if (!string.IsNullOrEmpty(customTitle))
                    picked.Title = customTitle;

                if (existingLinks.Add(picked.Link))
                    workingItems.Add(picked);

                available.RemoveAt(idx - 1);
                writer.WriteLine($"✅ Добавено: [{picked.Title}]({picked.Link}) — остават {available.Count} предложения.");
            }
            else
            {
                writer.WriteLine("⚠️ Невалиден избор.");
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
            var replacement = new List<string>(bullets) { "" };
            lines.InsertRange(headerIdx + 1, replacement);
        }
        else
        {
            int h1Idx = lines.FindIndex(l => l.Trim().StartsWith("# "));
            int insertPos = h1Idx >= 0 ? h1Idx + 1 : 0;
            var block = new List<string> { "", "## 🧭 Съдържание на темата" };
            block.AddRange(bullets);
            block.Add("");
            lines.InsertRange(insertPos, block);
        }

        File.WriteAllLines(filePath, lines, enc);
        stats.CrudLog.Add($"🧭 Обновено 'Съдържание на темата' ({items.Count} елемента) в {relFile}");
        writer.WriteLine($"💾 Промените в 'Съдържание на темата' са записани успешно в {relFile}!");
    }

    public static void RemoveSection(string filePath, string relFile, List<string> originalLines, int headerIdx, Encoding enc, AuditStats stats)
    {
        if (headerIdx < 0) return;
        var writer = new ConsoleWriter();
        var lines = new List<string>(originalLines);

        int endIdx = headerIdx + 1;
        while (endIdx < lines.Count && !lines[endIdx].Trim().StartsWith("## ") && lines[endIdx].Trim() != "---")
            endIdx++;

        // Премахваме и празен ред преди заглавието, ако има такъв
        int startIdx = headerIdx;
        if (startIdx > 0 && string.IsNullOrWhiteSpace(lines[startIdx - 1]))
            startIdx--;

        lines.RemoveRange(startIdx, endIdx - startIdx);
        File.WriteAllLines(filePath, lines, enc);

        stats.CrudLog.Add($"🗑️ Изтрита секция 'Съдържание на темата' от {relFile}");
        writer.WriteLine($"🗑️ Секцията 'Съдържание на темата' беше изтрита изцяло от {relFile}!");
    }
}
