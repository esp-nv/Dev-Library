//using LinkUnifier.Experimental;
namespace LinkUnifier;

public static class SandboxTreeSelector
{
    public static bool BrowseAndSelect(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg, string originalRootNotesDir)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        string projectDir = paths.ProjectDir;
        string toolFolder = Path.GetFileName(projectDir);
        string templateDir = Path.Combine(projectDir, cfg.SandboxFolderName, "TemplateBrokenNotes");
        Directory.CreateDirectory(templateDir);

        var existingDomains = Directory.GetDirectories(templateDir).Select(Path.GetFileName).OrderBy(n => n).ToList();
        if (existingDomains.Count == 0)
        {
            writer.WriteLine();
            writer.WriteLine("ℹ️ В момента Sandbox (TemplateBrokenNotes) е празен — няма заредени папки или файлове.");
            writer.Write("👉 Искаш ли да добавиш папки/файлове от библиотеката сега? (1 -> Да / 0 -> Не): ");
            if ((reader.ReadLine() ?? "").Trim() != "1")
            {
                writer.WriteLine("⏭️ Пропуснато — връщане назад без промени.");
                return false;
            }
        }
        else
        {
            while (true)
            {
                var snap = SandboxAuditPreviewer.MeasureDirectory(templateDir, cfg);
                writer.WriteLine();
                writer.WriteLine($"📋 СПИСЪК 1: ТЕКУЩО НАЛИЧНИ В SANDBOX — Домейни: {snap.Domains} бр. | Папки: {snap.Folders} бр. | Файлове: {snap.MdFiles} бр.");
                for (int i = 0; i < existingDomains.Count; i++)
                {
                    int cnt = Directory.GetFiles(Path.Combine(templateDir, existingDomains[i]!), "*.md", SearchOption.AllDirectories).Length;
                    writer.WriteLine($"  {i + 1,2}. 📁 {existingDomains[i]}/ ({cnt} файла)");
                }
                writer.WriteLine();
                writer.Write("👉 Искаш ли да добавиш още папки/файлове + одит към тях? (1 -> Да / 2 -> Одит / 0 -> Не): ");
                string initChoice = (reader.ReadLine() ?? "").Trim();

                if (initChoice == "2")
                {
                    SandboxAuditPreviewer.PrintSingleDirectoryAudit(templateDir, cfg, "ОДИТ НА ТЕКУЩОТО СЪДЪРЖАНИЕ В SANDBOX");
                    continue;
                }
                if (initChoice != "1")
                {
                    writer.WriteLine("⏭️ Няма направени промени — връщане назад.");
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

                writer.WriteLine();
                writer.WriteLine("=====================================================================================");
                writer.WriteLine($"➕ ДОБАВЯНЕ В SANDBOX | Текуща папка: /{(string.IsNullOrEmpty(currentRel) ? "(корен)" : currentRel)}");
                writer.WriteLine($"   📊 В момента (предварителен изглед): Домейни: {liveSnap.Domains} бр. | Папки: {liveSnap.Folders} бр. | Файлове: {liveSnap.MdFiles} бр.");
                writer.WriteLine("=====================================================================================");

                var displayAdded = SandboxStagingCommitter.CompactAddedList(sessionAdded, originalRootNotesDir);
                writer.WriteLine($"🆕 СПИСЪК 2 — Новодобавени в тази сесия ({displayAdded.Count} бр.):");
                if (displayAdded.Count == 0)
                    writer.WriteLine("   (все още няма добавени нови елементи)");
                else
                    for (int i = 0; i < displayAdded.Count; i++)
                        writer.WriteLine($"   {i + 1,2}. ✅ {displayAdded[i]}");

                writer.WriteLine();
                writer.WriteLine("📋 СПИСЪК 1 — Налични за избор в тази директория (вече добавените са скрити):");
                int idx = 1;
                var map = new Dictionary<int, (bool IsDir, string Name)>();

                if (subDirs.Count == 0 && files.Count == 0)
                {
                    bool hadAnyOriginal = Directory.EnumerateFileSystemEntries(currentFull).Any();
                    writer.WriteLine(hadAnyOriginal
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
                        writer.WriteLine($"   {idx,2}. 📁 {d}/{tag}");
                        map[idx++] = (true, d!);
                    }
                    foreach (var f in files)
                    {
                        writer.WriteLine($"   {idx,2}. 📄 {f}");
                        map[idx++] = (false, f!);
                    }
                }

                writer.WriteLine();
                writer.WriteLine("-------------------------------------------------------------------------------------");
                writer.WriteLine("  • Въведи НОМЕР на папка (напр. 2), за да влезеш в поддиректорията");
                writer.WriteLine("  • Въведи + и номера (напр. +2 или +1, 3, 4 или +ALL), за да добавиш в сесията");
                if (!string.IsNullOrEmpty(currentRel))
                    writer.WriteLine("  B.  ⬆️  Нагоре с една папка");
                writer.WriteLine("  R.  🧹 Изчисти старите от Sandbox преди нов избор");
                writer.WriteLine("  0.  🔙 Готово (към предварителен одит и потвърждение)");
                writer.WriteLine("-------------------------------------------------------------------------------------");
                writer.Write("👉 Избор: ");

                string input = (reader.ReadLine() ?? "").Trim();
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
                    writer.WriteLine("🧹 Старите елементи са маркирани за изчистване. Започваш начисто!");
                    continue;
                }
                if (input.StartsWith("+"))
                {
                    SandboxStagingCommitter.StageSelection(input[1..].Trim(), map, currentFull, currentRel, originalRootNotesDir, stagingNewOnlyDir, stagingMergedDir, sessionAdded);

                    writer.Write("👉 Искаш ли да добавиш още папки или файлове? (1 -> Да / 0 -> Не, към завършване): ");
                    if ((reader.ReadLine() ?? "").Trim() != "1")
                    {
                        if (SandboxStagingCommitter.FinalizeAndCommit(paths, stats, cfg, templateDir, stagingNewOnlyDir, stagingMergedDir, sessionAdded, clearExistingOnCommit, out bool committed))
                            return committed;
                    }
                    continue;
                }

                if (int.TryParse(input, out int navIdx) && map.TryGetValue(navIdx, out var navItem) && navItem.IsDir)
                    currentRel = string.IsNullOrEmpty(currentRel) ? navItem.Name : $"{currentRel}/{navItem.Name}";
                else
                    writer.WriteLine("⚠️ Въведи номер на папка (напр. 2) за влизане или '+номер' (напр. +2) за добавяне.");
            }
        }
        finally
        {
            if (Directory.Exists(stagingNewOnlyDir)) Directory.Delete(stagingNewOnlyDir, true);
            if (Directory.Exists(stagingMergedDir)) Directory.Delete(stagingMergedDir, true);
        }
    }
}
