using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LinkUnifier;

public sealed class SectionMapAuditService : BaseAuditService
{
    public const string AuditReportFileName = "SectionMapAudit.md";
    public const string SkippedTocFileName = "sectionmap-skipped-toc.txt";
    public const string SkippedMapFileName = "sectionmap-skipped-map.txt";

    public static void RunAuditAndGenerateReport(string rootNotesDir, LinkUnifierConfig cfg, AuditStats? stats = null)
        => new SectionMapAuditService().ExecuteAudit(rootNotesDir, cfg, stats);

    public override void ExecuteAudit(string rootNotesDir, LinkUnifierConfig cfg, AuditStats? stats = null)
    {
        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        string reportsDir = ResolveReportsDirectory(rootNotesDir, cfg);

        var skippedToc = LoadLineSet(Path.Combine(reportsDir, SkippedTocFileName));
        var skippedMap = LoadLineSet(Path.Combine(reportsDir, SkippedMapFileName));
        var introFiles = FindAllIntroFiles(rootNotesDir, cfg);

        int tocFull = 0, tocMissing = 0, tocSkipped = 0, tocApproved = 0;
        int mapFull = 0, mapMissing = 0, mapSkipped = 0, mapApproved = 0;

        var perDomainToc = new Dictionary<string, (int Full, int Missing, int Skipped, int Approved)>(StringComparer.OrdinalIgnoreCase);
        var perDomainMap = new Dictionary<string, (int Full, int Missing, int Skipped, int Approved)>(StringComparer.OrdinalIgnoreCase);

        var rows = new List<string>();
        var missingList = new List<string>();

        for (int i = 0; i < introFiles.Count; i++)
        {
            string file = introFiles[i];
            string rel = ToRelativeUnixPath(rootNotesDir, file);
            string domainFolder = rel.Split('/').First();

            if (!perDomainToc.ContainsKey(domainFolder)) perDomainToc[domainFolder] = default;
            if (!perDomainMap.ContainsKey(domainFolder)) perDomainMap[domainFolder] = default;

            var dt = perDomainToc[domainFolder];
            var dm = perDomainMap[domainFolder];

            var lines = File.ReadAllLines(file, enc);
            bool hasToc = lines.Any(l =>
                l.TrimStart().StartsWith("## ") &&
                l.Contains(LibraryConstants.TocHeadingKeyword, StringComparison.OrdinalIgnoreCase));

            bool hasMap = lines.Any(l =>
                l.TrimStart().StartsWith("## ") &&
                l.Contains(LibraryConstants.SubmoduleMapHeadingKeyword, StringComparison.OrdinalIgnoreCase));

            string tocStatus = EvaluateSectionStatus(
                hasToc,
                skippedToc.Contains(rel),
                ref tocFull, ref tocMissing, ref tocSkipped, ref tocApproved,
                ref dt);

            string mapStatus = EvaluateSectionStatus(
                hasMap,
                skippedMap.Contains(rel),
                ref mapFull, ref mapMissing, ref mapSkipped, ref mapApproved,
                ref dm);

            perDomainToc[domainFolder] = dt;
            perDomainMap[domainFolder] = dm;

            bool hasUnapprovedMissing = (!hasToc && !skippedToc.Contains(rel)) ||
                                        (!hasMap && !skippedMap.Contains(rel));

            string overallStatus = !hasUnapprovedMissing ? "🟢 Пълен / Одобрен" : "🟡 За попълване";
            if (hasUnapprovedMissing)
                missingList.Add($"- `{rel}` — Съдържание: {tocStatus} | Карта: {mapStatus}");

            rows.Add($"| {i + 1} | `{rel}` | {tocStatus} | {mapStatus} | {overallStatus} |");
        }

        if (stats != null)
        {
            stats.TocTotals = (tocFull, tocMissing, tocSkipped, tocApproved);
            stats.MapTotals = (mapFull, mapMissing, mapSkipped, mapApproved);
            stats.DomainTocStats = perDomainToc;
            stats.DomainMapStats = perDomainMap;
        }

        WriteAuditMarkdownReport(reportsDir, introFiles.Count, rows, missingList, stats, enc);
    }

