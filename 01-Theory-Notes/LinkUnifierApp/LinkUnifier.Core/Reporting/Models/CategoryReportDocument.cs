namespace LinkUnifier;

public sealed class ReportTableSection
{
    public string SectionTitle { get; init; } = "";
    public List<string> Headers { get; init; } = new();
    public List<List<string>> Rows { get; init; } = new();
    public string Note { get; init; } = "";
}

public sealed class CategoryReportDocument
{
    public string FileSlug { get; init; } = "";     // напр. "04-grouped-audit-report"
    public string CategoryName { get; init; } = ""; // напр. "4/ Счупени линкове"
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public List<string> Headers { get; init; } = new();
    public List<List<string>> Rows { get; init; } = new();
    public string FooterNote { get; init; } = "";
    public List<ReportTableSection> ExtraSections { get; init; } = new();
    public List<string> RawPreformattedBlocks { get; init; } = new();
}
