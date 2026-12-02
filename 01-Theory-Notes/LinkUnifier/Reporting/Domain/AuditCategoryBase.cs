namespace LinkUnifier;

/// <summary>
/// Абстрактен базов клас за всички одитни категории с проблемни списъци.
/// Съдържа единствената формула за HealthPercent и QA проверка на консистентността.
/// </summary>
public abstract class AuditCategoryBase : IHealthScoredCategory
{
    public abstract string Slug { get; }
    public abstract string DisplayName { get; }
    public abstract string GroupName { get; }
    protected abstract string ReportTitlePrefix { get; }
    protected abstract string[] TableHeaders { get; }
    protected abstract string EmptyMessage { get; }

    public int ProblemCount { get; protected set; }
    public int TotalCount { get; protected set; }
    public IReadOnlyList<string[]> DetailRows { get; protected set; } = Array.Empty<string[]>();

    // Единствена формула за Здраве (%) в цялата програма — 0 магически числа!
    public double HealthPercent
    {
        get
        {
            if (TotalCount <= 0) return 100.0;
            int healthy = Math.Max(0, Math.Min(TotalCount - ProblemCount, TotalCount));
            return (healthy * 100.0) / TotalCount;
        }
    }

    // Вградена QA самопроверка: броят в обобщената таблица == броя редове в детайлния файл!
    public bool IsConsistent => DetailRows.Count == ProblemCount;

    public virtual CategoryReportDocument ToReportDocument(string timestamp)
    {
        var rows = DetailRows.Count > 0
            ? DetailRows.Select(r => r.ToList()).ToList()
            : new List<List<string>> { new() { EmptyMessage } };

        var headers = DetailRows.Count > 0
            ? TableHeaders.ToList()
            : new List<string> { "Статус" };

        return new CategoryReportDocument
        {
            FileSlug = Slug,
            CategoryName = DisplayName,
            Title = $"{ReportTitlePrefix} — {timestamp}",
            Subtitle = $"Категория: {DisplayName} | Проблемни: {ProblemCount} / Общо: {TotalCount} | Здраве: {HealthPercent:F1}%",
            Headers = headers,
            Rows = rows,
            FooterNote = DetailRows.Count == 0 ? EmptyMessage : $"Общо записи: {DetailRows.Count}"
        };
    }
}
