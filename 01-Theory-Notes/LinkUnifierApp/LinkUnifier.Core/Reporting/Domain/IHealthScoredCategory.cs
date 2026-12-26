namespace LinkUnifier;

/// <summary>
/// Способност: Категорията има измерим процент на здраве (0.0% - 100.0%).
/// Информационните дневници НЕ го имплементират и в таблицата изписват "—".
/// </summary>
public interface IHealthScoredCategory : IAuditCategory
{
    double HealthPercent { get; }
}
