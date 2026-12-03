using System.Text;

namespace LinkUnifier;

public static class DomainBreakdownsCategory
{
    public static CategoryReportDocument BuildLinksBreakdown(
        FolderNode rootTree,
        AuditStats stats,
        LibraryHealthSnapshot health,
        string timestamp)
    {
        var shortSb = new StringBuilder();
        DomainBreakdownTableBuilder.Append(shortSb, rootTree, stats, health, foldersOnly: true);

        var fullSb = new StringBuilder();
        DomainBreakdownTableBuilder.Append(fullSb, rootTree, stats, health, foldersOnly: false);

        return new CategoryReportDocument
        {
            FileSlug = "11-links-domain-breakdown",
            CategoryName = "11/ Разбивка на линкове по домейни",
            Title = $"РАЗБИВКА НА ЛИНКОВЕ ПО ДОМЕЙНИ — {timestamp}",
            Subtitle = "Отгоре: Съкратен преглед (Домейни и Подпапки) | Отдолу: Пълен детайлен изглед с файловете",
            RawPreformattedBlocks = new List<string>
            {
                shortSb.ToString(),
                fullSb.ToString()
            }
        };
    }

    public static CategoryReportDocument BuildStructureBreakdown(
        FolderNode rootTree,
        AuditStats stats,
        LibraryHealthSnapshot health,
        string rootNotesDir,
        Encoding enc,
        string timestamp)
    {
        var shortSb = new StringBuilder();
        StructureDomainTableBuilder.Append(shortSb, rootTree, stats, health, rootNotesDir, enc, foldersOnly: true);

        var fullSb = new StringBuilder();
        StructureDomainTableBuilder.Append(fullSb, rootTree, stats, health, rootNotesDir, enc, foldersOnly: false);

        return new CategoryReportDocument
        {
            FileSlug = "12-structure-domain-breakdown",
            CategoryName = "12/ Структурна разбивка по домейни",
            Title = $"СТРУКТУРНА РАЗБИВКА ПО ДОМЕЙНИ — {timestamp}",
            Subtitle = "Отгоре: Съкратен преглед (Домейни и Подпапки) | Отдолу: Пълен детайлен изглед с файловете",
            RawPreformattedBlocks = new List<string>
            {
                shortSb.ToString(),
                fullSb.ToString()
            }
        };
    }
}
