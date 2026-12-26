namespace LinkUnifier;

/// <summary>
/// За категории, които поддържат автоматична поправка от менюто.
/// </summary>
public interface IAutoFixableCategory : IAuditCategory
{
    string FixOptionHint { get; }
}
