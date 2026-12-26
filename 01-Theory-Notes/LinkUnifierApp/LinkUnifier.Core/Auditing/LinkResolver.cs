using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LinkUnifier;

public static class LinkResolver
{
    public static string MakeRelative(string fromDir, string toFullPath)
        => Path.GetRelativePath(fromDir, toFullPath).Replace('\\', '/');

    public static string FindBestReplacement(
        string sourceFileFullPath,
        string linkText,
        string rawTarget,
        string rootNotesDir,
        List<string> allValidFiles,
        out string reason)
    {
        string[] parts = rawTarget.Split('#');
        string targetPathPart = Uri.UnescapeDataString(parts.First().Trim());
        string anchorSuffix = parts.Length > 1 ? "#" + parts.ElementAt(1).Trim() : "";

        string targetFileName = Path.GetFileName(targetPathPart);
        string baseDir = Path.GetDirectoryName(sourceFileFullPath) ?? rootNotesDir;

        if (!string.IsNullOrEmpty(targetFileName))
        {
            // 1. Точно съвпадение по име на файл в библиотеката
            var exactMatches = allValidFiles
                .Where(f => Path.GetFileName(f).Equals(targetFileName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (exactMatches.Count == 1)
            {
                string rel = MakeRelative(baseDir, exactMatches.First());
                reason = "Грешен относителен път (файлът е намерен на друго място)";
                return $"[{linkText}]({rel}{anchorSuffix})";
            }

            if (exactMatches.Count > 1)
            {
                string sourceDirNorm = baseDir.Replace('\\', '/');
                var closest = exactMatches
                    .OrderByDescending(f => GetCommonPrefixLength(sourceDirNorm, f.Replace('\\', '/')))
                    .First();

                string rel = MakeRelative(baseDir, closest);
                reason = $"Грешен относителен път (избран най-близък от {exactMatches.Count} съвпадения)";
                return $"[{linkText}]({rel}{anchorSuffix})";
            }

            // 2. Частично съвпадение (ако номерът на файла е сменен, напр. 01-02-... -> 01-03-...)
            string cleanStem = StripNumericPrefix(Path.GetFileNameWithoutExtension(targetFileName));
            if (cleanStem.Length >= 5)
            {
                var stemMatches = allValidFiles
                    .Where(f => StripNumericPrefix(Path.GetFileNameWithoutExtension(f))
                        .Equals(cleanStem, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (stemMatches.Count == 1)
                {
                    string rel = MakeRelative(baseDir, stemMatches.First());
                    reason = "Грешен относителен път (файлът е преномериран/преместен)";
                    return $"[{linkText}]({rel}{anchorSuffix})";
                }
            }
        }

        reason = "Целевият файл не съществува в библиотеката";
        return $"- [{linkText}]({rawTarget}) *(в разработка)*";
    }

    public static List<string> FindTopSuggestions(
        string sourceFileFullPath,
        string rawTarget,
        string rootNotesDir,
        int maxCount = 5)
    {
        string[] parts = rawTarget.Split('#');
        string targetPathPart = Uri.UnescapeDataString(parts.First().Trim());
        string targetFileName = Path.GetFileName(targetPathPart);
        string cleanStem = StripNumericPrefix(Path.GetFileNameWithoutExtension(targetFileName));
        string baseDir = Path.GetDirectoryName(sourceFileFullPath) ?? rootNotesDir;

        var allValidFiles = Directory.GetFiles(rootNotesDir, "*.md", SearchOption.AllDirectories)
            .Where(f => !LibraryPathHelper.IsIgnoredPath(f, rootNotesDir, new LinkUnifierConfig()))
            .ToList();

        var tokens = cleanStem
            .Split(new[] { '-', '_', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 3)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return allValidFiles
            .Select(f =>
            {
                string fName = Path.GetFileNameWithoutExtension(f);
                int score = 0;

                if (Path.GetFileName(f).Equals(targetFileName, StringComparison.OrdinalIgnoreCase))
                    score += 100;

                if (!string.IsNullOrEmpty(cleanStem) &&
                    fName.Contains(cleanStem, StringComparison.OrdinalIgnoreCase))
                    score += 50;

                foreach (var tok in tokens)
                {
                    if (fName.Contains(tok, StringComparison.OrdinalIgnoreCase))
                        score += 10;
                }

                return (File: f, Score: score);
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.File, StringComparer.OrdinalIgnoreCase)
            .Take(maxCount)
            .Select(x => MakeRelative(baseDir, x.File))
            .ToList();
    }

    private static string StripNumericPrefix(string name)
    {
        int idx = 0;
        while (idx < name.Length && (char.IsDigit(name[idx]) || name[idx] == '-'))
            idx++;
        return name[idx..];
    }

    private static int GetCommonPrefixLength(string a, string b)
    {
        int len = Math.Min(a.Length, b.Length);
        int i = 0;
        while (i < len && char.ToLowerInvariant(a[i]) == char.ToLowerInvariant(b[i]))
            i++;
        return i;
    }
}
