using System.Diagnostics;

namespace LinkUnifier;

public static class ConsolePromptHelper
{
    public static void PrintGlobalCommands()
    {
        var writer = new ConsoleWriter();
        var g = RulesEngine.Current.Commands.Global;
        writer.WriteLine($"  {string.Join(" / ", g.ClearScreen).ToUpperInvariant()}. 🧹 Изчисти екрана");
        writer.WriteLine($"  {string.Join(" / ", g.RestartApp).ToUpperInvariant()}. 🔄 Прекомпилирай и рестартирай LinkUnifier");
    }

    public static string ReadChoice(
        string prompt,
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        params string[] allowedOptions)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        writer.Write(prompt);
        string raw = (reader.ReadLine() ?? "").Trim();
        var global = RulesEngine.Current.Commands.Global;

        if (global.ClearScreen.Contains(raw, StringComparer.OrdinalIgnoreCase))
            return "__CLEAR__";

        if (global.RestartApp.Contains(raw, StringComparer.OrdinalIgnoreCase))
        {
            writer.WriteLine("🔄 Рестартиране на LinkUnifier...");
            string? exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    WorkingDirectory = paths.ProjectDir,
                    UseShellExecute = true
                });
            }
            Environment.Exit(0);
            return "__RESTART__";
        }

        if (global.Back.Contains(raw, StringComparer.OrdinalIgnoreCase))
            return "0";

        if (allowedOptions is { Length: > 0 } &&
            !allowedOptions.Contains(raw, StringComparer.OrdinalIgnoreCase))
        {
            writer.WriteLine($"⚠️ Невалиден избор '{raw}'. Валидни опции за това меню: [{string.Join(", ", allowedOptions)}]");
            return "__INVALID__";
        }

        return raw;
    }
}
