namespace LinkUnifier;

public static class SandboxCustomDropInService
{
    public static string GetCustomDropInDir(string projectDir, LinkUnifierConfig cfg) =>
        Path.Combine(projectDir, cfg.SandboxFolderName, "CustomDropIn");

    public static void RescanAuditAndInclude(string projectDir, LinkUnifierConfig cfg)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        string customDir = GetCustomDropInDir(projectDir, cfg);
        string templateDir = Path.Combine(projectDir, cfg.SandboxFolderName, "TemplateBrokenNotes");
        Directory.CreateDirectory(customDir);
        Directory.CreateDirectory(templateDir);

        if (!Directory.EnumerateFileSystemEntries(customDir).Any())
        {
            writer.WriteLine();
            writer.WriteLine("⚠️ Папката CustomDropIn все още е празна!");
            writer.WriteLine($"👉 Сложи вътре твоите папки или .md файлове в: {customDir}");
            writer.WriteLine("   След това пусни тази опция отново, за да ги сканирам и включа в теста.");
            return;
        }

        var history = SandboxStagingRegistry.Load(projectDir, cfg);
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        // Предварително описваме всички файлове и папки в CustomDropIn за JSON журнала
        foreach (var entry in Directory.EnumerateFileSystemEntries(customDir, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(customDir, entry).Replace('\\', '/');
            SandboxStagingRegistry.InspectItem(entry, rel, templateDir, history);
        }
        SandboxStagingRegistry.Save(projectDir, cfg, history);

        string stagingNewOnlyDir = Path.Combine(Path.GetTempPath(), "LinkUnifier_CustomNew_" + Guid.NewGuid().ToString("N"));
        string stagingMergedDir = Path.Combine(Path.GetTempPath(), "LinkUnifier_CustomMerged_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stagingNewOnlyDir);
        SandboxFolderCopier.CopyDirectoryRecursive(templateDir, stagingMergedDir);

        var acceptedSourceRelPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var acceptedDisplay = new List<string>();
        string currentRel = "";

        try
        {
            while (true)
            {
                string currentFull = string.IsNullOrEmpty(currentRel)
                    ? customDir
                    : Path.Combine(customDir, currentRel);

                if (!Directory.Exists(currentFull))
                {
                    currentRel = "";
                    currentFull = customDir;
                }

                var subDirs = Directory.GetDirectories(currentFull)
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrEmpty(n))
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList()!;

                var files = Directory.GetFiles(currentFull)
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrEmpty(n))
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList()!;

                writer.WriteLine();
                writer.WriteLine("=========================================================================================================");
                writer.WriteLine($"📥 CUSTOM DROP-IN МЕНИДЖЪР | Текуща папка: /{(string.IsNullOrEmpty(currentRel) ? "(корен)" : currentRel)}");
                writer.WriteLine($"   📄 JSON история: {SandboxStagingRegistry.GetRegistryPath(projectDir, cfg)}");
                writer.WriteLine("=========================================================================================================");
                writer.WriteLine($"✅ СПИСЪК 2 — Избрани за добавяне към Sandbox ({acceptedDisplay.Count} бр.):");
                if (acceptedDisplay.Count == 0)
                    writer.WriteLine("   (все още няма избрани файлове/папки)");
                else
                    for (int i = 0; i < acceptedDisplay.Count; i++)
                        writer.WriteLine($"   {i + 1,2}. {acceptedDisplay[i]}");

                writer.WriteLine();
                writer.WriteLine("📋 СПИСЪК 1 — Налични в CustomDropIn (със статус и метаданни):");

                int idx = 1;
                var map = new Dictionary<int, (bool IsDir, string Name, string RelPath, StagingItemRecord Info)>();

                foreach (var d in subDirs)
                {
                    string rel = string.IsNullOrEmpty(currentRel) ? d! : $"{currentRel}/{d}";
                    var info = SandboxStagingRegistry.InspectItem(Path.Combine(currentFull, d!), rel, templateDir, history);
                    string mark = acceptedSourceRelPaths.Contains(rel) ? " [ИЗБРАН]" : "";
                    writer.WriteLine($"   {idx,2}. 📁 {d}/ — [{info.Status}]{mark}");
                    writer.WriteLine($"       🕒 Създ: {info.CreatedAt} | Пром: {info.ModifiedAt} | Размер: {info.SizeFormatted}");
                    map[idx++] = (true, d!, rel, info);
                }

                foreach (var f in files)
                {
                    string rel = string.IsNullOrEmpty(currentRel) ? f! : $"{currentRel}/{f}";
                    var info = SandboxStagingRegistry.InspectItem(Path.Combine(currentFull, f!), rel, templateDir, history);
                    string mark = acceptedSourceRelPaths.Contains(rel) ? " [ИЗБРАН]" : "";
                    string rejNote = !string.IsNullOrEmpty(info.RejectedAt) ? $" (отхв. на {info.RejectedAt})" : "";
                    writer.WriteLine($"   {idx,2}. 📄 {f} — [{info.Status}]{rejNote}{mark}");
                    writer.WriteLine($"       🕒 Създ: {info.CreatedAt} | Пром: {info.ModifiedAt} | Размер: {info.SizeFormatted}");
                    map[idx++] = (false, f!, rel, info);
                }

                writer.WriteLine();
                writer.WriteLine("---------------------------------------------------------------------------------------------------------");
                writer.WriteLine("  • Въведи НОМЕР на папка (напр. 1), за да влезеш в нея");
                writer.WriteLine("  • Въведи + и номера (напр. +2 или +1,3 или +ALL), за да избереш за добавяне");
                if (!string.IsNullOrEmpty(currentRel))
                    writer.WriteLine("  B.  ⬆️  Нагоре с една папка");
                writer.WriteLine("  0.  🔙 Готово (към предварителен одит, запис и почистване на CustomDropIn)");
                writer.WriteLine("---------------------------------------------------------------------------------------------------------");
                writer.Write("👉 Избор: ");

                string input = (reader.ReadLine() ?? "").Trim();
                if (input == "0")
                    break;

                if (input.Equals("B", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(currentRel))
                {
                    int slash = currentRel.LastIndexOf('/');
                    currentRel = slash < 0 ? "" : currentRel[..slash];
                    continue;
                }

                if (input.StartsWith("+"))
                {
                    string raw = input[1..].Trim();
                    var chosen = raw.Equals("ALL", StringComparison.OrdinalIgnoreCase)
                        ? map.Keys.ToList()
                        : raw.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
                             .Select(t => int.TryParse(t, out int n) ? n : -1)
                             .Where(map.ContainsKey)
                             .ToList();

                    foreach (int n in chosen)
                    {
                        var item = map[n];
                        string srcFull = Path.Combine(currentFull, item.Name);
                        StageCustomItem(srcFull, item.RelPath, item.IsDir, item.Info, stagingNewOnlyDir, stagingMergedDir, acceptedSourceRelPaths, acceptedDisplay, history, reader, writer);
                    }
                    SandboxStagingRegistry.Save(projectDir, cfg, history);
                    continue;
                }

                if (int.TryParse(input, out int navIdx) && map.TryGetValue(navIdx, out var navItem) && navItem.IsDir)
                    currentRel = navItem.RelPath;
                else
                    writer.WriteLine("⚠️ Въведи номер на папка за влизане или '+номер' за избор.");
            }

            // Финализиране: ако има избрани елементи -> сравнителен одит и запис
            if (acceptedSourceRelPaths.Count > 0)
            {
                var currentSnap = SandboxAuditPreviewer.MeasureDirectory(templateDir, cfg);
                var newOnlySnap = SandboxAuditPreviewer.MeasureDirectory(stagingNewOnlyDir, cfg);
                var projectedSnap = SandboxAuditPreviewer.MeasureDirectory(stagingMergedDir, cfg);

                SandboxAuditPreviewer.PrintComparisonTable(
                    currentSnap,
                    newOnlySnap,
                    projectedSnap,
                    "От CustomDropIn (бр/здраве)",
                    $"Избрани от CustomDropIn: {acceptedSourceRelPaths.Count} бр.");

                if (UserConfirmHelper.AskYesNo("👉 Потвърждаваш ли добавянето на избраните в TemplateBrokenNotes + ActiveNotes?") == ConfirmAnswer.Yes)
                {
                    if (Directory.Exists(templateDir)) Directory.Delete(templateDir, true);
                    SandboxFolderCopier.CopyDirectoryRecursive(stagingMergedDir, templateDir);
                    SandboxFolderCopier.ResetActiveNotesFromTemplate(projectDir, cfg, silent: false);
                    writer.WriteLine("✅ Избраните файлове и папки са добавени в активния тест!");

                    // Обновяваме статуса в JSON журнала веднага след записа (вече са ЕДНАКЪВ спрямо TemplateBrokenNotes)
                    foreach (var rel in acceptedSourceRelPaths)
                    {
                        string srcPath = Path.Combine(customDir, rel);
                        if (File.Exists(srcPath) || Directory.Exists(srcPath))
                            SandboxStagingRegistry.InspectItem(srcPath, rel, templateDir, history);
                    }

                    if (UserConfirmHelper.AskYesNo("🗑️ Да изтрия ли вече добавените елементи от CustomDropIn?") == ConfirmAnswer.Yes)
                    {
                        foreach (var rel in acceptedSourceRelPaths.OrderByDescending(r => r.Length))
                        {
                            string p = Path.Combine(customDir, rel);
                            if (File.Exists(p)) File.Delete(p);
                            else if (Directory.Exists(p) && !Directory.EnumerateFileSystemEntries(p).Any()) Directory.Delete(p);
                        }
                        CleanupEmptySubdirs(customDir);
                        writer.WriteLine("🧹 Добавените елементи са изчистени от CustomDropIn.");
                    }
                }
                else
                {
                    // Потребителят се е отказал от добавянето -> маркираме ги като отхвърлени
                    foreach (var rel in acceptedSourceRelPaths)
                    {
                        if (history.TryGetValue(rel, out var rec))
                        {
                            rec.RejectedAt = now;
                            rec.Status = "ОТХВЪРЛЕН ПРИ ПРЕДИШНА ПРОВЕРКА";
                        }
                    }
                }
            }

            // Проверка за останали неизбрани файлове в CustomDropIn
            var remainingEntries = Directory.Exists(customDir)
                ? Directory.EnumerateFileSystemEntries(customDir, "*", SearchOption.AllDirectories).ToList()
                : new List<string>();

            if (remainingEntries.Count > 0)
            {
                writer.WriteLine();
                writer.WriteLine($"ℹ️ В CustomDropIn остават {remainingEntries.Count} неизбрани елемента.");
                if (UserConfirmHelper.AskYesNo("🗑️ Да изтрия ли останалите елементи от CustomDropIn (0 = Запази ги със статус 'Отхвърлен при предишна проверка')?") == ConfirmAnswer.Yes)
                {
                    foreach (var entry in remainingEntries)
                    {
                        string rel = Path.GetRelativePath(customDir, entry).Replace('\\', '/');
                        if (history.TryGetValue(rel, out var rec))
                        {
                            rec.RejectedAt = now;
                            rec.Status = "ОТХВЪРЛЕН ПРИ ПРЕДИШНА ПРОВЕРКА";
                        }
                    }

                    foreach (var file in Directory.GetFiles(customDir))
                        File.Delete(file);
                    foreach (var dir in Directory.GetDirectories(customDir))
                        Directory.Delete(dir, true);

                    Directory.CreateDirectory(customDir);
                    writer.WriteLine("🧹 Всички файлове и подпапки в CustomDropIn са изтрити (папката остава празна).");
                }
                else
                {
                    foreach (var entry in remainingEntries)
                    {
                        string rel = Path.GetRelativePath(customDir, entry).Replace('\\', '/');
                        if (history.TryGetValue(rel, out var rec))
                        {
                            rec.RejectedAt = now;
                            rec.Status = "ОТХВЪРЛЕН ПРИ ПРЕДИШНА ПРОВЕРКА";
                        }
                    }
                    writer.WriteLine("📝 Останалите елементи са запазени в CustomDropIn и маркирани като [ОТХВЪРЛЕН ПРИ ПРЕДИШНА ПРОВЕРКА].");
                }
            }

            SandboxStagingRegistry.Save(projectDir, cfg, history);
        }
        finally
        {
            if (Directory.Exists(stagingNewOnlyDir)) Directory.Delete(stagingNewOnlyDir, true);
            if (Directory.Exists(stagingMergedDir)) Directory.Delete(stagingMergedDir, true);
        }
    }

