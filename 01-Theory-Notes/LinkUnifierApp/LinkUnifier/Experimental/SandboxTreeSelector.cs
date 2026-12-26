//using LinkUnifier.Experimental;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LinkUnifier;

public static class SandboxTreeSelector
{
    public static bool BrowseAndSelect(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, string originalRootNotesDir)
    {
        string projectDir = paths.ProjectDir;
        string toolFolder = Path.GetFileName(projectDir);
        string templateDir = Path.Combine(projectDir, cfg.SandboxFolderName, "TemplateBrokenNotes");
        Directory.CreateDirectory(templateDir);

        var existingDomains = Directory.GetDirectories(templateDir).Select(Path.GetFileName).OrderBy(n => n).ToList();
        if (existingDomains.Count == 0)
        {
            Console.WriteLine();
            Console.WriteLine("ℹ️ В момента Sandbox (TemplateBrokenNotes) е празен — няма заредени папки или файлове.");
            Console.Write("👉 Искаш ли да добавиш папки/файлове от библиотеката сега? (1 -> Да / 0 -> Не): ");
            if ((Console.ReadLine() ?? "").Trim() != "1")
            {
                Console.WriteLine("⏭️ Пропуснато — връщане назад без промени.");
                return false;
            }
        }
        else
        {
            while (true)
            {
                var snap = SandboxAuditPreviewer.MeasureDirectory(templateDir, cfg);
                Console.WriteLine();
                Console.WriteLine($"📋 СПИСЪК 1: ТЕКУЩО НАЛИЧНИ В SANDBOX — Домейни: {snap.Domains} бр. | Папки: {snap.Folders} бр. | Файлове: {snap.MdFiles} бр.");
                for (int i = 0; i < existingDomains.Count; i++)
                {
                    int cnt = Directory.GetFiles(Path.Combine(templateDir, existingDomains[i]!), "*.md", SearchOption.AllDirectories).Length;
                    Console.WriteLine($"  {i + 1,2}. 📁 {existingDomains[i]}/ ({cnt} файла)");
                }
                Console.WriteLine();
                Console.Write("👉 Искаш ли да добавиш още папки/файлове + одит към тях? (1 -> Да / 2 -> Одит / 0 -> Не): ");
                string initChoice = (Console.ReadLine() ?? "").Trim();

                if (initChoice == "2")
                {
                    SandboxAuditPreviewer.PrintSingleDirectoryAudit(templateDir, cfg, "ОДИТ НА ТЕКУЩОТО СЪДЪРЖАНИЕ В SANDBOX");
                    continue;
                }
                if (initChoice != "1")
                {
                    Console.WriteLine("⏭️ Няма направени промени — връщане назад.");
                    return false;
                }
                break;
            }
        }

        string stagingNewOnlyDir = Path.Combine(Path.GetTempPath(), "LinkUnifier_StageNew_" + Guid.NewGuid().ToString("N"));
        string stagingMergedDir = Path.Combine(Path.GetTempPath(), "LinkUnifier_StageMerged_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stagingNewOnlyDir);
        SandboxFolderCopier.CopyDirectoryRecursive(templateDir, stagingMergedDir);

        var sessionAdded = new List<string>();
        bool clearExistingOnCommit = false;
        string currentRel = "";

        try
        {
            while (true)
            {
                var liveSnap = SandboxAuditPreviewer.MeasureDirectory(stagingMergedDir, cfg);
                string currentFull = string.IsNullOrEmpty(currentRel)
                    ? originalRootNotesDir
                    : Path.Combine(originalRootNotesDir, currentRel);

                var subDirs = Directory.GetDirectories(currentFull)
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrEmpty(n) &&
                                !n.Equals(toolFolder, StringComparison.OrdinalIgnoreCase) &&
                                !n.StartsWith(".", StringComparison.OrdinalIgnoreCase) &&
                                !cfg.IgnoredFolders.Contains(n, StringComparer.OrdinalIgnoreCase) &&
                                !Directory.Exists(Path.Combine(stagingMergedDir, currentRel, n!)))
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList()!;

                var files = Directory.GetFiles(currentFull, "*.md")
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrEmpty(n) &&
                                !File.Exists(Path.Combine(stagingMergedDir, currentRel, n!)))
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList()!;

                Console.WriteLine();
                Console.WriteLine("=====================================================================================");
                Console.WriteLine($"➕ ДОБАВЯНЕ В SANDBOX | Текуща папка: /{(string.IsNullOrEmpty(currentRel) ? "(корен)" : currentRel)}");
                Console.WriteLine($"   📊 В момента (предварителен изглед): Домейни: {liveSnap.Domains} бр. | Папки: {liveSnap.Folders} бр. | Файлове: {liveSnap.MdFiles} бр.");
                Console.WriteLine("=====================================================================================");

                var displayAdded = SandboxStagingCommitter.CompactAddedList(sessionAdded, originalRootNotesDir);
                Console.WriteLine($"🆕 СПИСЪК 2 — Новодобавени в тази сесия ({displayAdded.Count} бр.):");
                if (displayAdded.Count == 0)
                    Console.WriteLine("   (все още няма добавени нови елементи)");
                else
                    for (int i = 0; i < displayAdded.Count; i++)
                        Console.WriteLine($"   {i + 1,2}. ✅ {displayAdded[i]}");

                Console.WriteLine();
                Console.WriteLine("📋 СПИСЪК 1 — Налични за избор в тази директория (вече добавените са скрити):");
                int idx = 1;
                var map = new Dictionary<int, (bool IsDir, string Name)>();

                if (subDirs.Count == 0 && files.Count == 0)
                {
                    bool hadAnyOriginal = Directory.EnumerateFileSystemEntries(currentFull).Any();
                    Console.WriteLine(hadAnyOriginal
                        ? "   ℹ️ Тази папка е празна — няма повече файлове за добавяне (всички са вече в списъка)."
                        : "   ℹ️ Тази папка е физически празна — няма файлове или подпапки за добавяне.");
                }
                else
                {
                    foreach (var d in subDirs)
                    {
                        string fullSub = Path.Combine(currentFull, d!);
                        int totalMd = Directory.GetFiles(fullSub, "*.md", SearchOption.AllDirectories).Length;
                        bool isPhysicallyEmpty = !Directory.EnumerateFileSystemEntries(fullSub).Any();
                        string tag = isPhysicallyEmpty ? " (празна папка)" : $" ({totalMd} файла)";
                        Console.WriteLine($"   {idx,2}. 📁 {d}/{tag}");
                        map[idx++] = (true, d!);
                    }
                    foreach (var f in files)
                    {
                        Console.WriteLine($"   {idx,2}. 📄 {f}");
                        map[idx++] = (false, f!);
                    }
                }

                Console.WriteLine();
                Console.WriteLine("-------------------------------------------------------------------------------------");
                Console.WriteLine("  • Въведи НОМЕР на папка (напр. 2), за да влезеш в поддиректорията");
                Console.WriteLine("  • Въведи + и номера (напр. +2 или +1, 3, 4 или +ALL), за да добавиш в сесията");
                if (!string.IsNullOrEmpty(currentRel))
                    Console.WriteLine("  B.  ⬆️  Нагоре с една папка");
                Console.WriteLine("  R.  🧹 Изчисти старите от Sandbox преди нов избор");
                Console.WriteLine("  0.  🔙 Готово (към предварителен одит и потвърждение)");
                Console.WriteLine("-------------------------------------------------------------------------------------");
                Console.Write("👉 Избор: ");

                string input = (Console.ReadLine() ?? "").Trim();
                if (input == "0")
                {
                    if (SandboxStagingCommitter.FinalizeAndCommit(paths, stats, cfg, templateDir, stagingNewOnlyDir, stagingMergedDir, sessionAdded, clearExistingOnCommit, out bool committed))
                        return committed;
                    continue;
                }

                if (input.Equals("B", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(currentRel))
                {
                    int slash = currentRel.LastIndexOf('/');
                    currentRel = slash < 0 ? "" : currentRel[..slash];
                    continue;
                }

                if (input.Equals("R", StringComparison.OrdinalIgnoreCase))
                {
                    clearExistingOnCommit = true;
                    sessionAdded.Clear();
                    Directory.Delete(stagingNewOnlyDir, true);
                    Directory.CreateDirectory(stagingNewOnlyDir);
                    Directory.Delete(stagingMergedDir, true);
                    Directory.CreateDirectory(stagingMergedDir);
                    Console.WriteLine("🧹 Старите елементи са маркирани за изчистване. Започваш начисто!");
                    continue;
                }

                if (input.StartsWith("+"))
                {
                    SandboxStagingCommitter.StageSelection(input[1..].Trim(), map, currentFull, currentRel, originalRootNotesDir, stagingNewOnlyDir, stagingMergedDir, sessionAdded);

                    Console.Write("👉 Искаш ли да добавиш още папки или файлове? (1 -> Да / 0 -> Не, към завършване): ");
                    if ((Console.ReadLine() ?? "").Trim() != "1")
                    {
                        if (SandboxStagingCommitter.FinalizeAndCommit(paths, stats, cfg, templateDir, stagingNewOnlyDir, stagingMergedDir, sessionAdded, clearExistingOnCommit, out bool committed))
                            return committed;
                    }
                    continue;
                }

                if (int.TryParse(input, out int navIdx) && map.TryGetValue(navIdx, out var navItem) && navItem.IsDir)
                    currentRel = string.IsNullOrEmpty(currentRel) ? navItem.Name : $"{currentRel}/{navItem.Name}";
                else
                    Console.WriteLine("⚠️ Въведи номер на папка (напр. 2) за влизане или '+номер' (напр. +2) за добавяне.");
            }
        }
        finally
        {
            if (Directory.Exists(stagingNewOnlyDir)) Directory.Delete(stagingNewOnlyDir, true);
            if (Directory.Exists(stagingMergedDir)) Directory.Delete(stagingMergedDir, true);
        }
    }
}
