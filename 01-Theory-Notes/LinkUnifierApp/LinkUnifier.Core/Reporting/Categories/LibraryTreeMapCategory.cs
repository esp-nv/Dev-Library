namespace LinkUnifier;

public static class LibraryTreeMapCategory
{
    public static CategoryReportDocument Build(FolderNode rootTree, string timestamp)
    {
        var rows = new List<List<string>>();
        CollectRows(rootTree, "", rows);

        return new CategoryReportDocument
        {
            FileSlug = "00-library-tree-map",
            CategoryName = "00/ Карта на библиотеката",
            Title = $"КАРТА НА СТРУКТУРАТА НА БИБЛИОТЕКАТА — {timestamp}",
            Subtitle = "Йерархия на домейни, подпапки и .md уроци",
            Headers = new List<string> { "Ниво", "Път", "README.md", "Брой уроци" },
            Rows = rows,
            FooterNote = "Библиотеката е празна."
        };
    }

    private static void CollectRows(FolderNode node, string prefix, List<List<string>> rows)
    {
        if (node.FolderName == "LinkUnifier") return;
        string path = string.IsNullOrEmpty(prefix) ? node.FolderName : $"{prefix}/{node.FolderName}";
        rows.Add(new List<string>
        {
            node.Depth.ToString(),
            path,
            node.HasReadme ? "Да" : "Не",
            node.Lessons.Count.ToString()
        });
        foreach (var sub in node.SubFolders)
            CollectRows(sub, path, rows);
    }
}
