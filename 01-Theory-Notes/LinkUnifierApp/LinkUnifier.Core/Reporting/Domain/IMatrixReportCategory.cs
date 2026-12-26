namespace LinkUnifier;

/// <summary>
/// Договор за специални структурни/обобщени отчети ("Роботи"), които нямат
/// стандартен списък от проблеми, а строят матрица или йерархична карта.
/// </summary>
public interface IMatrixReportCategory
{
    string Slug { get; }
    string DisplayName { get; }
    CategoryReportDocument ToReportDocument(string timestamp);
}

/// <summary>
/// Базов клас за матрични отчети ("Роботи") като 00-summary-report и 01-library-tree-map.
/// </summary>
public abstract class MatrixReportCategoryBase : IMatrixReportCategory
{
    public abstract string Slug { get; }
    public abstract string DisplayName { get; }
    protected abstract string ReportTitlePrefix { get; }
    protected abstract string[] MatrixHeaders { get; }
    protected abstract string EmptyMessage { get; }

    protected abstract IEnumerable<string[]> BuildMatrixRows();
    protected virtual string BuildSubtitle() => DisplayName;

    public CategoryReportDocument ToReportDocument(string timestamp)
    {
        var matrixRows = BuildMatrixRows().Select(r => r.ToList()).ToList();

        var rows = matrixRows.Count > 0
            ? matrixRows
            : new List<List<string>> { new() { EmptyMessage } };

        var headers = matrixRows.Count > 0
            ? MatrixHeaders.ToList()
            : new List<string> { "Статус" };

        return new CategoryReportDocument
        {
            FileSlug = Slug,
            CategoryName = DisplayName,
            Title = $"{ReportTitlePrefix} — {timestamp}",
            Subtitle = BuildSubtitle(),
            Headers = headers,
            Rows = rows,
            FooterNote = matrixRows.Count == 0 ? EmptyMessage : $"Общо редове: {matrixRows.Count}"
        };
    }
}
