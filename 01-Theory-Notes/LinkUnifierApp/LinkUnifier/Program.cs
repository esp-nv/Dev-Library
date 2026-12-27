using System.Diagnostics;
using System.Text;

namespace LinkUnifier;

internal static class Program
{
    private static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        string projectDir = ResolveProjectDirectory();
        string rootNotesDir = Directory.GetParent(projectDir)?.FullName ?? Directory.GetCurrentDirectory();
        string toolFolderName = Path.GetFileName(projectDir);

        var cfg = LinkUnifierConfig.LoadOrCreate(projectDir);
        var paths = SandboxModeManager.BuildPathsForCurrentMode(projectDir, rootNotesDir, toolFolderName, ref cfg);

        var stats = new AuditStats();
        FolderNode? rootTree = null;

        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = false;
            writer.WriteLine("\n🛑 Прекъсване от потребителя (Ctrl+C). Изход от LinkUnifier...");
        };

        writer.WriteLine("=====================================================================================");
        writer.WriteLine($"🚀 {toolFolderName.ToUpperInvariant()} — Инструмент за одит, навигация и структура на знания");
        writer.WriteLine($"📂 Библиотека: {paths.RootNotesDir}");
        writer.WriteLine("=====================================================================================");

        try
        {
            MenuDispatcher.RunLoop(paths, stats, cfg, rootTree, rootNotesDir);
        }
        catch (Exception ex)
        {
            writer.WriteLine($"\n💥 Възникна неочаквана грешка (забиване): {ex.Message}");
            writer.Write("👉 Въведи 00 за прекомпилиране и рестарт (или Enter за изход): ");

            if ((reader.ReadLine() ?? "").Trim() == "00")
            {
                RestartProject(projectDir);
            }
        }
    }

    public static void RestartProject(string projectDir)
    {
        var writer = new ConsoleWriter();

        writer.WriteLine();
        writer.WriteLine();
        writer.WriteLine("╔═════════════════════════════════════════════════════════════════════════╗");
        writer.WriteLine("║        🔄 ПРЕКОМПИЛИРАНЕ И РЕСТАРТИРАНЕ НА LINKUNIFIER...               ║");
        writer.WriteLine("╚═════════════════════════════════════════════════════════════════════════╝");
        writer.WriteLine();
        writer.WriteLine();

        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/C taskkill /F /IM LinkUnifier.exe > NUL 2>&1 & dotnet run --project \"{projectDir}\"",
            UseShellExecute = false
        };
        Process.Start(psi);
        Environment.Exit(0);
    }

    public static string ResolveProjectDirectory()
    {
        string current = AppContext.BaseDirectory;
        var dir = new DirectoryInfo(current);

        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "LinkUnifier.csproj")))
                return dir.FullName;
            dir = dir.Parent;
        }

        string cwd = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(cwd, "LinkUnifier.csproj")))
            return cwd;

        string sub = Path.Combine(cwd, "LinkUnifier");
        if (File.Exists(Path.Combine(sub, "LinkUnifier.csproj")))
            return sub;

        return cwd;
    }
}
