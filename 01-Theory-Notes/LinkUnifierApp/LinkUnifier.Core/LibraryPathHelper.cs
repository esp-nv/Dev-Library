using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LinkUnifier;

public static class LibraryPathHelper
{
    public static string NormalizeRelPath(string rootDir, string fullPath)
        => Path.GetRelativePath(rootDir, fullPath).Replace('\\', '/');

    public static bool IsIgnoredPath(string fullPath, string rootDir, LinkUnifierConfig cfg)
    {
        string rel = NormalizeRelPath(rootDir, fullPath);
        var parts = rel.Split('/');
        foreach (var part in parts.Take(parts.Length - 1))
        {
            if (part.StartsWith(".") || cfg.IgnoredFolders.Contains(part, StringComparer.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static List<string> GetAllMarkdownFiles(string rootDir, LinkUnifierConfig cfg)
        => Directory.GetFiles(rootDir, "*.md", SearchOption.AllDirectories)
            .Where(f => !IsIgnoredPath(f, rootDir, cfg))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static List<string> GetAllIntroFiles(string rootDir, LinkUnifierConfig cfg)
        => Directory.GetFiles(rootDir, LibraryConstants.IntroFilePattern, SearchOption.AllDirectories)
            .Where(f => !IsIgnoredPath(f, rootDir, cfg))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static int CountAllMdFiles(FolderNode node)
    {
        int count = node.Lessons.Count + (node.HasReadme ? 1 : 0);
        foreach (var sub in node.SubFolders)
            count += CountAllMdFiles(sub);
        return count;
    }

        public static string ResolveProjectDirectory()
    {
        return FindProjectDirByCsproj(Directory.GetCurrentDirectory())
               ?? FindProjectDirByCsproj(AppContext.BaseDirectory)
               ?? Directory.GetCurrentDirectory();
    }

    private static string? FindProjectDirByCsproj(string startDir)
    {
        var dir = new DirectoryInfo(startDir);
        while (dir != null)
        {
            if (dir.GetFiles("*.csproj").Length > 0)
                return dir.FullName;

            var childWithCsproj = dir.GetDirectories()
                .FirstOrDefault(d => !d.Name.StartsWith(".") && d.GetFiles("*.csproj").Length > 0);
            if (childWithCsproj != null)
                return childWithCsproj.FullName;

            dir = dir.Parent;
        }
        return null;
    }

}
