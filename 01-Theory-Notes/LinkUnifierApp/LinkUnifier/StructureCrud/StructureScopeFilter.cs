using System.Text;

namespace LinkUnifier;

public enum TargetScopeMode
{
    AllLessonsExcludeReadme = 1,
    ByDomain = 2,
    ByFolder = 3,
    BySingleFile = 4,
    ReadmeOnly = 5
}

public sealed class StructureScopeSelection
{
    public TargetScopeMode Mode { get; init; }
    public string FilterValue { get; init; } = "";
    public string Description { get; init; } = "";
}

public static class StructureScopeFilter
{
    public const string SpecificFilesQueueName = "specific-files-for-review.txt";

    public static StructureScopeSelection? PromptScope(string rootNotesDir, string reportsDir)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        writer.WriteLine();
        writer.WriteLine("-------------------------------------------------------------------------------------");
        writer.WriteLine("🎯 ИЗБОР НА ОБХВАТ И УСЛОВИЯ ЗА ОБРАБОТКА:");
        writer.WriteLine("-------------------------------------------------------------------------------------");
        writer.WriteLine("  1. 📚 Всички уроци (без README.md)");
        writer.WriteLine("  2. 🌐 По конкретен Домейн (основна папка)");
        writer.WriteLine("  3. 📁 По конкретна Папка / Модул (относителeн път)");
        writer.WriteLine("  4. 📄 По конкретен Файл (относителeн път)");
        writer.WriteLine("  5. 🏠 Само README.md хъбове (специфични файлове)");
        writer.WriteLine("  6. 🏷️  Отбележи специфичен файл за последваща обработка (в reports/)");
        writer.WriteLine("  0. 🔙 Назад");
        writer.Write("👉 Избери условие [0-6]: ");

        string choice = (reader.ReadLine() ?? "").Trim();
        switch (choice)
        {
            case "0":
                return null;

            case "1":
                return new StructureScopeSelection
                {
                    Mode = TargetScopeMode.AllLessonsExcludeReadme,
                    Description = "Всички уроци (без README.md)"
                };

            case "2":
                writer.Write("   Въведи име или префикс на домейн (напр. 03-Backend-Ecosystems): ");
                string dom = (reader.ReadLine() ?? "").Trim();
                if (string.IsNullOrEmpty(dom)) return null;
                return new StructureScopeSelection
                {
                    Mode = TargetScopeMode.ByDomain,
                    FilterValue = dom.Replace('\\', '/'),
                    Description = $"Домейн '{dom}'"
                };

            case "3":
                writer.Write("   Въведи относителен път до папка (напр. 03-Backend-Ecosystems/C-Sharp-And-ASP-NET): ");
                string fld = (reader.ReadLine() ?? "").Trim();
                if (string.IsNullOrEmpty(fld)) return null;
                return new StructureScopeSelection
                {
                    Mode = TargetScopeMode.ByFolder,
                    FilterValue = fld.Replace('\\', '/').TrimEnd('/'),
                    Description = $"Папка '{fld}'"
                };

            case "4":
                writer.Write("   Въведи относителен път до файл: ");
                string file = (reader.ReadLine() ?? "").Trim();
                if (string.IsNullOrEmpty(file)) return null;
                return new StructureScopeSelection
                {
                    Mode = TargetScopeMode.BySingleFile,
                    FilterValue = file.Replace('\\', '/'),
                    Description = $"Файл '{file}'"
                };

            case "5":
                return new StructureScopeSelection
                {
                    Mode = TargetScopeMode.ReadmeOnly,
                    Description = "Само README.md хъбове"
                };

            case "6":
                MarkSpecificFileForLaterReview(reportsDir, reader, writer);
                return PromptScope(rootNotesDir, reportsDir);

            default:
                writer.WriteLine("⚠️ Невалиден избор.");
                return null;
        }
    }

    public static List<string> ResolveTargetFiles(
        string rootNotesDir,
        LinkUnifierConfig cfg,
        StructureScopeSelection scope)
    {
        var allMd = Directory.GetFiles(rootNotesDir, "*.md", SearchOption.AllDirectories)
            .Select(full => Path.GetRelativePath(rootNotesDir, full).Replace('\\', '/'))
            .Where(rel => !IsIgnored(rel, cfg))
            .OrderBy(rel => rel, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return scope.Mode switch
        {
            TargetScopeMode.AllLessonsExcludeReadme => allMd
                .Where(rel => !rel.EndsWith("/" + LibraryConstants.ReadmeFileName, StringComparison.OrdinalIgnoreCase)
                              && !rel.Equals(LibraryConstants.ReadmeFileName, StringComparison.OrdinalIgnoreCase))
                .ToList(),

            TargetScopeMode.ByDomain => allMd
                .Where(rel => rel.StartsWith(scope.FilterValue, StringComparison.OrdinalIgnoreCase)
                              && !rel.EndsWith("/" + LibraryConstants.ReadmeFileName, StringComparison.OrdinalIgnoreCase))
                .ToList(),

            TargetScopeMode.ByFolder => allMd
                .Where(rel => rel.StartsWith(scope.FilterValue + "/", StringComparison.OrdinalIgnoreCase)
                              && !rel.EndsWith("/" + LibraryConstants.ReadmeFileName, StringComparison.OrdinalIgnoreCase))
                .ToList(),

            TargetScopeMode.BySingleFile => allMd
                .Where(rel => rel.Equals(scope.FilterValue, StringComparison.OrdinalIgnoreCase))
                .ToList(),

            TargetScopeMode.ReadmeOnly => allMd
                .Where(rel => rel.EndsWith("/" + LibraryConstants.ReadmeFileName, StringComparison.OrdinalIgnoreCase)
                              || rel.Equals(LibraryConstants.ReadmeFileName, StringComparison.OrdinalIgnoreCase))
                .ToList(),

            _ => new List<string>()
        };
    }

    private static void MarkSpecificFileForLaterReview(string reportsDir, ConsoleReader reader, ConsoleWriter writer)
    {
        writer.Write("   Въведи относителен път на специфичен файл за последваща обработка: ");
        string rel = (reader.ReadLine() ?? "").Trim().Replace('\\', '/');
        if (string.IsNullOrEmpty(rel)) return;

        writer.Write("   Причина / бележка (по избор): ");
        string note = (reader.ReadLine() ?? "").Trim();

        string queuePath = Path.Combine(reportsDir, SpecificFilesQueueName);
        string entry = string.IsNullOrEmpty(note) ? rel : $"{rel} # {note}";
        File.AppendAllLines(queuePath, new[] { entry }, Encoding.UTF8);

        writer.WriteLine($"✅ Отбелязано в reports/{SpecificFilesQueueName}: {entry}");
    }

    private static bool IsIgnored(string relPath, LinkUnifierConfig cfg)
    {
        var parts = relPath.Split('/');
        return parts.Any(p => cfg.IgnoredFolders.Contains(p, StringComparer.OrdinalIgnoreCase));
    }
}
