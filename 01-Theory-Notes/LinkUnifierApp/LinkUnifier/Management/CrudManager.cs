using System.Text;
using System.Text.RegularExpressions;

namespace LinkUnifier;

public static class CrudManager
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
    private static readonly Regex LinkRegex = new(@"(?<!!)\[([^\]]+)\]\(([^)]+)\)", RegexOptions.Compiled);

    public static void RunCrudSubmenu(string rootDir, string mapJsonPath, string visualMapMdPath, AuditStats stats, ref FolderNode? currentTree)
    {
        var reader = new ConsoleReader();
        var writer = new ConsoleWriter();

        while (true)
        {
            writer.WriteLine();
            writer.WriteLine("================================================================================");
            writer.WriteLine("🛠️ CRUD УПРАВЛЕНИЕ НА ФАЙЛОВЕ И ПАПКИ — ПОДМЕНЮ");
            writer.WriteLine("================================================================================");
            writer.WriteLine("  1. 🔎 Одит на папка (празни папки, липсващ README.md и неномерирани файлове)");
            writer.WriteLine("  2. ➕ Създаване на нов файл или папка (с готов шаблон)");
            writer.WriteLine("  3. ✏️ Редакция на файл (търсене по име от картата + отваряне във VS Code)");
            writer.WriteLine("  4. 🔢 Преименуване, преномериране и масова смяна на модулен префикс (00- -> 02-)");
            writer.WriteLine("  5. 🗑️ Изтриване на файл или папка (с двойно предупреждение)");
            writer.WriteLine("  0. 🔙 Обратно към Главното меню");
            writer.WriteLine("--------------------------------------------------------------------------------");
            writer.Write("👉 Избери CRUD опция (0-5): ");

            string choice = (reader.ReadLine() ?? "").Trim();
            writer.WriteLine();

            switch (choice)
            {
                case "1":
                    AuditFolderStructure(rootDir, stats, currentTree, writer);
                    break;
                case "2":
                    CreateFileOrFolder(rootDir, stats, reader, writer);
                    currentTree = TreeScanner.BuildAndSaveTree(rootDir, mapJsonPath, visualMapMdPath);
                    break;
                case "3":
                    EditFileInVsCode(rootDir, stats, currentTree, writer);
                    break;
                case "4":
                    RenameAndRenumber(rootDir, stats, currentTree, reader, writer);
                    currentTree = TreeScanner.BuildAndSaveTree(rootDir, mapJsonPath, visualMapMdPath);
                    break;
                case "5":
                    DeleteFileOrFolder(rootDir, stats, currentTree, reader, writer);
                    currentTree = TreeScanner.BuildAndSaveTree(rootDir, mapJsonPath, visualMapMdPath);
                    break;
                case "0":
                    return;
                default:
                    writer.WriteLine("⚠️ Невалиден избор. Въведи число от 0 до 5.");
                    break;
            }
        }
    }

    private static void AuditFolderStructure(string rootDir, AuditStats stats, FolderNode? tree, ConsoleWriter writer)
    {
        string? rel = MapSearchHelper.ResolveTargetFromMap(
            rootDir, tree, MapSearchScope.FoldersOnly,
            "👉 Въведи име или път до папка (Enter за цялата библиотека, 0 за отказ): ",
            allowEmptyForAll: true);
        if (rel == null) return;

        string targetDir = string.IsNullOrWhiteSpace(rel) ? rootDir : Path.GetFullPath(Path.Combine(rootDir, rel));
        if (!Directory.Exists(targetDir))
        {
            writer.WriteLine($"❌ Папката не съществува: {targetDir}");
            return;
        }

        var dirs = Directory.GetDirectories(targetDir, "*", SearchOption.AllDirectories)
            .Where(d => !Path.GetFileName(d).StartsWith(".") && !d.Contains("LinkUnifier") && !d.Contains("reports"))
            .OrderBy(d => d)
            .ToList();

        int missingReadmes = 0, emptyDirs = 0;
        foreach (var d in dirs)
        {
            if (Directory.GetFileSystemEntries(d).Length == 0)
            {
                emptyDirs++;
                writer.WriteLine($"   📂 Празна папка: {Path.GetRelativePath(rootDir, d).Replace('\\', '/')}");
            }
            else if (!File.Exists(Path.Combine(d, "README.md")))
            {
                missingReadmes++;
                writer.WriteLine($"   📄 Липсва README.md: {Path.GetRelativePath(rootDir, d).Replace('\\', '/')}");
            }
        }

        string msg = $"🔎 [CRUD ОДИТ] Папка: {(string.IsNullOrWhiteSpace(rel) ? "Всички" : rel)} -> Празни папки: {emptyDirs}, Липсващи README.md: {missingReadmes}";
        stats.CrudLog.Add($"[{DateTime.Now:ddd HH:mm:ss}] {msg}");
        writer.WriteLine($"✅ {msg}");
    }

    private static void CreateFileOrFolder(string rootDir, AuditStats stats, ConsoleReader reader, ConsoleWriter writer)
    {
        writer.WriteLine("💡 Пример: 01-Core-Tools-And-Fundamentals/Algorithms-And-Data-Structures/02-07-Trees.md");
        writer.Write("👉 Въведи относителен път за създаване (файл .md или папка, 0 за отказ): ");
        string rel = (reader.ReadLine() ?? "").Trim().Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(rel) || rel == "0") return;

        string fullPath = Path.GetFullPath(Path.Combine(rootDir, rel));
        if (fullPath.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
        {
            if (File.Exists(fullPath)) { writer.WriteLine("⚠️ Този файл вече съществува!"); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            string rawTitle = Path.GetFileNameWithoutExtension(fullPath).Replace('-', ' ');
            File.WriteAllText(fullPath, $"# 📘 {rawTitle}\n\n## 1. Въведение и архитектурна роля\n\n*(Работна чернова)*\n\n## 2. Основни концепции\n\n* ...\n", Utf8NoBom);
            LogCrud(stats, $"➕ [СЪЗДАДЕН ФАЙЛ] {rel}", writer);
            OpenInVsCode(fullPath, 1);
        }
        else
        {
            Directory.CreateDirectory(fullPath);
            string readmePath = Path.Combine(fullPath, "README.md");
            if (!File.Exists(readmePath))
                File.WriteAllText(readmePath, $"# 📦 {Path.GetFileName(fullPath).Replace('-', ' ')}\n\nИндексен хъб на модула.\n", Utf8NoBom);
            LogCrud(stats, $"➕ [СЪЗДАДЕНА ПАПКА] {rel} (с README.md)", writer);
            OpenInVsCode(readmePath, 1);
        }
    }

    private static void EditFileInVsCode(string rootDir, AuditStats stats, FolderNode? tree, ConsoleWriter writer)
    {
        string? rel = MapSearchHelper.ResolveTargetFromMap(
            rootDir, tree, MapSearchScope.FilesOnly,
            "👉 Въведи име на файл или част от него (напр. 00-01-00 или Recursion, 0 за отказ): ");
        if (string.IsNullOrWhiteSpace(rel)) return;

        string fullPath = Path.GetFullPath(Path.Combine(rootDir, rel));
        OpenInVsCode(fullPath, 1);
        LogCrud(stats, $"✏️ [ОТВОРЕН ЗА РЕДАКЦИЯ] {rel}", writer);
    }

    private static void RenameAndRenumber(string rootDir, AuditStats stats, FolderNode? tree, ConsoleReader reader, ConsoleWriter writer)
    {
        writer.WriteLine("Избери режим на преименуване / преномериране:");
        writer.WriteLine("  1. Обикновено преименуване на един файл или папка (+ обновяване на линковете)");
        writer.WriteLine("  2. Преномериране на файловете в папка по реда им в README.md");
        writer.WriteLine("  3. Преномериране на файловете в папка по азбучен ред (01, 02, 03...)");
        writer.WriteLine("  4. Изместване на номерацията (+1) от конкретен номер нататък");
        writer.WriteLine("  5. Масова смяна на модулен префикс в папка (напр. 00- -> 02- + H1 заглавия + линкове)");
        writer.WriteLine("  0. Отказ");
        writer.Write("👉 Избор (0-5): ");
        string mode = (reader.ReadLine() ?? "").Trim();
        if (mode == "0") return;

        if (mode == "1")
        {
            string? oldRel = MapSearchHelper.ResolveTargetFromMap(
                rootDir, tree, MapSearchScope.All,
                "👉 Търси файл или папка по име/фрагмент (0 за отказ): ");
            if (string.IsNullOrWhiteSpace(oldRel)) return;

            writer.Write("👉 Ново име (само новото име, без пътя; Enter/0 за отказ): ");
            string newName = (reader.ReadLine() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(newName) || newName == "0") return;

            string oldFull = Path.GetFullPath(Path.Combine(rootDir, oldRel));
            string newFull = Path.Combine(Path.GetDirectoryName(oldFull)!, newName);

            if (File.Exists(oldFull))
            {
                File.Move(oldFull, newFull, overwrite: false);
                ReplaceFileLinksAcrossLibrary(rootDir, Path.GetFileName(oldFull), newName);
                LogCrud(stats, $"🔢 [ПРЕИМЕНУВАН ФАЙЛ] {oldRel} -> {newName}", writer);
            }
            else if (Directory.Exists(oldFull))
            {
                Directory.Move(oldFull, newFull);
                ReplaceFileLinksAcrossLibrary(rootDir, Path.GetFileName(oldFull) + "/", newName + "/");
                LogCrud(stats, $"🔢 [ПРЕИМЕНУВАНА ПАПКА] {oldRel} -> {newName}", writer);
            }
            return;
        }

        string? folderRel = MapSearchHelper.ResolveTargetFromMap(
            rootDir, tree, MapSearchScope.FoldersOnly,
            "👉 Търси папката с уроци по име (напр. Algorithms-And-Data-Structures, 0 за отказ): ");
        if (string.IsNullOrWhiteSpace(folderRel)) return;

        string targetDir = Path.GetFullPath(Path.Combine(rootDir, folderRel));

        if (mode == "5")
        {
            writer.Write("👉 Стар модулен префикс за замяна (напр. 00-): ");
            string oldPrefix = (reader.ReadLine() ?? "").Trim();
            writer.Write("👉 Нов модулен префикс (напр. 02-): ");
            string newPrefix = (reader.ReadLine() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(oldPrefix) || string.IsNullOrWhiteSpace(newPrefix) || oldPrefix == newPrefix) return;

            var matchingFiles = Directory.GetFiles(targetDir, "*.md")
                .Where(f => Path.GetFileName(f).StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var file in matchingFiles)
            {
                string oldName = Path.GetFileName(file);
                string newName = newPrefix + oldName.Substring(oldPrefix.Length);
                string text = File.ReadAllText(file, Encoding.UTF8);
                string updatedText = Regex.Replace(text, $@"^(#\s+){Regex.Escape(oldPrefix)}", $"$1{newPrefix}", RegexOptions.Multiline);
                if (updatedText != text) File.WriteAllText(file, updatedText, Utf8NoBom);

                File.Move(file, Path.Combine(targetDir, newName), overwrite: false);
                ReplaceFileLinksAcrossLibrary(rootDir, oldName, newName);
                LogCrud(stats, $"🔢 [СМЯНА НА ПРЕФИКС {oldPrefix}->{newPrefix}] {oldName} -> {newName}", writer);
            }
            writer.WriteLine($"🎉 Успешно преименувани {matchingFiles.Count} файла!");
            return;
        }

        writer.Write("👉 Въведи префикс на главата (напр. 01 за 01-01, 01-02...): ");
        string chapterPrefix = (reader.ReadLine() ?? "").Trim();
        if (string.IsNullOrWhiteSpace(chapterPrefix)) chapterPrefix = "01";

        var lessonFiles = Directory.GetFiles(targetDir, "*.md")
            .Where(f => !Path.GetFileName(f).Equals("README.md", StringComparison.OrdinalIgnoreCase) &&
                        !Regex.IsMatch(Path.GetFileName(f), @"^\d{2}-(00|9[5-9])-"))
            .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (mode == "2")
        {
            string readmePath = Path.Combine(targetDir, "README.md");
            if (!File.Exists(readmePath)) { writer.WriteLine("❌ Липсва README.md."); return; }
            var ordered = LinkRegex.Matches(File.ReadAllText(readmePath, Encoding.UTF8))
                .Select(m => Path.Combine(targetDir, Path.GetFileName(m.Groups[2].Value.Split('#')[0])))
                .Where(p => File.Exists(p) && !Path.GetFileName(p).Equals("README.md", StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .ToList();
            ordered.AddRange(lessonFiles.Where(f => !ordered.Contains(f)));
            ApplySequentialRenumbering(rootDir, ordered, chapterPrefix, stats, "по реда в README.md", writer);
        }
        else if (mode == "3")
        {
            ApplySequentialRenumbering(rootDir, lessonFiles, chapterPrefix, stats, "по азбучен ред", writer);
        }
        else if (mode == "4")
        {
            writer.Write("👉 От кой номер нататък да изместя с +1 (напр. 3): ");
            if (!int.TryParse((reader.ReadLine() ?? "").Trim(), out int startNum)) return;

            var toShift = lessonFiles
                .Select(f => new { Path = f, Match = Regex.Match(Path.GetFileName(f), @"^(\d{2})-(\d{2})-(.+)$") })
                .Where(x => x.Match.Success && int.Parse(x.Match.Groups[2].Value) >= startNum)
                .OrderByDescending(x => int.Parse(x.Match.Groups[2].Value));

            foreach (var item in toShift)
            {
                int oldN = int.Parse(item.Match.Groups[2].Value);
                string newFileName = $"{item.Match.Groups[1].Value}-{(oldN + 1):D2}-{item.Match.Groups[3].Value}";
                File.Move(item.Path, Path.Combine(targetDir, newFileName), overwrite: false);
                ReplaceFileLinksAcrossLibrary(rootDir, Path.GetFileName(item.Path), newFileName);
                LogCrud(stats, $"🔢 [ИЗМЕСТВАНЕ +1] {Path.GetFileName(item.Path)} -> {newFileName}", writer);
            }
        }
    }

    private static void ApplySequentialRenumbering(string rootDir, List<string> orderedFiles, string chapterPrefix, AuditStats stats, string modeLabel, ConsoleWriter writer)
    {
        int seq = 1;
        var tempMoves = new List<(string TempPath, string FinalPath, string OldName, string NewName)>();

        foreach (var file in orderedFiles)
        {
            string oldName = Path.GetFileName(file);
            string baseTopic = Regex.Replace(oldName, @"^\d{2}-\d{2}(?:-\d{2})?-", "");
            string newName = oldName.Contains("-Syntax-", StringComparison.OrdinalIgnoreCase)
                ? $"{chapterPrefix}-{(--seq):D2}-01-{baseTopic}"
                : $"{chapterPrefix}-{seq:D2}-00-{baseTopic}";
            seq++;

            if (oldName == newName) continue;
            string dir = Path.GetDirectoryName(file)!;
            string tempPath = Path.Combine(dir, $".tmp_{Guid.NewGuid():N}_{newName}");
            File.Move(file, tempPath);
            tempMoves.Add((tempPath, Path.Combine(dir, newName), oldName, newName));
        }

        foreach (var move in tempMoves)
        {
            File.Move(move.TempPath, move.FinalPath, overwrite: true);
            ReplaceFileLinksAcrossLibrary(rootDir, move.OldName, move.NewName);
            LogCrud(stats, $"🔢 [ПРЕНОМЕРИРАНЕ ({modeLabel})] {move.OldName} -> {move.NewName}", writer);
        }
    }

    private static void ReplaceFileLinksAcrossLibrary(string rootDir, string oldToken, string newToken)
    {
        foreach (var md in Directory.GetFiles(rootDir, "*.md", SearchOption.AllDirectories))
        {
            string content = File.ReadAllText(md, Encoding.UTF8);
            if (content.Contains(oldToken))
                File.WriteAllText(md, content.Replace(oldToken, newToken), Utf8NoBom);
        }
    }

    private static void DeleteFileOrFolder(string rootDir, AuditStats stats, FolderNode? tree, ConsoleReader reader, ConsoleWriter writer)
    {
        string? rel = MapSearchHelper.ResolveTargetFromMap(
            rootDir, tree, MapSearchScope.All,
            "👉 Търси файл или папка за ИЗТРИВАНЕ по име/фрагмент (0 за отказ): ");
        if (string.IsNullOrWhiteSpace(rel)) return;

        string fullPath = Path.GetFullPath(Path.Combine(rootDir, rel));
        bool isDir = Directory.Exists(fullPath);

        writer.WriteLine($"\n⚠️ ВНИМАНИЕ! На път си да ИЗТРИЕШ БЕЗВЪЗВРАТНО: {fullPath}");
        writer.Write("👉 Потвърждение 1/2 — Сигурна ли си? (y/n): ");
        if ((reader.ReadLine() ?? "").Trim().ToLowerInvariant() is not ("y" or "yes" or "д" or "да")) return;

        writer.Write("👉 Потвърждение 2/2 — Напиши точно DELETE: ");
        if ((reader.ReadLine() ?? "").Trim() != "DELETE") return;

        if (isDir) Directory.Delete(fullPath, recursive: true);
        else File.Delete(fullPath);

        LogCrud(stats, $"🗑️ [ИЗТРИТО] {rel}", writer);
    }

    private static void LogCrud(AuditStats stats, string message, ConsoleWriter writer)
    {
        stats.CrudLog.Add($"[{DateTime.Now:ddd HH:mm:ss}] {message}");
        writer.WriteLine($"✅ {message}");
    }

    private static void OpenInVsCode(string file, int line)
    {
        return;
        //отваря файла и премества фокуса в редактора на VS Code при всяка стъпка!
        /*try
        {
            var vsCodeExe = Process.GetProcessesByName("Code")
                .Select(p => { try { return p.MainModule?.FileName; } catch { return null; } })
                .FirstOrDefault(path => !string.IsNullOrEmpty(path));

            if (vsCodeExe != null)
                Process.Start(new ProcessStartInfo { FileName = vsCodeExe, Arguments = $"-r -g \"{file}:{line}\"", UseShellExecute = false });
        }
        catch { } */
    }
}

