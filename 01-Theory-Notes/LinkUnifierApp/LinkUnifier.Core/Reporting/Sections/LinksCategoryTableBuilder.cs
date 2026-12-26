using System.Linq;
using System.Text;

namespace LinkUnifier;

public static class LinksCategoryTableBuilder
{
    public static void Append(StringBuilder sb, AuditStats stats)
    {
        int validLinks = stats.ValidRefs.Count(v => !v.IsAnchorOnly);
        int validAnchors = stats.ValidRefs.Count(v => v.IsAnchorOnly);
        int totalInProgress = stats.InProgressRefs.Count;

        int missingFiles = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува"));
        int wrongPaths = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && !i.Reason.Contains("не съществува"));
        int brokenLinks = missingFiles + wrongPaths;
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);

        int extValid = stats.ExternalLinks.Count(e => e.IsValidSyntax);
        int extInvalid = stats.ExternalLinks.Count(e => !e.IsValidSyntax);
        int allExtTotal = stats.ExternalLinks.Count;

        int allLinksTotal = validLinks + totalInProgress + brokenLinks;
        int allAnchorsTotal = validAnchors + brokenAnchors;
        int grandTotal = allLinksTotal + allAnchorsTotal + allExtTotal;

        int totalValidAll = validLinks + validAnchors + extValid;
        int totalBrokenAll = brokenLinks + brokenAnchors + extInvalid;

        double linksHealth = (validLinks + brokenLinks) == 0 ? 100.0 : (validLinks * 100.0) / (validLinks + brokenLinks);
        double anchorsHealth = (validAnchors + brokenAnchors) == 0 ? 100.0 : (validAnchors * 100.0) / (validAnchors + brokenAnchors);
        double extHealth = allExtTotal == 0 ? 100.0 : (extValid * 100.0) / allExtTotal;
        double totalHealthAll = (totalValidAll + totalBrokenAll) == 0
            ? 100.0
            : (totalValidAll * 100.0) / (totalValidAll + totalBrokenAll);

        sb.AppendLine("-----------------------------------------------------------------------------------------------------------");
        sb.AppendLine("📊 ПЪЛНА СТАТИСТИКА ЗА ЛИНКОВЕ, #ANCHOR КОТВИ И ВЪНШНИ URL ПО КАТЕГОРИИ");
        sb.AppendLine("-----------------------------------------------------------------------------------------------------------");
        sb.AppendLine(string.Format("{0,-21} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,7}",
            "Категория", "Валидни", "В разр.", "Липсв. файл", "Грешен път", "Счуп.(Общо)", "Общо", "Здраве"));
        sb.AppendLine(new string('-', 108));
        sb.AppendLine(string.Format("{0,-21} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,6:F1}%",
            "1/ Линкове", validLinks, totalInProgress, missingFiles, wrongPaths, brokenLinks, allLinksTotal, linksHealth));
        sb.AppendLine(string.Format("{0,-21} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,6:F1}%",
            "2/ #anchor котви", validAnchors, 0, "-", brokenAnchors, brokenAnchors, allAnchorsTotal, anchorsHealth));
        sb.AppendLine(string.Format("{0,-21} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,6:F1}%",
            "3/ Външни URL (http)", extValid, 0, "-", extInvalid, extInvalid, allExtTotal, extHealth));
        sb.AppendLine(new string('-', 108));
        sb.AppendLine(string.Format("{0,-21} | {1,8} | {2,8} | {3,11} | {4,11} | {5,11} | {6,8} | {7,6:F1}%",
            "ОБЩО (1/ + 2/ + 3/)", totalValidAll, totalInProgress, missingFiles, wrongPaths + brokenAnchors + extInvalid, totalBrokenAll, grandTotal, totalHealthAll));
        sb.AppendLine();
    }
}
