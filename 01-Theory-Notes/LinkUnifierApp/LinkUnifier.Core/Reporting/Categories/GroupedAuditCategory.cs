namespace LinkUnifier;

public static class GroupedAuditCategory
{
    public static CategoryReportDocument Build(AuditStats stats, string timestamp)
    {
        var rows = stats.LastAuditIssues
            .Select(i => new List<string>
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

        return GroupedAuditReportFormatter.Build(timestamp, rows);
    }
}
