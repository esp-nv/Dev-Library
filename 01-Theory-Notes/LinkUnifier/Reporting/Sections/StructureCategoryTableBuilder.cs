using System.Text;

namespace LinkUnifier;

public static class StructureCategoryTableBuilder
{
    public static void Append(StringBuilder sb, AuditStats stats, LibraryHealthSnapshot health)
    {
        var nav = stats.NavbarTotals;
        var foot = stats.FooterTotals;
        var copy = stats.CopyrightTotals;
        var toc = stats.TocTotals;
        var map = stats.MapTotals;

        int navTotal = nav.Full + nav.Missing + nav.Skipped;
        int footTotal = foot.Full + foot.Missing + foot.Skipped;
        int copyTotal = copy.Full + copy.Missing + copy.Skipped;
        int tocTotal = toc.Full + toc.Missing + toc.Skipped;
        int mapTotal = map.Full + map.Missing + map.Skipped;

        int allFull = nav.Full + foot.Full + copy.Full + toc.Full + map.Full;
        int allMiss = nav.Missing + foot.Missing + copy.Missing + toc.Missing + map.Missing;
        int allSkip = nav.Skipped + foot.Skipped + copy.Skipped + toc.Skipped + map.Skipped;
        int allApp = nav.Approved + foot.Approved + copy.Approved + toc.Approved + map.Approved;
        int allTotal = navTotal + footTotal + copyTotal + tocTotal + mapTotal;

        sb.AppendLine("-----------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine("📊 ПЪЛНА СТАТИСТИКА ЗА NAVBAR, FOOTER, COPYRIGHT ©, СЪДЪРЖАНИЕ И КАРТА ПО КАТЕГОРИИ");
        sb.AppendLine("-----------------------------------------------------------------------------------------------------------------------");
        sb.AppendLine(string.Format("{0,-22} | {1,8} | {2,9} | {3,8} | {4,8} | {5,8} | {6,7} | {7}",
            "Категория", "Пълни", "Липсващи", "Приети", "Одобрени", "Общо", "Здраве", "Препоръки"));
        sb.AppendLine("-----------------------------------------------------------------------------------------------------------------------");

        AppendRow(sb, "1/ Navbar (горен)", nav.Full, nav.Missing, nav.Skipped, nav.Approved, navTotal,
    nav.Missing > 0 ? $"Опция 3 -> 3 ({nav.Missing} липсв.)" : "Всичко е наред");

        AppendRow(sb, "2/ Footer (долен)", foot.Full, foot.Missing, foot.Skipped, foot.Approved, footTotal,
            foot.Missing > 0 ? $"Опция 3 -> 3 ({foot.Missing} липсв.)" : "Всичко е наред");

        AppendRow(sb, "3/ Copyright ©", copy.Full, copy.Missing, copy.Skipped, copy.Approved, copyTotal,
            copy.Missing > 0 ? $"Опция 3 -> 6 ({copy.Missing} липсв.)" : "Всичко е наред");

        AppendRow(sb, "4/ Съдържание (TOC)", toc.Full, toc.Missing, toc.Skipped, toc.Approved, tocTotal,
            toc.Missing > 0 ? $"Опция 3 -> 4 ({toc.Missing} липсв.)" : "Всичко е наред");

        AppendRow(sb, "5/ Карта Подмодули", map.Full, map.Missing, map.Skipped, map.Approved, mapTotal,
            map.Missing > 0 ? $"Опция 3 -> 5 ({map.Missing} липсв.)" : "Всичко е наред");

        sb.AppendLine("-----------------------------------------------------------------------------------------------------------------------");
        AppendRow(sb, "ОБЩО СТРУКТУРА", allFull, allMiss, allSkip, allApp, allTotal,
            allMiss > 0 ? $"{allMiss} елемента изискват действие" : "100% структурно покритие");
        sb.AppendLine();
    }

    private static void AppendRow(
        StringBuilder sb,
        string label,
        int full,
        int missing,
        int skipped,
        int approved,
        int total,
        string recommendation)
    {
        double health = total <= 0 ? 100.0 : ((full + approved) * 100.0) / total;
        sb.AppendLine(string.Format("{0,-22} | {1,8} | {2,9} | {3,8} | {4,8} | {5,8} | {6,6:F1}% | {7}",
            label, full, missing, skipped, approved, total, health, recommendation));
    }
}
