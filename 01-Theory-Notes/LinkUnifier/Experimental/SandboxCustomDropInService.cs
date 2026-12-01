using System.Text;

namespace LinkUnifier;

public static class SandboxCustomDropInService
{
    public static string GetCustomDropInDir(string projectDir, LinkUnifierConfig cfg) =>
        Path.Combine(projectDir, cfg.SandboxFolderName, "CustomDropIn");

    public static void RescanAuditAndInclude(string projectDir, LinkUnifierConfig cfg)
    {
        string customDir = GetCustomDropInDir(projectDir, cfg);
        string templateDir = Path.Combine(projectDir, cfg.SandboxFolderName, "TemplateBrokenNotes");
        Directory.CreateDirectory(customDir);
        Directory.CreateDirectory(templateDir);

        Console.WriteLine();
        Console.WriteLine("=====================================================================================");
        Console.WriteLine("📥 ПРЕЗАРЕЖДАНЕ И ПРЕДВАРИТЕЛЕН ОДИТ НА ПОТРЕБИТЕЛСКА ПАПКА (CustomDropIn)");
        Console.WriteLine($"📂 Място за твоите папки/файлове: {customDir}");
        Console.WriteLine("=====================================================================================");

        var mdFiles = Directory.GetFiles(customDir, "*.md", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var subFolders = Directory.GetDirectories(customDir, "*", SearchOption.AllDirectories);

        if (mdFiles.Count == 0 && subFolders.Length == 0)
        {
            Console.WriteLine("⚠️ Папката CustomDropIn все още е празна!");
            Console.WriteLine($"👉 Сложи вътре твоите папки или .md файлове в: {customDir}");
            Console.WriteLine("   След това пусни тази опция отново, за да ги сканирам и включа в теста.");
            return;
        }

        // 1. Сканиране на линкове и котви само върху CustomDropIn
        var tempStats = new AuditStats();
        LinkScanner.ScanAll(customDir, tempStats, cfg);

        int noToc = 0, noMap = 0, noCopy = 0;
        foreach (var file in mdFiles)
        {
            string text = File.ReadAllText(file, Encoding.UTF8);
            bool isReadme = Path.GetFileName(file).Equals("README.md", StringComparison.OrdinalIgnoreCase);

            if (!text.Contains("## 📑 Съдържание", StringComparison.OrdinalIgnoreCase)) noToc++;
            if (isReadme && !text.Contains("## 🗺️ Карта", StringComparison.OrdinalIgnoreCase)) noMap++;
            if (!text.Contains(cfg.CopyrightText, StringComparison.OrdinalIgnoreCase)) noCopy++;
        }

        int brokenLinks = tempStats.LastAuditIssues.Count(i => !i.IsAnchorOnly);
        int brokenAnchors = tempStats.LastAuditIssues.Count(i => i.IsAnchorOnly);

        Console.WriteLine($"📊 КАКВО Е ОТКРИТО В CustomDropIn:");
        Console.WriteLine($"   • Подпапки                 : {subFolders.Length}");
        Console.WriteLine($"   • Markdown (.md) файлове   : {mdFiles.Count}");
        Console.WriteLine($"   • Валидни линкове/котви    : {tempStats.ValidRefs.Count}");
        Console.WriteLine($"   • В разработка (WIP)       : {tempStats.InProgressRefs.Count}");
        Console.WriteLine($"   • Счупени линкове          : {brokenLinks}");
        Console.WriteLine($"   • Счупени #anchor котви    : {brokenAnchors}");
        Console.WriteLine($"   • Външни URL (http/https)  : {tempStats.ExternalLinks.Count}");
        Console.WriteLine($"   • Без '## 📑 Съдържание'   : {noToc} файла");
        Console.WriteLine($"   • README без '## 🗺️ Карта' : {noMap} файла");
        Console.WriteLine($"   • Без Copyright (©)        : {noCopy} файла");
        Console.WriteLine("-------------------------------------------------------------------------------------");

        foreach (var f in mdFiles)
        {
            string rel = Path.GetRelativePath(customDir, f).Replace('\\', '/');
            int fileIssues = tempStats.LastAuditIssues.Count(i => i.RelativeFile.Equals(rel, StringComparison.OrdinalIgnoreCase));
            string tag = fileIssues > 0 ? $" [⚠️ {fileIssues} счупени]" : " [OK]";
            Console.WriteLine($"   📄 {rel}{tag}");
        }

        Console.WriteLine("-------------------------------------------------------------------------------------");
        Console.WriteLine("-------------------------------------------------------------------------------------");
        if (UserConfirmHelper.AskYesNo("👉 Да включа ли тези папки и файлове в теста (TemplateBrokenNotes + ActiveNotes)?") == ConfirmAnswer.Yes)

        {
            SandboxFolderCopier.CopyDirectoryRecursive(customDir, templateDir);
            SandboxFolderCopier.ResetActiveNotesFromTemplate(projectDir, cfg, silent: false);
            Console.WriteLine("✅ Всички папки и файлове от CustomDropIn са включени в активния тест!");
        }

    }
}