    public static void ToggleSkipInteractive(string rootNotesDir, LinkUnifierConfig cfg, AuditStats? stats = null)
    {
        var service = new SectionMapAuditService();
        string reportsDir = service.ResolveReportsDirectory(rootNotesDir, cfg);

        Console.Write("👉 Избери тип (1 = Съдържание TOC, 2 = Карта на Подмодулите MAP): ");
        string typeChoice = (Console.ReadLine() ?? "").Trim();
        string skipFile = typeChoice == "2"
            ? Path.Combine(reportsDir, SkippedMapFileName)
            : Path.Combine(reportsDir, SkippedTocFileName);

        var set = LoadLineSet(skipFile);
        Console.Write("👉 Въведи относителен път до *-00-Intro.md (за добавяне/премахване от пропуснати): ");
        string rel = (Console.ReadLine() ?? "").Trim().Replace('\\', '/');
        if (string.IsNullOrEmpty(rel)) return;

        if (set.Contains(rel))
        {
            set.Remove(rel);
            Console.WriteLine($"➖ Премахнат от пропуснати: {rel}");
        }
        else
        {
            set.Add(rel);
            Console.WriteLine($"✅ Маркиран като одобрен/пропуснат: {rel}");
        }

        SaveLineSet(skipFile, set);
        service.ExecuteAudit(rootNotesDir, cfg, stats);
    }

    private static string EvaluateSectionStatus(
        bool exists,
        bool isSkipped,
        ref int totalFull,
        ref int totalMissing,
        ref int totalSkipped,
        ref int totalApproved,
        ref (int Full, int Missing, int Skipped, int Approved) domainCounters)
    {
        if (exists)
        {
            totalFull++;
            domainCounters.Full++;
            return "✅ Има";
        }

        if (isSkipped)
        {
            totalSkipped++;
            totalApproved++;
            domainCounters.Skipped++;
            domainCounters.Approved++;
            return "⏭️ Одобрен (Пропуснат)";
        }

        totalMissing++;
        domainCounters.Missing++;
        return "❌ Липсва";
    }

    private static void WriteAuditMarkdownReport(
        string reportsDir,
        int totalFiles,
        List<string> rows,
        List<string> missingList,
        AuditStats? stats,
        Encoding enc)
    {
        var toc = stats?.TocTotals ?? default;
        var map = stats?.MapTotals ?? default;

        string ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        sb.AppendLine("# 🧭 Одит на 'Съдържание на темата' и 'Карта на Подмодулите'");
        sb.AppendLine();
        sb.AppendLine($"**Генериран на:** `{ts}`  ");
        sb.AppendLine($"**Общо проверени `{LibraryConstants.IntroFilePattern}` файлове:** **{totalFiles}**");
        sb.AppendLine();
        sb.AppendLine("## 📊 Обобщена статистика (Пълни / Липсващи / Пропуснати / Одобрени)");
        sb.AppendLine();
        sb.AppendLine("| Елемент | ✅ Пълни | ❌ Липсващи | ⏭️ Пропуснати | ✔️ Одобрени |");
        sb.AppendLine("| :--- | :---: | :---: | :---: | :---: |");
        sb.AppendLine($"| **1. Съдържание на темата (TOC)** | **{toc.Full}** | **{toc.Missing}** | **{toc.Skipped}** | **{toc.Approved}** |");
        sb.AppendLine($"| **2. Карта на Подмодулите (MAP)** | **{map.Full}** | **{map.Missing}** | **{map.Skipped}** | **{map.Approved}** |");
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine($"## 📋 Детайлна таблица по `{LibraryConstants.IntroFilePattern}` файлове");
        sb.AppendLine();
        sb.AppendLine("| № | Файл | Съдържание на темата | Карта на Подмодулите | Статус |");
        sb.AppendLine("| :---: | :--- | :---: | :---: | :---: |");
        foreach (var r in rows)
            sb.AppendLine(r);

        if (missingList.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
            sb.AppendLine($"## ⚠️ Файлове с липсващи секции ({missingList.Count})");
            sb.AppendLine();
            foreach (var m in missingList)
                sb.AppendLine(m);
        }

        File.WriteAllText(Path.Combine(reportsDir, AuditReportFileName), sb.ToString(), enc);
    }
}
