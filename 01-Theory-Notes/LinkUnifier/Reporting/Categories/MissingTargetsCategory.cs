namespace LinkUnifier;

public static class MissingTargetsCategory
{
    public static CategoryReportDocument Build(AuditStats stats, string timestamp)
    {
        var rows = stats.LastAuditIssues
            .Where(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува"))
            .Select(i => new System.Collections.Generic.List<string>
            {
                i.Id.ToString(),
                i.RelativeFile,
                i.LineNumber.ToString(),
                i.LinkTarget,
                i.OriginalLink
            })
            .ToList();

        return new CategoryReportDocument
        {
            FileSlug = "09-missing-target-files",
            CategoryName = "09/ Липсващи целеви файлове",
            Title = $"ЛИНКОВЕ КЪМ НЕСЪЩЕСТВУВАЩИ ФАЙЛОВЕ ({rows.Count} бр.) — {timestamp}",
            Subtitle = "Референции сочещи към несъществуващи .md документи",
            Headers = new() { "ID", "Изходен файл", "Ред", "Липсващ целеви път", "Оригинален линк" },
            Rows = rows,
            FooterNote = "🎉 Всички линкове сочат към съществуващи файлове!"
        };
    }
}
