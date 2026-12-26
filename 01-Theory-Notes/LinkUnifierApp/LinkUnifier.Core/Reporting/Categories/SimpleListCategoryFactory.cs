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
        return LogEntriesReportFormatter.Build(
            fileSlug,
            categoryName,
            $"{title} ({itemList.Count} бр.)",
            $"Категория: {categoryName} | Общо записи: {itemList.Count}",
            itemList,
            emptyMessage);
    }
}