    private static void StageCustomItem(
        string srcFull,
        string relPath,
        bool isDir,
        StagingItemRecord info,
        string stagingNewOnlyDir,
        string stagingMergedDir,
        HashSet<string> acceptedSourceRelPaths,
        List<string> acceptedDisplay,
        Dictionary<string, StagingItemRecord> history,
        ConsoleReader reader,
        ConsoleWriter writer)
    {
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        if (isDir)
        {
            SandboxFolderCopier.CopyDirectoryRecursive(srcFull, Path.Combine(stagingNewOnlyDir, relPath));
            SandboxFolderCopier.CopyDirectoryRecursive(srcFull, Path.Combine(stagingMergedDir, relPath));
            acceptedSourceRelPaths.Add(relPath);
            acceptedDisplay.Add($"📁 {relPath}/ [{info.Status}]");
            info.ImportedAt = now;
            info.ImportedAs = relPath + "/";
            info.RejectedAt = null;
            return;
        }

        string dstNew = Path.Combine(stagingNewOnlyDir, relPath);
        string dstMerged = Path.Combine(stagingMergedDir, relPath);
        Directory.CreateDirectory(Path.GetDirectoryName(dstNew)!);
        Directory.CreateDirectory(Path.GetDirectoryName(dstMerged)!);

        if (info.Status is "ЕДНАКЪВ" or "РАЗЛИЧЕН")
        {
            writer.WriteLine();
            writer.WriteLine($"⚠️ Файлът '{relPath}' вече съществува в Sandbox със статус [{info.Status}]!");
            writer.WriteLine("   1. Запази и двата варианта (добавя автоматичен номер, напр. file (2).md)");
            writer.WriteLine("   2. Презапиши съществуващия файл в Sandbox");
            writer.WriteLine("   0. Пропусни този файл");
            writer.Write("👉 Избор [0-2]: ");
            string mode = (reader.ReadLine() ?? "").Trim();

            if (mode == "1")
            {
                string numberedMerged = SandboxStagingRegistry.GetUniqueNumberedPath(dstMerged);
                string numberedRel = Path.GetRelativePath(stagingMergedDir, numberedMerged).Replace('\\', '/');
                string numberedNew = Path.Combine(stagingNewOnlyDir, numberedRel);
                Directory.CreateDirectory(Path.GetDirectoryName(numberedNew)!);

                File.Copy(srcFull, numberedNew, true);
                File.Copy(srcFull, numberedMerged, true);

                acceptedSourceRelPaths.Add(relPath);
                acceptedDisplay.Add($"📄 {relPath} -> {numberedRel} [НОМЕРИРАН]");
                info.ImportedAt = now;
                info.ImportedAs = numberedRel;
                info.RejectedAt = null;
            }
            else if (mode == "2")
            {
                File.Copy(srcFull, dstNew, true);
                File.Copy(srcFull, dstMerged, true);
                acceptedSourceRelPaths.Add(relPath);
                acceptedDisplay.Add($"📄 {relPath} [ПРЕЗАПИСАН]");
                info.ImportedAt = now;
                info.ImportedAs = relPath;
                info.RejectedAt = null;
            }
            else
            {
                info.RejectedAt = now;
                info.Status = "ОТХВЪРЛЕН ПРИ ПРЕДИШНА ПРОВЕРКА";
                writer.WriteLine($"   ⏭️ Пропуснат: {relPath}");
            }
        }
        else
        {
            File.Copy(srcFull, dstNew, true);
            File.Copy(srcFull, dstMerged, true);
            acceptedSourceRelPaths.Add(relPath);
            acceptedDisplay.Add($"📄 {relPath} [{info.Status}]");
            info.ImportedAt = now;
            info.ImportedAs = relPath;
            info.RejectedAt = null;
        }
    }

    private static void CleanupEmptySubdirs(string rootDir)
    {
        foreach (var dir in Directory.GetDirectories(rootDir, "*", SearchOption.AllDirectories)
            .OrderByDescending(d => d.Length))
        {
            if (!Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
        }
    }
}
