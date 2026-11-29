using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LinkUnifier;

public enum MapSearchScope
{
    All,
    FilesOnly,
    FoldersOnly
}

public static class MapSearchHelper
{
    public static string? ResolveTargetFromMap(
        string rootDir,
        FolderNode? tree,
        MapSearchScope scope,
        string prompt,
        bool allowEmptyForAll = false)
    {
        var entries = BuildMapIndex(rootDir, tree);
        var exactPathSet = new HashSet<string>(entries.Select(e => e.RelPath), StringComparer.OrdinalIgnoreCase);

        while (true)
        {
            Console.Write(prompt);
            string query = (Console.ReadLine() ?? "").Trim().Replace('\\', '/');

            if (string.IsNullOrEmpty(query))
                return allowEmptyForAll ? "" : null;

            if (query == "0")
                return null;

            // 1. O(1) моментална проверка в HashSet за точен относителен път
            if (exactPathSet.Contains(query))
            {
                var exactEntry = entries.First(e => e.RelPath.Equals(query, StringComparison.OrdinalIgnoreCase));
                if (MatchesScope(exactEntry.IsDir, scope))
                    return exactEntry.RelPath;
            }

            // 2. Филтриране по име или част от пътя в картата
            var matches = entries
                .Where(e => MatchesScope(e.IsDir, scope) &&
                            (e.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                             e.RelPath.Contains(query, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (matches.Count == 0)
            {
                Console.WriteLine($"❌ Няма намерени съвпадения за '{query}'. Опитай с друга дума или въведи 0 за отказ.");
                continue;
            }

            if (matches.Count == 1)
            {
                Console.WriteLine($"   🎯 Намерено: {(matches[0].IsDir ? "📂" : "📄")} {matches[0].RelPath}");
                return matches[0].RelPath;
            }

            Console.WriteLine($"\n   🔎 Намерени {matches.Count} съвпадения за '{query}':");
            int displayLimit = Math.Min(matches.Count, 25);
                       for (int i = 0; i < displayLimit; i++)
            {
                var item = matches[i];
                string icon = item.IsDir ? "📂" : "📄";
                Console.WriteLine($"      {i + 1}. {icon} {item.RelPath}");
            }
            if (matches.Count > displayLimit)
                Console.WriteLine($"      ... и още {matches.Count - displayLimit} (уточни търсенето за по-тесен списък)");

            Console.Write($"   👉 Избери номер (1-{displayLimit}) или 0 за ново търсене / отказ: ");
            string pickStr = (Console.ReadLine() ?? "").Trim();
            if (int.TryParse(pickStr, out int pick) && pick >= 1 && pick <= displayLimit)
                return matches[pick - 1].RelPath;
        }
    }

    private static bool MatchesScope(bool isDir, MapSearchScope scope) =>
        scope == MapSearchScope.All ||
        (scope == MapSearchScope.FilesOnly && !isDir) ||
        (scope == MapSearchScope.FoldersOnly && isDir);

    private static List<(string RelPath, string Name, bool IsDir)> BuildMapIndex(string rootDir, FolderNode? tree)
    {
        var result = new List<(string RelPath, string Name, bool IsDir)>();

        void Traverse(FolderNode node)
        {
            if (node.Depth >= 1 && !string.IsNullOrEmpty(node.RelativePath))
                result.Add((node.RelativePath, node.FolderName, true));

            foreach (var lesson in node.Lessons)
                result.Add((lesson.RelativePath, lesson.FileName, false));

            if (node.Depth >= 1 && !string.IsNullOrEmpty(node.RelativePath))
            {
                string readmeFull = Path.Combine(rootDir, node.RelativePath.Replace('/', Path.DirectorySeparatorChar), "README.md");
                if (File.Exists(readmeFull))
                    result.Add(($"{node.RelativePath}/README.md", "README.md", false));
            }

            foreach (var sub in node.SubFolders)
                Traverse(sub);
        }

        if (tree != null)
        {
            Traverse(tree);
        }
        else
        {
            foreach (var dir in Directory.GetDirectories(rootDir, "*", SearchOption.AllDirectories)
                         .Where(d => !Path.GetFileName(d).StartsWith(".") && !d.Contains("LinkUnifier")))
                result.Add((Path.GetRelativePath(rootDir, dir).Replace('\\', '/'), Path.GetFileName(dir), true));

            foreach (var file in Directory.GetFiles(rootDir, "*.md", SearchOption.AllDirectories)
                         .Where(f => !f.Contains("LinkUnifier")))
                result.Add((Path.GetRelativePath(rootDir, file).Replace('\\', '/'), Path.GetFileName(file), false));
        }

        return result;
    }
}
