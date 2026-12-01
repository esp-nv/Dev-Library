namespace LinkUnifier;

public static class SimpleListCategoryFactory
{
    public static CategoryReportDocument FromItems(
        string fileSlug,
        string categoryName,
        string title,
        string columnHeader,
        IEnumerable<string> items,
        string emptyMessage)
    {
        var rows = items
            .Select((item, idx) => new List<string> { (idx + 1).ToString(), item })
            .ToList();

        return new CategoryReportDocument
        {
            FileSlug = fileSlug,
            CategoryName = categoryName,
            Title = $"{title} ({rows.Count} бр.)",
            Headers = new List<string> { "#", columnHeader },
            Rows = rows,
            FooterNote = emptyMessage
        };
    }
}
