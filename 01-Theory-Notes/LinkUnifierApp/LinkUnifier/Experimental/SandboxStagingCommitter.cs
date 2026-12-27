namespace LinkUnifier;

public static class SandboxStagingCommitter
{
    public static void StageSelection(
        string raw,
        Dictionary<int, (bool IsDir, string Name)> map,
        string currentFull,
        string currentRel,
        string originalRootNotesDir,
        string stagingNewOnlyDir,
        string stagingMergedDir,
        List<string> sessionAdded)
    {
        var writer = new ConsoleWriter();
        var chosen = raw.Equals("ALL", StringComparison.OrdinalIgnoreCase)
            ? map.Keys.ToList()
            : raw.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
                 .Select(t => int.TryParse(t, out int n) ? n : -1)
                 .Where(map.ContainsKey)
                 .ToList();

        if (chosen.Count == 0)
        {
            writer.WriteLine("⚠️ Невалидни номера за добавяне.");
            return;
        }

        foreach (int n in chosen)
        {
            var item = map[n];
            string src = Path.Combine(currentFull, item.Name);
            string relPath = string.IsNullOrEmpty(currentRel) ? item.Name : $"{currentRel}/{item.Name}";

            CopyParentReadmes(originalRootNotesDir, stagingNewOnlyDir, currentRel);
            CopyParentReadmes(originalRootNotesDir, stagingMergedDir, currentRel);

            if (item.IsDir)
            {
                SandboxFolderCopier.CopyDirectoryRecursive(src, Path.Combine(stagingNewOnlyDir, relPath));
                SandboxFolderCopier.CopyDirectoryRecursive(src, Path.Combine(stagingMergedDir, relPath));
                sessionAdded.Add(relPath + "/");
            }
            else
            {
                string dst1 = Path.Combine(stagingNewOnlyDir, relPath);
                string dst2 = Path.Combine(stagingMergedDir, relPath);
                Directory.CreateDirectory(Path.GetDirectoryName(dst1)!);
                Directory.CreateDirectory(Path.GetDirectoryName(dst2)!);
                File.Copy(src, dst1, true);
                File.Copy(src, dst2, true);
                sessionAdded.Add(relPath);
            }
            writer.WriteLine($"  ✅ Добавено в сесията: {relPath}");
        }
    }

    public static List<string> CompactAddedList(List<string> rawEntries, string originalRoot)
    {
        var result = new List<string>(rawEntries);
        var fileGroups = result
            .Where(e => !e.EndsWith("/") && e.Contains('/'))
            .GroupBy(e => e[..e.LastIndexOf('/')])
            .ToList();

        foreach (var grp in fileGroups)
        {
            string folderRel = grp.Key;
            string fullFolder = Path.Combine(originalRoot, folderRel);
            if (!Directory.Exists(fullFolder)) continue;

            var allFolderMd = Directory.GetFiles(fullFolder, "*.md")
                .Select(f => $"{folderRel}/{Path.GetFileName(f)}")
                .ToList();

            if (allFolderMd.Count > 1 && allFolderMd.All(f => result.Contains(f, StringComparer.OrdinalIgnoreCase)))
            {
                result.RemoveAll(f => allFolderMd.Contains(f, StringComparer.OrdinalIgnoreCase));
                result.Add($"{folderRel}/ (всички {allFolderMd.Count} файла)");
            }
        }

        return result;
    }

    public static bool FinalizeAndCommit(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        string templateDir,
        string stagingNewOnlyDir,
        string stagingMergedDir,
        List<string> sessionAdded,
        bool clearExisting,
        out bool committed)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        committed = false;
        if (sessionAdded.Count == 0 && !clearExisting)
        {
            writer.WriteLine("ℹ️ Няма направени нови промени в сесията. Изход.");
            return true;
        }

        var currentSnap = SandboxAuditPreviewer.MeasureDirectory(templateDir, cfg);
        var newOnlySnap = SandboxAuditPreviewer.MeasureDirectory(stagingNewOnlyDir, cfg);
        var projectedSnap = SandboxAuditPreviewer.MeasureDirectory(stagingMergedDir, cfg);

        string subtitle = clearExisting
            ? $"Избрани нови: {sessionAdded.Count} бр. (Режим R: старите се изчистват)"
            : $"Избрани нови: {sessionAdded.Count} бр.";

        SandboxAuditPreviewer.PrintComparisonTable(
            currentSnap,
            newOnlySnap,
            projectedSnap,
            "Новодобавени (бр/здраве)",
            subtitle);

        writer.WriteLine("👉 Полезни ли са тези файлове за теста — да ги приемем и запишем?");
        writer.Write("   (1 -> Да, приеми и запиши / 2 -> Върни ме да добавя/махна още / 0 -> Не, отхвърли промените): ");
        string decision = (reader.ReadLine() ?? "").Trim();

        if (decision == "2") return false;

        if (decision != "1")
        {
            writer.WriteLine("↩️ Промените са отхвърлени! Старото съдържание на Sandbox е запазено непокътнато.");
            return true;
        }

        writer.Write("⚠️ ПРЕДУПРЕЖДЕНИЕ: Потвърждаваш ли окончателния запис в TemplateBrokenNotes и ActiveNotes? (1 -> Да, запази / 0 -> Не, отказ): ");
        if ((reader.ReadLine() ?? "").Trim() != "1")
        {
            writer.WriteLine("↩️ Записът е отменен! Старото съдържание остава.");
            return true;
        }

        if (Directory.Exists(templateDir)) Directory.Delete(templateDir, true);
        SandboxFolderCopier.CopyDirectoryRecursive(stagingMergedDir, templateDir);
        SandboxFolderCopier.ResetActiveNotesFromTemplate(paths.ProjectDir, cfg, silent: false);

        writer.WriteLine("🔄 Стартиране на цялостен одит и обновяване на отчетите в Sandbox/reports/...");
        stats.Reset();
        LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
        MenuDispatcher.SaveAll(paths, stats, cfg);
        writer.WriteLine("✅ Готово! Всички файлове са записани и цялостният одит в Sandbox/reports/ е обновен.");
        committed = true;
        return true;
    }

    private static void CopyParentReadmes(string sourceRoot, string targetRoot, string relFolder)
    {
        if (string.IsNullOrEmpty(relFolder)) return;
        string walk = "";
        foreach (var part in relFolder.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            walk = string.IsNullOrEmpty(walk) ? part : $"{walk}/{part}";
            string srcReadme = Path.Combine(sourceRoot, walk, "README.md");
            string dstReadme = Path.Combine(targetRoot, walk, "README.md");
            if (File.Exists(srcReadme) && !File.Exists(dstReadme))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dstReadme)!);
                File.Copy(srcReadme, dstReadme, overwrite: false);
            }
        }
    }
}
