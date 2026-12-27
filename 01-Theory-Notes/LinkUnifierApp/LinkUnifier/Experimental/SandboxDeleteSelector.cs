namespace LinkUnifier;

public static class SandboxDeleteSelector
{
    public static bool BrowseAndDelete(AppContextPaths paths, AuditStats stats, LinkUnifierConfig cfg)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        string templateDir = Path.Combine(paths.ProjectDir, cfg.SandboxFolderName, "TemplateBrokenNotes");
        Directory.CreateDirectory(templateDir);

        if (!Directory.EnumerateFileSystemEntries(templateDir).Any())
        {
            writer.WriteLine();
            writer.WriteLine("ℹ️ Sandbox (TemplateBrokenNotes) е празен — няма какво да се изтрие.");
            return false;
        }

        string stagingRemainingDir = Path.Combine(Path.GetTempPath(), "LinkUnifier_DelRem_" + Guid.NewGuid().ToString("N"));
        string stagingDeletedDir = Path.Combine(Path.GetTempPath(), "LinkUnifier_DelBin_" + Guid.NewGuid().ToString("N"));
        SandboxFolderCopier.CopyDirectoryRecursive(templateDir, stagingRemainingDir);
        Directory.CreateDirectory(stagingDeletedDir);

        var sessionDeleted = new List<string>();
        string currentRel = "";

