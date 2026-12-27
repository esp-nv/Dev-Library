namespace LinkUnifier;

public static class AuditLineTextHelper
{
    public static string PickOrEnterPath(
        string currentFile,
        string rawTarget,
        string rootNotesDir,
        IReader? reader = null,
        IWriter? writer = null)
    {
        var suggestions = LinkResolver.FindTopSuggestions(currentFile, rawTarget, rootNotesDir);
        writer?.WriteLine("   ?? Топ 5 най-близки съществуващи файла:");
        for (int i = 0; i < suggestions.Count; i++)
            writer?.WriteLine($"      {i + 1}. {suggestions[i]}");
        writer?.WriteLine("   ?? Пример за ръчен път: 02-00-Intro-And-Big-O.md или ../02-Frontend-And-UI-UX/README.md");
        writer?.Write("   ?? Избери номер (1-5) или въведи свой относителен път (празно за отказ): ");
        string input = reader?.ReadLine()?.Trim() ?? "";
        if (int.TryParse(input, out int pick) && pick >= 1 && pick <= suggestions.Count)
            return suggestions[pick - 1];

        return input;
    }

    public static string ReplaceFirst(string source, string search, string replace)
    {
        int pos = source.IndexOf(search, StringComparison.Ordinal);
        if (pos < 0)
            return CleanupDuplicateInProgressMarker(source);

        string replaced = source.Substring(0, pos) + replace + source.Substring(pos + search.Length);
        return CleanupDuplicateInProgressMarker(replaced);
    }

    public static string CleanupDuplicateInProgressMarker(string line)
    {
        const string marker = "*(в разработка)*";
        string doubleMarker = $"{marker} {marker}";
        while (line.Contains(doubleMarker, StringComparison.Ordinal))
            line = line.Replace(doubleMarker, marker, StringComparison.Ordinal);

        return line;
    }

    public static void OpenInVsCode(string file, int line)
    {
        return; // Disabled for now due to potential issues with multiple VS Code instances
        /* try
        {
            var vsCodeExe = Process.GetProcessesByName("Code")
                .Select(p => { try { return p.MainModule?.FileName; } catch { return null; } })
                .FirstOrDefault(path => !string.IsNullOrEmpty(path));

            if (vsCodeExe != null)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = vsCodeExe,
                    Arguments = $"-r -g \"{file}:{line}\"",
                    UseShellExecute = false
                });
            }
        }
        catch { } */
    }
}
