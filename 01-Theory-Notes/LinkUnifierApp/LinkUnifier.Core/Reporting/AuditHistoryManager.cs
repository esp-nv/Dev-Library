using System.Diagnostics;
using System.Text;

namespace LinkUnifier;

public static class AuditHistoryManager
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
    public const string HistoryFileName = "audit-history.md";

    public static void AppendSessionSnapshot(string projectDir, AuditStats stats, IWriter? writer = null)
    {
        string historyPath = Path.Combine(projectDir, HistoryFileName);

        int validTotal = stats.ValidRefs.Count;
        int brokenLinks = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly);
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);
        int brokenTotal = brokenLinks + brokenAnchors;
        int grandTotal = validTotal + brokenTotal;
        double health = grandTotal == 0 ? 100.0 : (validTotal * 100.0 / grandTotal);

        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        string tableRow = $"| `{timestamp}` | {validTotal} | {brokenTotal} ({brokenLinks}/{brokenAnchors}) | {grandTotal} | **{health:F1}%** | {stats.ApprovedLog.Count} | {stats.RejectedLog.Count} | {stats.DeletedLinesLog.Count} | {stats.CrudLog.Count} |";

        var sessionLines = new List<string>
        {
            "<details>",
            $"<summary>📅 <strong>{timestamp}</strong> — Здраве: <strong>{health:F1}%</strong> | Валидни: {validTotal} | Счупени: {brokenTotal} (Л:{brokenLinks} / #:{brokenAnchors}) | Промени: {stats.ApprovedLog.Count + stats.RejectedLog.Count + stats.DeletedLinesLog.Count + stats.CrudLog.Count}</summary>",
            ""
        };

        AppendCategory(sessionLines, "✅ Одобрени поправки (линкове и котви)", stats.ApprovedLog);
        AppendCategory(sessionLines, "🚧 Маркирани *(в разработка)*", stats.RejectedLog);
        AppendCategory(sessionLines, "🗑️ Изтрити остарели редове", stats.DeletedLinesLog);
        AppendCategory(sessionLines, "🛠️ CRUD операции по файлове и папки", stats.CrudLog);
        AppendCategory(sessionLines, "🧭 Синхронизирани Navbar / Footer", stats.NavSyncLog);

        if (stats.ApprovedLog.Count == 0 && stats.RejectedLog.Count == 0 &&
            stats.DeletedLinesLog.Count == 0 && stats.CrudLog.Count == 0 && stats.NavSyncLog.Count == 0)
        {
            sessionLines.Add("- *Записана контролна точка (snapshot) на текущото състояние на библиотеката.*");
        }

        sessionLines.Add("");
        sessionLines.Add("</details>");
        sessionLines.Add("");

        if (!File.Exists(historyPath))
        {
            var initial = new List<string>
            {
                "# 📜 История на одитите и поправките по дати (LinkUnifier)",
                "",
                "Хронологичен дневник на състоянието на библиотеката и приложените поправки по сесии.",
                "",
                "## 📊 Обобщена хронология по дати",
                "",
                "| Дата и час | Валидни | Счупени (Л/#) | Общо | Здраве | Одобрени | В разр. | Изтрити | CRUD |",
                "| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |",
                tableRow,
                "",
                "---",
                "",
                "## 🗂️ Детайли по сесии (кликни за разгъване)",
                ""
            };
            initial.AddRange(sessionLines);
            File.WriteAllLines(historyPath, initial, Utf8NoBom);
        }
        else
        {
            var existing = File.ReadAllLines(historyPath, Encoding.UTF8).ToList();
            int separatorIdx = existing.FindIndex(l => l.Trim() == "---");
            if (separatorIdx > 0)
                existing.Insert(separatorIdx - 1, tableRow);

            existing.AddRange(sessionLines);
            File.WriteAllLines(historyPath, existing, Utf8NoBom);
        }

        writer?.WriteLine($"✅ Текущата сесия е записана успешно в: {historyPath}");
    }

    public static void RunInteractiveHistoryMenu(
        string projectDir,
        string rootNotesDir,
        AuditStats stats,
        IReader? reader = null,
        IWriter? writer = null)
    {
        string historyPath = Path.Combine(projectDir, HistoryFileName);

        while (true)
        {
            writer?.WriteLine();
            writer?.WriteLine("================================================================================");
            writer?.WriteLine("📜 ИСТОРИЯ НА ОДИТИТЕ И ПОПРАВКИТЕ ПО ДАТИ (LinkUnifier/audit-history.md)");
            writer?.WriteLine("================================================================================");

            if (File.Exists(historyPath))
            {
                var tableRows = File.ReadAllLines(historyPath, Encoding.UTF8)
                    .Where(l => l.StartsWith("| `20"))
                    .ToList();

                if (tableRows.Count > 0)
                {
                    writer?.WriteLine("| Дата и час          | Валидни | Счупени (Л/#) | Общо  | Здраве | Одобр. | Разр. | Изтр. | CRUD |");
                    writer?.WriteLine("----------------------------------------------------------------------------------------------------");
                    foreach (var row in tableRows.TakeLast(15))
                        writer?.WriteLine(row);
                    writer?.WriteLine("----------------------------------------------------------------------------------------------------");
                }
            }
            else
            {
                writer?.WriteLine("ℹ️ Файлът audit-history.md все още не съществува. Избери 1, за да запишеш първата точка!");
                writer?.WriteLine("----------------------------------------------------------------------------------------------------");
            }

            writer?.WriteLine("  1. 💾 Запиши текущата сесия и избраните поправки в audit-history.md");
            writer?.WriteLine("  2. 🔎 Търси в историята по дата или вид поправка (напр. 2026-11-29, РЪЧЕН ПЪТ, В ПРОЦЕС, CRUD)");
            writer?.WriteLine("  3. 📝 Покажи последните 25 записани конкретни поправки");
            writer?.WriteLine("  4. 📂 Отвори audit-history.md във VS Code");
            writer?.WriteLine("  0. 🔙 Обратно към Главното меню");
            writer?.Write("👉 Избор (0-4): ");

            string choice = (reader?.ReadLine() ?? "0").Trim();
            if (choice == "0") return;

            switch (choice)
            {
                case "1":
                    LinkScanner.ScanAll(rootNotesDir, stats);
                    AppendSessionSnapshot(projectDir, stats, writer);
                    break;

                case "2":
                    if (!File.Exists(historyPath)) { writer?.WriteLine("⚠️ Няма записана история."); break; }
                    writer?.Write("👉 Въведи дата или дума за търсене (напр. 2026-11-29 или РЪЧЕН ПЪТ): ");
                    string q = (reader?.ReadLine() ?? "").Trim();
                    if (string.IsNullOrEmpty(q)) break;

                    var matches = File.ReadAllLines(historyPath, Encoding.UTF8)
                        .Where(l => l.Contains(q, StringComparison.OrdinalIgnoreCase) && !l.StartsWith("<"))
                        .Take(40)
                        .ToList();

                    writer?.WriteLine($"\n🔎 Намерени {matches.Count} записа за '{q}':");
                    foreach (var m in matches)
                        writer?.WriteLine($"   {m}");
                    break;

                case "3":
                    if (!File.Exists(historyPath)) { writer?.WriteLine("⚠️ Няма записана история."); break; }
                    var entries = File.ReadAllLines(historyPath, Encoding.UTF8)
                        .Where(l => l.StartsWith("  - `"))
                        .TakeLast(25)
                        .ToList();
                    writer?.WriteLine($"\n📝 Последни {entries.Count} конкретни действия:");
                    foreach (var e in entries)
                        writer?.WriteLine($"   {e}");
                    break;

                case "4":
                    if (!File.Exists(historyPath)) { writer?.WriteLine("⚠️ Няма записана история."); break; }
                    OpenInVsCode(historyPath);
                    break;
            }
        }
    }

    private static void AppendCategory(List<string> target, string title, List<string> items)
    {
        if (items.Count == 0) return;
        target.Add($"- **{title} ({items.Count}):**");
        foreach (var item in items)
            target.Add($"  - `{item}`");
    }

    private static void OpenInVsCode(string file)
    {
        try
        {
            var vsCodeExe = Process.GetProcessesByName("Code")
                .Select(p => { try { return p.MainModule?.FileName; } catch { return null; } })
                .FirstOrDefault(path => !string.IsNullOrEmpty(path));

            if (vsCodeExe != null)
                Process.Start(new ProcessStartInfo { FileName = vsCodeExe, Arguments = $"-r \"{file}\"", UseShellExecute = false });
        }
        catch { }
    }
}