        try
        {
            while (true)
            {
                var remSnap = SandboxAuditPreviewer.MeasureDirectory(stagingRemainingDir, cfg);
                string currentFull = string.IsNullOrEmpty(currentRel)
                    ? stagingRemainingDir
                    : Path.Combine(stagingRemainingDir, currentRel);

                if (!Directory.Exists(currentFull))
                {
                    currentRel = "";
                    currentFull = stagingRemainingDir;
                }

                var subDirs = Directory.GetDirectories(currentFull).Select(Path.GetFileName).OrderBy(n => n).ToList()!;
                var files = Directory.GetFiles(currentFull, "*.md").Select(Path.GetFileName).OrderBy(n => n).ToList()!;

                writer.WriteLine();
                writer.WriteLine("=====================================================================================");
                writer.WriteLine($"🗑️  ИЗТРИВАНЕ ОТ SANDBOX | Текуща папка: /{(string.IsNullOrEmpty(currentRel) ? "(корен)" : currentRel)}");
                writer.WriteLine($"   📊 Оставащи в Sandbox (предварителен изглед): Домейни: {remSnap.Domains} бр. | Папки: {remSnap.Folders} бр. | Файлове: {remSnap.MdFiles} бр.");
                writer.WriteLine("=====================================================================================");
                writer.WriteLine($"🗑️  СПИСЪК 2 — Маркирани за изтриване в тази сесия ({sessionDeleted.Count} бр.):");
                if (sessionDeleted.Count == 0)
                    writer.WriteLine("   (все още няма изтрити елементи)");
                else
                    for (int i = 0; i < sessionDeleted.Count; i++)
                        writer.WriteLine($"   {i + 1,2}. ❌ {sessionDeleted[i]}");

                writer.WriteLine();
                writer.WriteLine("📋 СПИСЪК 1 — Налични в Sandbox за избор:");
                int idx = 1;
                var map = new Dictionary<int, (bool IsDir, string Name)>();
                foreach (var d in subDirs)
                {
                    writer.WriteLine($"   {idx,2}. 📁 {d}/");
                    map[idx++] = (true, d!);
                }
                foreach (var f in files)
                {
                    writer.WriteLine($"   {idx,2}. 📄 {f}");
                    map[idx++] = (false, f!);
                }

                writer.WriteLine();
                writer.WriteLine("-------------------------------------------------------------------------------------");
                writer.WriteLine("  • Въведи НОМЕР на папка (напр. 2), за да влезеш в нея");
                writer.WriteLine("  • Въведи НОМЕР на файл (напр. 10) или -номер на папка/файл (напр. -2 или 1, 3, 10), за да го изтриеш");
                if (!string.IsNullOrEmpty(currentRel))
                    writer.WriteLine("  B.  ⬆️  Нагоре с една папка");
                writer.WriteLine("  R.  🧹 Маркирай ВСИЧКО за изтриване");
                writer.WriteLine("  0.  🔙 Готово (към предварителен одит и потвърждение)");
                writer.WriteLine("-------------------------------------------------------------------------------------");
                writer.Write("👉 Избор: ");

                string input = (reader.ReadLine() ?? "").Trim();
                if (input == "0")
                {
                    if (CommitDelete(paths, stats, cfg, templateDir, stagingRemainingDir, stagingDeletedDir, sessionDeleted, reader, writer, out bool committed))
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
                    SandboxFolderCopier.CopyDirectoryRecursive(stagingRemainingDir, stagingDeletedDir);
                    Directory.Delete(stagingRemainingDir, true);
                    Directory.CreateDirectory(stagingRemainingDir);
                    sessionDeleted.Add("(ВСИЧКИ ПАПКИ И ФАЙЛОВЕ В SANDBOX)");
                    currentRel = "";
                    writer.WriteLine("🧹 Всичко е маркирано за изтриване!");
                    continue;
                }

                // 1) Ако е едно число и сочи към ПАПКА -> влизаме в папката
                if (int.TryParse(input, out int singleNum) && map.TryGetValue(singleNum, out var singleItem) && singleItem.IsDir)
                {
                    currentRel = string.IsNullOrEmpty(currentRel) ? singleItem.Name : $"{currentRel}/{singleItem.Name}";
                    continue;
                }

                // 2) Всички останали числа (напр. "10", "1, 3, 10", "-2", "-1, 3") -> маркираме за изтриване!
                string cleanNumbers = input.StartsWith("-") ? input[1..] : input;
                var chosen = cleanNumbers.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => int.TryParse(t.TrimStart('-'), out int n) ? n : -1)
                    .Where(map.ContainsKey)
                    .Distinct()
                    .ToList();

                if (chosen.Count > 0)
                {
                    foreach (int n in chosen)
                    {
                        var item = map[n];
                        string target = Path.Combine(currentFull, item.Name);
                        string relPath = string.IsNullOrEmpty(currentRel) ? item.Name : $"{currentRel}/{item.Name}";

                        if (item.IsDir && Directory.Exists(target))
                        {
                            SandboxFolderCopier.CopyDirectoryRecursive(target, Path.Combine(stagingDeletedDir, relPath));
                            Directory.Delete(target, true);
                            sessionDeleted.Add(relPath + "/");
                        }
                        else if (!item.IsDir && File.Exists(target))
                        {
                            string delDest = Path.Combine(stagingDeletedDir, relPath);
                            Directory.CreateDirectory(Path.GetDirectoryName(delDest)!);
                            File.Copy(target, delDest, true);
                            File.Delete(target);
                            sessionDeleted.Add(relPath);
                        }
                        writer.WriteLine($"  ❌ Маркирано за изтриване: {relPath}");
                    }

                    writer.Write("👉 Искаш ли да изтриеш още папки или файлове? (1 -> Да / 0 -> Не, към завършване): ");
                    if ((reader.ReadLine() ?? "").Trim() != "1")
                    {
                        if (CommitDelete(paths, stats, cfg, templateDir, stagingRemainingDir, stagingDeletedDir, sessionDeleted, reader, writer, out bool committed))
                            return committed;
                    }
                    continue;
                }

                writer.WriteLine("⚠️ Невалиден избор. Въведи номер на папка за влизане или номер на файл / '-номер' за изтриване.");
            }
        }
        finally
        {
            if (Directory.Exists(stagingRemainingDir)) Directory.Delete(stagingRemainingDir, true);
            if (Directory.Exists(stagingDeletedDir)) Directory.Delete(stagingDeletedDir, true);
        }
    }

    private static bool CommitDelete(
        AppContextPaths paths,
        AuditStats stats,
        LinkUnifierConfig cfg,
        string templateDir,
        string stagingRemainingDir,
        string stagingDeletedDir,
        List<string> sessionDeleted,
        ConsoleReader reader,
        ConsoleWriter writer,
        out bool committed)
    {
        committed = false;
        if (sessionDeleted.Count == 0)
        {
            writer.WriteLine("ℹ️ Няма изтрити елементи в сесията. Изход.");
            return true;
        }

        var currentSnap = SandboxAuditPreviewer.MeasureDirectory(templateDir, cfg);
        var deletedSnap = SandboxAuditPreviewer.MeasureDirectory(stagingDeletedDir, cfg);
        var remainingSnap = SandboxAuditPreviewer.MeasureDirectory(stagingRemainingDir, cfg);

        SandboxAuditPreviewer.PrintComparisonTable(
            currentSnap,
            deletedSnap,
            remainingSnap,
            "За изтриване (бр/здраве)",
            $"Маркирани за изтриване: {sessionDeleted.Count} бр.");

        writer.WriteLine("⚠️ ЗАДЪЛЖИТЕЛНО ПРЕДУПРЕЖДЕНИЕ ЗА ИЗТРИВАНЕ:");
        foreach (var d in sessionDeleted)
            writer.WriteLine($"   - {d}");
        writer.Write("👉 Потвърждаваш ли изтриването? (1 -> Да, изтрий и запази / 2 -> Върни ме в сесията / 0 -> Не, отхвърли и върни старото): ");

        string decision = (reader.ReadLine() ?? "").Trim();
        if (decision == "2") return false;

        if (decision != "1")
        {
            writer.WriteLine("↩️ Изтриването е отменено! Старите папки и файлове са запазени.");
            return true;
        }

        if (Directory.Exists(templateDir)) Directory.Delete(templateDir, true);
        SandboxFolderCopier.CopyDirectoryRecursive(stagingRemainingDir, templateDir);
        SandboxFolderCopier.ResetActiveNotesFromTemplate(paths.ProjectDir, cfg, silent: false);

        stats.Reset();
        LinkScanner.ScanAll(paths.RootNotesDir, stats, cfg);
        MenuDispatcher.SaveAll(paths, stats, cfg);
        writer.WriteLine("✅ Изтриването е приложено и цялостният одит в Sandbox/reports/ е обновен!");
        committed = true;
        return true;
    }
}
