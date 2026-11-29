using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace LinkUnifier;

internal static class Program
{
    private static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        string projectDir = ResolveProjectDirectory();
        string rootNotesDir = Directory.GetParent(projectDir)?.FullName ?? Directory.GetCurrentDirectory();
        string toolFolderName = Path.GetFileName(projectDir);

        var cfg = LinkUnifierConfig.LoadOrCreate(projectDir);
        string reportsDir = Path.Combine(projectDir, cfg.ReportsFolderName);
        Directory.CreateDirectory(reportsDir);

        var paths = new AppContextPaths
        {
            ProjectDir = projectDir,
            RootNotesDir = rootNotesDir,
            ToolFolderName = toolFolderName,
            ReportsDir = reportsDir,
            JsonMapPath = Path.Combine(reportsDir, cfg.JsonMapFileName),
            MdMapPath = Path.Combine(reportsDir, cfg.TreeMapReportFile)
        };

        var stats = new AuditStats();
        FolderNode? rootTree = null;

        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = false;
            Console.WriteLine("\n🛑 Прекъсване от потребителя (Ctrl+C). Изход от LinkUnifier...");
        };

        Console.WriteLine("=====================================================================================");
        Console.WriteLine($"🚀 {toolFolderName.ToUpperInvariant()} — Инструмент за одит, навигация и структура на знания");
        Console.WriteLine($"📂 Библиотека: {rootNotesDir}");
        Console.WriteLine("=====================================================================================");

        try
        {
            MenuDispatcher.RunLoop(paths, stats, cfg, rootTree);
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n💥 Възникна неочаквана грешка (забиване): {ex.Message}");
            Console.ResetColor();
            Console.Write("👉 Въведи 00 за прекомпилиране и рестарт (или Enter за изход): ");

            if ((Console.ReadLine() ?? "").Trim() == "00")
            {
                RestartProject(projectDir);
            }
        }
    }

    public static void RestartProject(string projectDir)
    {
        Console.WriteLine();
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("╔═════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║        🔄 ПРЕКОМПИЛИРАНЕ И РЕСТАРТИРАНЕ НА LINKUNIFIER...               ║");
        Console.WriteLine("╚═════════════════════════════════════════════════════════════════════════╝");
        Console.ResetColor();
        Console.WriteLine();
        Console.WriteLine();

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
