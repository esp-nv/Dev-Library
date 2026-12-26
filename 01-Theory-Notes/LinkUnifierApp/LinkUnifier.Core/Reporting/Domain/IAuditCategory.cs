namespace LinkUnifier;

/// <summary>
/// Задължителен договор за всяка одитна категория (общ за всички).
/// </summary>
public interface IAuditCategory
{
    string Slug { get; }
    string DisplayName { get; }
    string GroupName { get; } // "Линкове" | "Структура" | "Дневник"
    int ProblemCount { get; }
    int TotalCount { get; }
    IReadOnlyList<string[]> DetailRows { get; }
    bool IsConsistent { get; }
    CategoryReportDocument ToReportDocument(string timestamp);
}
