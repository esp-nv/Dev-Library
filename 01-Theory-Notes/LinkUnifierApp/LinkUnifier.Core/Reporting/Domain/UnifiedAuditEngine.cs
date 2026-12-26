using System.Text;

namespace LinkUnifier;

/// <summary>
/// ЕДИНСТВЕН ИЗТОЧНИК НА ИСТИНАТА (Single Source of Truth) за целия одит.
/// Изчислява всички категории 1 път, валидира консистентността им (QA)
/// и предоставя готовите данни за конзолата, Sandbox и 5-те експортни формата.
/// </summary>
public sealed class UnifiedAuditSnapshot
{
    public string Timestamp { get; init; } = "";
    public FolderNode RootTree { get; init; } = null!;
    public LibraryHealthSnapshot Health { get; init; } = null!;

    public int TotalDomains { get; init; }
    public int TotalModules { get; init; }
    public int TotalLessons { get; init; }
    public int TotalLinks { get; init; }
    public int TotalAnchors { get; init; }

    public IReadOnlyList<AuditCategoryBase> AllCategories { get; init; } = Array.Empty<AuditCategoryBase>();
    public IReadOnlyList<string> QaConsistencyWarnings { get; init; } = Array.Empty<string>();

    public T GetCategory<T>() where T : AuditCategoryBase =>
        AllCategories.OfType<T>().First();
}

public static class UnifiedAuditEngine
{
    public static UnifiedAuditSnapshot Run(
        FolderNode rootTree,
        AuditStats stats,
        string rootNotesDir,
        string reportsDir,
        LinkUnifierConfig cfg,
        string timestamp)
    {
        Encoding enc = TreeScanner.ResolveEncoding(cfg.FileEncoding);
        var health = LibraryHealthAnalyzer.Analyze(rootTree, stats, rootNotesDir, reportsDir, enc);

        int totalDomains = rootTree.SubFolders.Count;
        int totalModules = 0;
        int totalLessons = 0;

        foreach (var d in rootTree.SubFolders)
        {
            var (mods, less) = TreeScanner.CountDomainItems(d);
            totalModules += mods;
            totalLessons += less;
        }

        int totalFolders = totalDomains + totalModules;

        int validLinks = stats.ValidRefs.Count(v => !v.IsAnchorOnly);
        int validAnchors = stats.ValidRefs.Count(v => v.IsAnchorOnly);
        int brokenLinks = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly);
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);

        int totalLinks = validLinks + brokenLinks;
        int totalAnchors = validAnchors + brokenAnchors;

        var categories = new List<AuditCategoryBase>
        {
            // Група 1: Линкове (IAutoFixableCategory)
            new MissingTargetFilesCategory(stats, totalLinks),
            new WrongRelativePathsCategory(stats, totalLinks),
            new BrokenAnchorsCategory(stats, totalAnchors),

            // Група 2: Структура и Markdown
            new EmptyFoldersCategory(health, totalFolders),
            new MissingReadmeCategory(health, totalFolders),
            new UnindexedLessonsCategory(health, totalLessons),
            new NavbarHealthCategory(health, stats),
            new FooterHealthCategory(health, stats),
            new CopyrightHealthCategory(health, stats)
        };

        // Вградена QA самопроверка на всяка категория
        var qaWarnings = new List<string>();
        foreach (var cat in categories)
        {
            if (!cat.IsConsistent)
                qaWarnings.Add($"[QA РАЗМИНАВАНЕ] {cat.DisplayName}: ProblemCount={cat.ProblemCount}, но DetailRows={cat.DetailRows.Count}");
        }

        return new UnifiedAuditSnapshot
        {
            Timestamp = timestamp,
            RootTree = rootTree,
            Health = health,
            TotalDomains = totalDomains,
            TotalModules = totalModules,
            TotalLessons = totalLessons,
            TotalLinks = totalLinks,
            TotalAnchors = totalAnchors,
            AllCategories = categories,
            QaConsistencyWarnings = qaWarnings
        };
    }
}
