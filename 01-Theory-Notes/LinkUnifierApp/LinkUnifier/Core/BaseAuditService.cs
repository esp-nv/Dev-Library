using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LinkUnifier;

public abstract class BaseAuditService
{
    protected static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

    protected string ResolveReportsDirectory(string rootNotesDir, LinkUnifierConfig cfg)
    {
        string projectDir = Path.Combine(rootNotesDir, "LinkUnifier");
        if (!Directory.Exists(projectDir))
            projectDir = LibraryPathHelper.ResolveProjectDirectory();

        string reportsDir = Path.Combine(projectDir, cfg.ReportsFolderName);
        Directory.CreateDirectory(reportsDir);
        return reportsDir;
    }

    protected List<string> FindAllMarkdownFiles(string rootNotesDir, LinkUnifierConfig cfg)
        => LibraryPathHelper.GetAllMarkdownFiles(rootNotesDir, cfg);

    protected List<string> FindAllIntroFiles(string rootNotesDir, LinkUnifierConfig cfg)
        => LibraryPathHelper.GetAllIntroFiles(rootNotesDir, cfg);

    protected string ToRelativeUnixPath(string rootNotesDir, string fullPath)
        => LibraryPathHelper.NormalizeRelPath(rootNotesDir, fullPath);

    protected static HashSet<string> LoadLineSet(string filePath)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(filePath)) return set;

        foreach (var raw in File.ReadAllLines(filePath, Encoding.UTF8))
        {
            string line = raw.Trim();
            if (!string.IsNullOrEmpty(line) && !line.StartsWith("#"))
                set.Add(line.Replace('\\', '/'));
        }
        return set;
    }

    protected static void SaveLineSet(string filePath, IEnumerable<string> items)
    {
        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var sorted = items
            .Select(x => x.Trim().Replace('\\', '/'))
            .Where(x => !string.IsNullOrEmpty(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        File.WriteAllLines(filePath, sorted, Utf8NoBom);
    }

    public abstract void ExecuteAudit(string rootNotesDir, LinkUnifierConfig cfg, AuditStats? stats = null);
}
