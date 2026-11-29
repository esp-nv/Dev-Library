using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LinkUnifier;

public static class SummaryReportWriter
{
    public static void Write(FolderNode rootTree, AuditStats stats, string reportsDir, LinkUnifierConfig? cfg = null)
    {
        cfg ??= new LinkUnifierConfig();
        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        string ts = DateTime.Now.ToString("dddd, yyyy-MM-dd HH:mm:ss", new CultureInfo("bg-BG"));
        string toolDir = Directory.GetParent(reportsDir)?.FullName ?? "LINKUNIFIER";
        string toolName = Path.GetFileName(toolDir).ToUpperInvariant();
        string rootNotesDir = Directory.GetParent(toolDir)?.FullName ?? Directory.GetCurrentDirectory();

        var emptyDirs = new List<string>();
        TreeScanner.CollectEmptyNodes(rootTree, emptyDirs);

        var inProgressNewlyMarked = stats.RejectedLog.Where(r => r.Contains("В ПРОЦЕС")).ToList();

        int totalDomains = rootTree.SubFolders.Count;
        int totalModules = 0;
        int totalLessons = 0;

        foreach (var d in rootTree.SubFolders)
        {
            var (mods, less) = TreeScanner.CountDomainItems(d);
            totalModules += mods;
            totalLessons += less;
        }

        int validLinks = stats.ValidRefs.Count(v => !v.IsAnchorOnly);
        int validAnchors = stats.ValidRefs.Count(v => v.IsAnchorOnly);

        int totalInProgress = stats.InProgressRefs.Count;

        var missingFileIssues = stats.LastAuditIssues.Where(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува")).ToList();
        var wrongPathIssues = stats.LastAuditIssues.Where(i => !i.IsAnchorOnly && !i.Reason.Contains("не съществува")).ToList();

        int brokenLinks = missingFileIssues.Count + wrongPathIssues.Count;
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);

        int allLinksTotal = validLinks + totalInProgress + brokenLinks;
        int allAnchorsTotal = validAnchors + brokenAnchors;
        int grandTotal = allLinksTotal + allAnchorsTotal;

        double linksHealth = (validLinks + brokenLinks) == 0 ? 100.0 : (validLinks * 100.0) / (validLinks + brokenLinks);
        double anchorsHealth = (validAnchors + brokenAnchors) == 0 ? 100.0 : (validAnchors * 100.0) / (validAnchors + brokenAnchors);
        double totalHealthAll = (validLinks + validAnchors + brokenLinks + brokenAnchors) == 0
            ? 100.0
            : ((validLinks + validAnchors) * 100.0) / (validLinks + validAnchors + brokenLinks + brokenAnchors);

        // Предварително събиране на препоръките (за колоната Препор., горното резюме и долния списък)
        var unindexedFiles = new List<string>();
        var recentFiles = new List<string>();
        var missingNavOrFooterFiles = new List<string>();
        DateTime recentThreshold = DateTime.Now.AddHours(-24);

        void CollectRecommendations(FolderNode n)
        {
            if (n.Depth >= 1 && !n.IsEmpty && n.Lessons.Count > 0)
            {
                string dir = Path.Combine(rootNotesDir, n.RelativePath.Replace('/', Path.DirectorySeparatorChar));
                string rPath = Path.Combine(dir, "README.md");
                string rText = File.Exists(rPath) ? File.ReadAllText(rPath, enc) : "";

                foreach (var l in n.Lessons)
                {
                    if (!rText.Contains(l.FileName, StringComparison.OrdinalIgnoreCase))
                        unindexedFiles.Add(l.RelativePath);

                    string fullLessonPath = Path.Combine(dir, l.FileName);
                    if (File.Exists(fullLessonPath))
                    {
                        var info = new FileInfo(fullLessonPath);
                        if (info.CreationTime >= recentThreshold || info.LastWriteTime >= recentThreshold)
                            recentFiles.Add($"{l.RelativePath} ({info.LastWriteTime:yyyy-MM-dd HH:mm})");

                        string content = File.ReadAllText(fullLessonPath, enc);
                        if (!content.Contains("© 2026 Dev-Library", StringComparison.OrdinalIgnoreCase) ||
                            !content.Contains("README.md)", StringComparison.OrdinalIgnoreCase))
                        {
                            missingNavOrFooterFiles.Add(l.RelativePath);
                        }
                    }
                }
            }
            foreach (var s in n.SubFolders) CollectRecommendations(s);
        }
        CollectRecommendations(rootTree);

        var lowHealthDomains = new List<string>();
        foreach (var d in rootTree.SubFolders)
        {
            string prefix = d.FolderName + "/";
            int dValid = stats.ValidRefs.Count(v => v.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dBroken = stats.LastAuditIssues.Count(i => i.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            double health = (dValid + dBroken) == 0 ? 100.0 : (dValid * 100.0) / (dValid + dBroken);
            if (health < 95.0)
                lowHealthDomains.Add($"{d.FolderName} ({health:F1}% здраве — {dBroken} счупени препратки)");
        }

        var sb = new StringBuilder();
        sb.AppendLine("================================================================================");
        sb.AppendLine($"ОБЩО ОДИТНО РЕЗЮМЕ ОТ {toolName} — {ts}");
        sb.AppendLine("================================================================================");
        sb.AppendLine($"• Общо домейни / модули / уроци:        {totalDomains} домейна | {totalModules} модула | {totalLessons} урока");
        sb.AppendLine($"• Визуална карта и йерархия:           {cfg.ReportsFolderName}/{cfg.TreeMapReportFile}");
        sb.AppendLine($"• Преименувани *-Syntax.md файлове:       {stats.RenamedSyntaxFiles}");
        sb.AppendLine($"• Създадени липсващи README.md:          {stats.CreatedReadmes}");
        sb.AppendLine($"• Синхронизирани Navbar/Footer файлове:   {stats.UpdatedNavFiles}  -> виж {cfg.NavSyncReportFile}");
        sb.AppendLine($"• Оправени при текущата сесия:           {stats.ApprovedLog.Count}  -> виж {cfg.ApprovedReportFile}");
        sb.AppendLine($"• Маркирани 'в разработка' (нови):       {inProgressNewlyMarked.Count}  -> виж {cfg.InProgressReportFile}");
        sb.AppendLine($"• Линкове към несъществуващи файлове:    {missingFileIssues.Count}  -> виж {cfg.MissingFilesReportFile}");
        sb.AppendLine($"• Линкове с грешен относителен път:      {wrongPathIssues.Count}  -> виж {cfg.GroupedAuditReportFile}");
        sb.AppendLine($"• Отказани / пропуснати при одита:       {stats.SkippedLog.Count}");
        sb.AppendLine($"• Изтрити остарели редове:               {stats.DeletedLinesLog.Count}  -> виж {cfg.DeletedReportFile}");
        sb.AppendLine($"• Празни папки от DFS обхождането:        {emptyDirs.Count}  -> виж {cfg.EmptyFoldersReportFile}");
        sb.AppendLine($"• CRUD операции по файлове/папки:         {stats.CrudLog.Count}  -> виж {cfg.CrudReportFile}");
        sb.AppendLine($"• Препоръки (неинд. / без Nav / счуп.):   {unindexedFiles.Count} неиндексирани | {missingNavOrFooterFiles.Count} без Nav/Footer | {brokenLinks + brokenAnchors} счупени (виж долу)");
        sb.AppendLine();

        sb.AppendLine("-----------------------------------------------------------------------------------------------------------");
        sb.AppendLine("📊 ПЪЛНА СТАТИСТИКА ЗА ЛИНКОВЕ И #ANCHOR КОТВИ ПО КАТЕГОРИИ");
        sb.AppendLine("-----------------------------------------------------------------------------------------------------------");
        sb.AppendLine(string.Format("{0,-20} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,7}",
            "Категория", "Валидни", "В разр.", "Липсв. файл", "Грешен път", "Счуп.(Общо)", "Общо", "Здраве"));
        sb.AppendLine(new string('-', 107));
        sb.AppendLine(string.Format("{0,-20} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,6:F1}%",
            "1/ Линкове", validLinks, totalInProgress, missingFileIssues.Count, wrongPathIssues.Count, brokenLinks, allLinksTotal, linksHealth));
        sb.AppendLine(string.Format("{0,-20} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,6:F1}%",
            "2/ #anchor котви", validAnchors, 0, "-", brokenAnchors, brokenAnchors, allAnchorsTotal, anchorsHealth));
        sb.AppendLine(new string('-', 107));
        sb.AppendLine(string.Format("{0,-20} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,6:F1}%",
            "ОБЩО (1/ + 2/)", validLinks + validAnchors, totalInProgress, missingFileIssues.Count, wrongPathIssues.Count + brokenAnchors, brokenLinks + brokenAnchors, grandTotal, totalHealthAll));
        sb.AppendLine();

        sb.AppendLine("-----------------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine("🌐 РАЗБИВКА ПО ДОМЕЙНИ (МОДУЛИ | ФАЙЛОВЕ | УРОЦИ | ПРЕПОР. | ВАЛИДНИ | В РАЗРАБОТКА | СЧУПЕНИ | ОБЩО | ЗДРАВЕ %)");
        sb.AppendLine("-----------------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine(string.Format("{0,-34} | {1,4} | {2,7} | {3,5} | {4,7} | {5,7} | {6,8} | {7,11} | {8,6} | {9,7}",
            "Домейн (Папка)", "Мод.", "Файлове", "Уроци", "Препор.", "Валидни", "В разр.", "Счуп.(Л/#)", "Общо", "Здраве"));
        sb.AppendLine(new string('-', 123));

        int totalFilesAll = 0;
        int totalRecsAll = unindexedFiles.Union(missingNavOrFooterFiles, StringComparer.OrdinalIgnoreCase).Count();

               foreach (var d in rootTree.SubFolders)
        {
            var (mods, less) = TreeScanner.CountDomainItems(d);
            int dFiles = CountAllMdFiles(d);
            totalFilesAll += dFiles;
            string prefix = d.FolderName + "/";

            int dRecs = unindexedFiles.Union(missingNavOrFooterFiles, StringComparer.OrdinalIgnoreCase)
                .Count(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

            int dValid = stats.ValidRefs.Count(v => v.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dWip = stats.InProgressRefs.Count(w => w.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dLinks = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && i.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly && i.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dBroken = dLinks + dAnchors;
            int dTotal = dValid + dWip + dBroken;

            double health = (dValid + dBroken) == 0 ? 100.0 : (dValid * 100.0) / (dValid + dBroken);
            string brokenCol = $"{dBroken} ({dLinks}/{dAnchors})";

            sb.AppendLine(string.Format("{0,-34} | {1,4} | {2,7} | {3,5} | {4,7} | {5,7} | {6,8} | {7,11} | {8,6} | {9,6:F1}%",
                d.FolderName, mods, dFiles, less, dRecs, dValid, dWip, brokenCol, dTotal, health));
        }

        var domainPrefixes = rootTree.SubFolders.Select(d => d.FolderName + "/").ToList();
        int rRecs = unindexedFiles.Union(missingNavOrFooterFiles, StringComparer.OrdinalIgnoreCase)
            .Count(p => !domainPrefixes.Any(pr => p.StartsWith(pr, StringComparison.OrdinalIgnoreCase)));
        int rValid = stats.ValidRefs.Count(v => !domainPrefixes.Any(p => v.RelativeFile.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
        int rWip = stats.InProgressRefs.Count(w => !domainPrefixes.Any(p => w.RelativeFile.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
        int rLinks = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && !domainPrefixes.Any(p => i.RelativeFile.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
        int rAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly && !domainPrefixes.Any(p => i.RelativeFile.StartsWith(p, StringComparison.OrdinalIgnoreCase)));
        int rBroken = rLinks + rAnchors;
        int rTotal = rValid + rWip + rBroken;
        int rFiles = rootTree.Lessons.Count + (rootTree.HasReadme ? 1 : 0);
        totalFilesAll += rFiles;

        double rHealth = (rValid + rBroken) == 0 ? 100.0 : (rValid * 100.0) / (rValid + rBroken);
        string rBrokenCol = $"{rBroken} ({rLinks}/{rAnchors})";
        sb.AppendLine(string.Format("{0,-34} | {1,4} | {2,7} | {3,5} | {4,7} | {5,7} | {6,8} | {7,11} | {8,6} | {9,6:F1}%",
            $"(Корен на {rootTree.FolderName})", 0, rFiles, rootTree.Lessons.Count, rRecs, rValid, rWip, rBrokenCol, rTotal, rHealth));

        int totalValidAll = validLinks + validAnchors;
        int totalBrokenAll = brokenLinks + brokenAnchors;
        string totalBrokenCol = $"{totalBrokenAll} ({brokenLinks}/{brokenAnchors})";

        sb.AppendLine(new string('-', 123));
        sb.AppendLine(string.Format("{0,-34} | {1,4} | {2,7} | {3,5} | {4,7} | {5,7} | {6,8} | {7,11} | {8,6} | {9,6:F1}%",
            "ОБЩО ЗА БИБЛИОТЕКАТА", totalModules, totalFilesAll, totalLessons, totalRecsAll, totalValidAll, totalInProgress, totalBrokenCol, grandTotal, totalHealthAll));

        // ВСИЧКИ КАТЕГОРИИ ПРЕПОРЪКИ ВИНАГИ ПРИСЪСТВАТ (ДОРИ ПРИ 0)
        sb.AppendLine();
        sb.AppendLine("-------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine("💡 ПРЕПОРЪКИ И СЛЕДВАЩИ СТЪПКИ ОТ ОДИТА:");
        sb.AppendLine("-------------------------------------------------------------------------------------------------------------------");

        sb.AppendLine($"• [Индексиране в README.md: {unindexedFiles.Count}] " +
            (unindexedFiles.Count > 0 ? "Пусни Опция 3, за да ги впише автоматично в хъбовете:" : "Няма промяна — всички уроци са коректно вписани в README.md хъбовете."));
        foreach (var uf in unindexedFiles) sb.AppendLine($"   - {uf}");

        sb.AppendLine($"• [Navbar & Footer: {missingNavOrFooterFiles.Count} без шаблон] " +
            (missingNavOrFooterFiles.Count > 0 ? "Пусни Опция 3 за автоматична синхронизация:" : "Няма промяна — всички уроци имат актуален Navbar и Copyright подпис."));
        foreach (var mf in missingNavOrFooterFiles.Take(15)) sb.AppendLine($"   - {mf}");

        sb.AppendLine($"• [Счупени линкове и котви: {brokenLinks + brokenAnchors}] " +
            ((brokenLinks + brokenAnchors) > 0
                ? $"Липсващи файлове: {missingFileIssues.Count} (Опция 10) | Грешни пътища: {wrongPathIssues.Count} и #котви: {brokenAnchors} (Опция 4)."
                : "Няма промяна — не са открити счупени линкове или #anchor котви."));

        sb.AppendLine($"• [Домейни под 95% здраве: {lowHealthDomains.Count}] " +
            (lowHealthDomains.Count > 0 ? "Изискват профилактика:" : "Няма домейни под 95% здраве."));
        foreach (var ld in lowHealthDomains) sb.AppendLine($"   - {ld}");

        sb.AppendLine($"• [Нови / променени файлове (последните 24ч): {recentFiles.Count}] " +
            (recentFiles.Count > 0 ? "(прегледай при нужда):" : "Няма нови или променени файлове през последните 24ч."));
        foreach (var rf in recentFiles.Take(15)) sb.AppendLine($"   - {rf}");
        if (recentFiles.Count > 15) sb.AppendLine($"   ... и още {recentFiles.Count - 15} файла.");

        sb.AppendLine($"• [CRUD операции в текущата сесия: {stats.CrudLog.Count}] " +
            (stats.CrudLog.Count > 0 ? "Последни промени:" : "Няма извършени CRUD операции в тази сесия."));
        foreach (var cl in stats.CrudLog.TakeLast(10)) sb.AppendLine($"   - {cl}");

        Console.WriteLine();
        Console.WriteLine($"💡 ПРЕПОРЪКИ: {unindexedFiles.Count} неиндексирани | {missingNavOrFooterFiles.Count} без Nav/Footer | {brokenLinks + brokenAnchors} счупени | {recentFiles.Count} променени (24ч) | {stats.CrudLog.Count} CRUD.");

        File.WriteAllText(Path.Combine(reportsDir, cfg.SummaryReportFile), sb.ToString(), enc);
    }

    private static int CountAllMdFiles(FolderNode node)
    {
        int count = node.Lessons.Count + (node.HasReadme ? 1 : 0);
        foreach (var sub in node.SubFolders)
            count += CountAllMdFiles(sub);
        return count;
    }
}
