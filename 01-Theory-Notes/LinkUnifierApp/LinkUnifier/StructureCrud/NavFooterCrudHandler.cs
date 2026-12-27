using System.Text;

namespace LinkUnifier;

public enum StructuralTargetType { NavbarAndFooter = 1, Copyright = 2 }

public static class NavFooterCrudHandler
{
    public static void Run(StructuralTargetType type, AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, Encoding enc)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        var scope = StructureScopeFilter.PromptScope(paths.RootNotesDir, paths.ReportsDir);
        if (scope == null) return;

        var files = StructureScopeFilter.ResolveTargetFiles(paths.RootNotesDir, cfg, scope);
        if (files.Count == 0) { writer.WriteLine("⚠️ Няма намерени файлове."); return; }

        while (true)
        {
            writer.WriteLine($"\n🧭 {(type == StructuralTargetType.NavbarAndFooter ? "NAVBAR & FOOTER" : "COPYRIGHT ©")} | {scope.Description} ({files.Count} файла)");
            writer.WriteLine("  1. 📊 Одит | 2. ✏️ (E) Създай/Редактирай | 3. 🗑️ (D) Изтрий | 4. ⏭️ (S) Пропусни/Отмаркирай | 0. 🔙 Назад");
            writer.Write("👉 Избор: ");
            string act = (reader.ReadLine() ?? "").Trim().ToUpperInvariant();
            if (act == "0" || act == "N") return;

            if (act == "1") RunAudit(type, files, paths, enc, writer);
            else if (act == "2" || act == "E") RunUpdate(type, files, paths, stats, enc, reader, writer);
            else if (act == "3" || act == "D") RunDelete(type, files, paths, stats, enc, reader, writer);
            else if (act == "4" || act == "S") ToggleSkip(type, paths.ReportsDir, reader, writer);
        }
    }

    private static void RunAudit(StructuralTargetType type, List<string> files, AppContextPaths paths, Encoding enc, ConsoleWriter writer)
    {
        var skip = LoadSkips(type, paths.ReportsDir);
        int full = 0, miss = 0, skipped = 0;
        var log = new List<string> { $"ОДИТ {type} — {DateTime.Now:yyyy-MM-dd HH:mm:ss}" };

        foreach (var rel in files)
        {
            string p = Path.Combine(paths.RootNotesDir, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(p)) continue;
            var lines = File.ReadAllLines(p, enc);
            bool ok = type == StructuralTargetType.NavbarAndFooter
                ? (NavFooterTemplateEngine.HasNavbar(lines) && NavFooterTemplateEngine.HasFooter(lines))
                : NavFooterTemplateEngine.HasCopyright(lines, LibraryConstants.CopyrightMarker);

            if (ok) full++;
            else if (skip.Contains(rel)) { skipped++; log.Add($"[ПРОПУСНАТ] {rel}:1"); }
            else { miss++; log.Add($"[ЛИПСВА]    {rel}:1"); }
        }

        string outFile = Path.Combine(paths.ReportsDir, type == StructuralTargetType.NavbarAndFooter ? "nav-footer-audit.txt" : "copyright-audit.txt");
        File.WriteAllLines(outFile, log, enc);
        writer.WriteLine($"✅ Пълни: {full} | Липсващи: {miss} | Пропуснати: {skipped} -> {outFile}");
    }

    private static void RunUpdate(StructuralTargetType type, List<string> files, AppContextPaths paths, AuditStats stats, Encoding enc, ConsoleReader reader, ConsoleWriter writer)
    {
        string preset = PromptPreset(type, reader, writer);
        if (string.IsNullOrEmpty(preset)) return;
        int mode = PromptApplyMode(reader, writer);
        if (mode == 0) return;

        var skip = LoadSkips(type, paths.ReportsDir);
        int changed = 0, found = 0;

        foreach (var rel in files)
        {
            if (skip.Contains(rel)) continue;
            string p = Path.Combine(paths.RootNotesDir, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(p)) continue;

            string orig = File.ReadAllText(p, enc);
            string next = type == StructuralTargetType.NavbarAndFooter
                ? NavFooterTemplateEngine.BuildUpdatedNavFooter(orig, preset)
                : NavFooterTemplateEngine.BuildUpdatedCopyright(orig, preset);

            if (NavFooterTemplateEngine.NormalizeForCompare(orig) == NavFooterTemplateEngine.NormalizeForCompare(next)) continue;
            found++;
            if (mode == 3) continue;

            bool ok = mode == 1;
            if (mode == 2)
            {
                writer.Write($"📄 Обнови {rel}? [Y/N/Q]: ");
                string a = (reader.ReadLine() ?? "").Trim().ToUpperInvariant();
                if (a == "Q") break;
                ok = a == "Y";
            }
            if (ok) { File.WriteAllText(p, next, enc); changed++; stats.UpdatedNavFiles++; stats.CrudLog.Add($"[UPDATE {type}] {rel}"); }
        }
        writer.WriteLine($"✅ Открити разлики: {found} | Обновени файлове: {changed}");
    }

    private static void RunDelete(StructuralTargetType type, List<string> files, AppContextPaths paths, AuditStats stats, Encoding enc, ConsoleReader reader, ConsoleWriter writer)
    {
        int mode = PromptApplyMode(reader, writer);
        if (mode == 0) return;
        int deleted = 0;

        foreach (var rel in files)
        {
            string p = Path.Combine(paths.RootNotesDir, rel.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(p)) continue;
            var lines = File.ReadAllLines(p, enc).ToList();
            var next = type == StructuralTargetType.NavbarAndFooter
                ? NavFooterTemplateEngine.RemoveNavFooterLines(lines)
                : lines.Where(l => !l.Contains(LibraryConstants.CopyrightMarker, StringComparison.OrdinalIgnoreCase)).ToList();

            if (next.Count == lines.Count || mode == 3) continue;
            bool ok = mode == 1;
            if (mode == 2) { writer.Write($"🗑️ Изтрий от {rel}? [Y/N/Q]: "); string a = (reader.ReadLine() ?? "").Trim().ToUpperInvariant(); if (a == "Q") break; ok = a == "Y"; }
            if (ok) { File.WriteAllLines(p, next, enc); deleted++; stats.CrudLog.Add($"[DELETE {type}] {rel}"); }
        }
        writer.WriteLine($"✅ Изтрито от {deleted} файла.");
    }

    private static string PromptPreset(StructuralTargetType type, ConsoleReader reader, ConsoleWriter writer)
    {
        if (type == StructuralTargetType.NavbarAndFooter)
        {
            writer.Write("🎨 Изглед [1=Класически | | 2=Компактен • | 3=Различни горе/долу | 0=Отказ]: ");
            return (reader.ReadLine() ?? "").Trim() switch { "1" => "CLASSIC_PIPE", "2" => "COMPACT_DOT", "3" => "SPLIT_MINIMAL_TOP", _ => "" };
        }
        writer.Write($"©️ Формат [1=Стандартен ({LibraryConstants.CopyrightMarker}) | 2=Кратък | 3=Свой текст | 0=Отказ]: ");
        return (reader.ReadLine() ?? "").Trim() switch
        {
            "1" => $"{LibraryConstants.CopyrightMarker} — Всички права запазени.",
            "2" => "© 2026 Dev-Library",
            "3" => PromptCustomText(reader, writer),
            _ => ""
        };
    }

    private static string PromptCustomText(ConsoleReader reader, ConsoleWriter writer) { writer.Write("   Въведи текст: "); return (reader.ReadLine() ?? "").Trim(); }

    private static int PromptApplyMode(ConsoleReader reader, ConsoleWriter writer)
    {
        writer.WriteLine("  1. Одобри всички | 2. Прегледай един по един | 3. Само запис в отчетите | 0. Отказ");
        writer.Write("👉 Избор (0-3): ");
        return int.TryParse((reader.ReadLine() ?? "").Trim(), out int m) && m >= 0 && m <= 3 ? m : 0;
    }

    private static void ToggleSkip(StructuralTargetType type, string reportsDir, ConsoleReader reader, ConsoleWriter writer)
    {
        string file = type == StructuralTargetType.NavbarAndFooter ? LibraryConstants.SkippedNavbarFileName : LibraryConstants.SkippedCopyrightFileName;
        string path = Path.Combine(reportsDir, file);
        writer.Write("   Относителен път до файл: ");
        string rel = (reader.ReadLine() ?? "").Trim().Replace('\\', '/');
        if (string.IsNullOrEmpty(rel)) return;

        var list = File.Exists(path) ? File.ReadAllLines(path, Encoding.UTF8).ToList() : new List<string>();
        int idx = list.FindIndex(x => x.Trim().Equals(rel, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0) list.RemoveAt(idx); else list.Add(rel);
        File.WriteAllLines(path, list, Encoding.UTF8);
        writer.WriteLine($"✅ Обновен списък {file}");
    }

    private static HashSet<string> LoadSkips(StructuralTargetType type, string reportsDir)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var files = type == StructuralTargetType.NavbarAndFooter
            ? new[] { LibraryConstants.SkippedNavbarFileName, LibraryConstants.SkippedFooterFileName }
            : new[] { LibraryConstants.SkippedCopyrightFileName };
        foreach (var f in files)
        {
            string p = Path.Combine(reportsDir, f);
            if (!File.Exists(p)) continue;
            foreach (var l in File.ReadAllLines(p, Encoding.UTF8))
                if (!string.IsNullOrWhiteSpace(l) && !l.TrimStart().StartsWith("#")) set.Add(l.Trim().Replace('\\', '/'));
        }
        return set;
    }
}
