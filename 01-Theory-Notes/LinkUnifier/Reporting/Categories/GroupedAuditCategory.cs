namespace LinkUnifier;

public static class GroupedAuditCategory
{
    public static CategoryReportDocument Build(AuditStats stats, string timestamp)
    {
        var rows = stats.LastAuditIssues
            .Select(i => new System.Collections.Generic.List<string>
            {
                i.Id.ToString(),
                i.IsAnchorOnly ? "2/ #anchor" : "1/ Линк",
                i.RelativeFile,
                i.LineNumber.ToString(),
                i.OriginalLink,
                i.ProposedReplacement,
                i.Reason
            })
            .ToList();

        return new CategoryReportDocument
        {
            FileSlug = "04-grouped-audit-report",
            CategoryName = "04/ Счупени линкове и #котви",
            Title = $"ГРУПИРАН ОДИТ ПО ФАЙЛ ({rows.Count} бр.) — {timestamp}",
            Subtitle = "Всички открити счупени относителни пътища и #anchor котви",
            Headers = new() { "ID", "Тип", "Файл", "Ред", "Оригинален линк", "Предложение", "Причина" },
            Rows = rows,
            FooterNote = "🎉 Няма открити счупени линкове или невалидни котви!"
        };
    }
}
