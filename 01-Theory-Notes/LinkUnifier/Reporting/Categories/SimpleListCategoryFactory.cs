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
        var itemList = items.ToList();

        if (itemList.Count == 0)
        {
            return new CategoryReportDocument
            {
                FileSlug = fileSlug,
                CategoryName = categoryName,
                Title = $"{title} (0 бр.)",
                Subtitle = $"Категория: {categoryName} | Записи: 0 | Статус: Без промени / 0 проблема",
                Headers = new List<string> { "Категория", "Записи", "Статус" },
                Rows = new List<List<string>>
                {
                    new() { categoryName, "0", "—" }
                },
                FooterNote = emptyMessage,
                RawPreformattedBlocks = new List<string> { emptyMessage }
            };
        }

        var rows = itemList
            .Select((item, idx) => new List<string> { (idx + 1).ToString(), item })
            .ToList();

        return new CategoryReportDocument
        {
            FileSlug = fileSlug,
            CategoryName = categoryName,
            Title = $"{title} ({rows.Count} бр.)",
            Subtitle = $"Категория: {categoryName} | Общо записи: {rows.Count}",
            Headers = new List<string> { "#", columnHeader },
            Rows = rows,
            FooterNote = $"Общо записи: {rows.Count}"
        };
    }
}