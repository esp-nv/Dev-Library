using System;
using System.IO;
using System.Linq;

namespace LinkUnifier;

public static class SandboxFolderCopier
{
    public static void ResetActiveNotesFromTemplate(string projectDir, LinkUnifierConfig cfg, bool silent = false)
    {
        string sandboxRoot = Path.Combine(projectDir, cfg.SandboxFolderName);
        string templateDir = Path.Combine(sandboxRoot, "TemplateBrokenNotes");
        string activeDir = Path.Combine(sandboxRoot, "ActiveNotes");

        if (!Directory.Exists(templateDir))
        {
            Console.WriteLine($"⚠️ Липсва шаблонната папка: {templateDir}");
            return;
        }

        if (Directory.Exists(activeDir))
            Directory.Delete(activeDir, recursive: true);

        CopyDirectoryRecursive(templateDir, activeDir);

        if (!silent)
            Console.WriteLine("🔄 ActiveNotes са възстановени 1:1 от TemplateBrokenNotes!");
    }

    public static void SeedDefaultFolders(string sourceRoot, string targetTemplateDir, string toolFolderName)
    {
        if (!Directory.Exists(sourceRoot)) return;

        var preferred = new[] { "02-Frontend-And-UI-UX", "04-Databases-And-Caching", "05-QA-And-Test-Automation" }
            .Select(n => Path.Combine(sourceRoot, n))
            .Where(Directory.Exists)
            .ToList();

        if (preferred.Count > 0)
        {
            foreach (var dir in preferred)
                CopyDirectoryRecursive(dir, Path.Combine(targetTemplateDir, Path.GetFileName(dir)));
            return;
        }

        foreach (var dir in Directory.GetDirectories(sourceRoot)
            .Where(d => !Path.GetFileName(d).Equals(toolFolderName, StringComparison.OrdinalIgnoreCase) &&
                        !Path.GetFileName(d).StartsWith(".", StringComparison.OrdinalIgnoreCase))
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .Take(3))
        {
            CopyDirectoryRecursive(dir, Path.Combine(targetTemplateDir, Path.GetFileName(dir)));
        }
    }

    public static void CopyDirectoryRecursive(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (string f in Directory.GetFiles(src))
            File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), overwrite: true);
        foreach (string d in Directory.GetDirectories(src))
            CopyDirectoryRecursive(d, Path.Combine(dst, Path.GetFileName(d)));
    }
}
