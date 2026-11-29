using System;
using System.Linq;
using System.Text;

namespace LinkUnifier;

public static class RecommendationsSectionBuilder
{
    public static void Append(StringBuilder sb, AuditStats stats, LibraryHealthSnapshot health)
    {
        int missingFiles = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува"));
        int wrongPaths = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && !i.Reason.Contains("не съществува"));
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);
        int totalBroken = missingFiles + wrongPaths + brokenAnchors;

        int uniqueExt = stats.ExternalLinks.Select(e => e.Url).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var badExt = stats.ExternalLinks.Where(e => !e.IsValidSyntax).ToList();

        sb.AppendLine("-------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine("💡 ПРЕПОРЪКИ И СЛЕДВАЩИ СТЪПКИ ОТ ОДИТА:");
        sb.AppendLine("-------------------------------------------------------------------------------------------------------------------");

        sb.AppendLine($"• [Папки без README.md: {health.MissingReadmeFolders.Count}] " +
            (health.MissingReadmeFolders.Count > 0 ? "Пусни Опция 3 или Опция 8, за да се генерират липсващите README.md:" : "Всички непразни папки имат README.md."));
        foreach (var mr in health.MissingReadmeFolders.Take(20)) sb.AppendLine($"   - {mr}/");
        if (health.MissingReadmeFolders.Count > 20) sb.AppendLine($"   ... и още {health.MissingReadmeFolders.Count - 20} папки.");

        sb.AppendLine($"• [Индексиране в README.md: {health.UnindexedFiles.Count}] " +
            (health.UnindexedFiles.Count > 0 ? "Пусни Опция 3 -> 2, за да ги впише автоматично в хъбовете:" : "Няма промяна — всички уроци са коректно вписани в README.md хъбовете."));
        foreach (var uf in health.UnindexedFiles) sb.AppendLine($"   - {uf}:1");

        sb.AppendLine($"• [Navbar (горен навигационен ред) — Пъл/Лип/Пр/Од: {stats.NavbarTotals.Full}/{stats.NavbarTotals.Missing}/{stats.NavbarTotals.Skipped}/{stats.NavbarTotals.Approved}] " +
            (health.MissingNavbarFiles.Count > 0 ? "Липсва при (пусни Опция 3 -> 3 или добави в reports/skipped-navbar.txt):" : "Всички уроци имат валиден Navbar (или са одобрени/пропуснати)."));
        foreach (var nf in health.MissingNavbarFiles.Take(20)) sb.AppendLine($"   - {nf}:1");
        if (health.MissingNavbarFiles.Count > 20) sb.AppendLine($"   ... и още {health.MissingNavbarFiles.Count - 20} файла.");

        sb.AppendLine($"• [Footer (долен навигационен ред) — Пъл/Лип/Пр/Од: {stats.FooterTotals.Full}/{stats.FooterTotals.Missing}/{stats.FooterTotals.Skipped}/{stats.FooterTotals.Approved}] " +
            (health.MissingFooterFiles.Count > 0 ? "Липсва при (пусни Опция 3 -> 3 или добави в reports/skipped-footer.txt):" : "Всички уроци имат валиден Footer (или са одобрени/пропуснати)."));
        foreach (var ff in health.MissingFooterFiles.Take(20)) sb.AppendLine($"   - {ff}:1");
        if (health.MissingFooterFiles.Count > 20) sb.AppendLine($"   ... и още {health.MissingFooterFiles.Count - 20} файла.");

        sb.AppendLine($"• [Copyright © подпис — Пъл/Лип/Пр/Од: {stats.CopyrightTotals.Full}/{stats.CopyrightTotals.Missing}/{stats.CopyrightTotals.Skipped}/{stats.CopyrightTotals.Approved}] " +
            (health.MissingCopyrightFiles.Count > 0 ? "Липсва при (пусни Опция 3 -> 6 или добави в reports/skipped-copyright.txt):" : "Всички уроци имат валиден Copyright © маркер (или са одобрени/пропуснати)."));
        foreach (var cf in health.MissingCopyrightFiles.Take(20)) sb.AppendLine($"   - {cf}:1");
        if (health.MissingCopyrightFiles.Count > 20) sb.AppendLine($"   ... и още {health.MissingCopyrightFiles.Count - 20} файла.");

        sb.AppendLine($"• [Външни URL линкове (http/https): {stats.ExternalLinks.Count} общо ({uniqueExt} уникални) | Невалиден синтаксис: {badExt.Count}] " +
            (badExt.Count > 0 ? "Провери синтаксиса на следните адреси:" : "Всички външни URL адреси са синтактично валидни:"));
        foreach (var be in badExt.Take(15)) sb.AppendLine($"   - {be.RelativeFile}:{be.LineNumber} -> {be.Url}");

        sb.AppendLine($"• [Счупени линкове и котви: {totalBroken}] " +
            (totalBroken > 0
                ? $"Липсващи файлове: {missingFiles} (Опция 4 -> 4) | Грешни пътища: {wrongPaths} и #котви: {brokenAnchors} (Опция 4 -> 2 / 3)."
                : "Няма промяна — не са открити счупени линкове или #anchor котви."));

        sb.AppendLine($"• [Домейни под {LibraryConstants.HealthyDomainThreshold:F0}% здраве: {health.LowHealthDomains.Count}] " +
            (health.LowHealthDomains.Count > 0 ? "Изискват профилактика:" : $"Няма домейни под {LibraryConstants.HealthyDomainThreshold:F0}% здраве."));
        foreach (var ld in health.LowHealthDomains) sb.AppendLine($"   - {ld}");

        sb.AppendLine($"• [Нови / променени файлове (последните 24ч): {health.RecentFiles.Count}] " +
            (health.RecentFiles.Count > 0 ? "(прегледай при нужда):" : "Няма нови или променени файлове през последните 24ч."));
        foreach (var rf in health.RecentFiles.Take(15)) sb.AppendLine($"   - {rf}");
        if (health.RecentFiles.Count > 15) sb.AppendLine($"   ... и още {health.RecentFiles.Count - 15} файла.");

        sb.AppendLine($"• [CRUD операции в текущата сесия: {stats.CrudLog.Count}] " +
            (stats.CrudLog.Count > 0 ? "Последни промени:" : "Няма извършени CRUD операции в тази сесия."));
        foreach (var cl in stats.CrudLog.TakeLast(10)) sb.AppendLine($"   - {cl}");
    }
}
