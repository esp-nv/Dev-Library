namespace LinkUnifier;

// ==================== 1. КАТЕГОРИИ ЗА ЛИНКОВЕ (наследяват AuditCategoryBase + IAutoFixableCategory) ====================

public sealed class MissingTargetFilesCategory : AuditCategoryBase, IAutoFixableCategory
{
    public override string Slug => "09-missing-target-files";
    public override string DisplayName => "Липсващи целеви файлове";
    public override string GroupName => "Линкове";
    protected override string ReportTitlePrefix => "ЛИПСВАЩИ ЦЕЛЕВИ ФАЙЛОВЕ (09)";
    protected override string[] TableHeaders => new[] { "Файл източник", "Ред", "Търсен файл", "Причина" };
    protected override string EmptyMessage => "🎉 Няма линкове към несъществуващи файлове!";
    public string FixOptionHint => "Опция 1 -> 1 (Автоматично търсене и поправка на преместени файлове)";

    public MissingTargetFilesCategory(AuditStats stats, int totalLinks)
    {
        var issues = stats.LastAuditIssues
            .Where(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува", StringComparison.OrdinalIgnoreCase))
            .OrderBy(i => i.RelativeFile)
            .ThenBy(i => i.LineNumber)
            .ToList();

        ProblemCount = issues.Count;
        TotalCount = totalLinks;
        DetailRows = issues.Select(i => new[] { i.RelativeFile, i.LineNumber.ToString(), i.LinkTarget, i.Reason }).ToList();
    }
}

public sealed class WrongRelativePathsCategory : AuditCategoryBase, IAutoFixableCategory
{
    public override string Slug => "04-wrong-relative-paths";
    public override string DisplayName => "Грешни относителни пътища";
    public override string GroupName => "Линкове";
    protected override string ReportTitlePrefix => "СЧУПЕНИ ОТНОСИТЕЛНИ ПЪТИЩА (04)";
    protected override string[] TableHeaders => new[] { "Файл източник", "Ред", "Текущ линк", "Причина" };
    protected override string EmptyMessage => "🎉 Всички относителни пътища към съществуващи файлове са валидни!";
    public string FixOptionHint => "Опция 1 -> 1 (Автоматично преизчисляване на относителния път)";

    public WrongRelativePathsCategory(AuditStats stats, int totalLinks)
    {
        var issues = stats.LastAuditIssues
            .Where(i => !i.IsAnchorOnly && !i.Reason.Contains("не съществува", StringComparison.OrdinalIgnoreCase))
            .OrderBy(i => i.RelativeFile)
            .ThenBy(i => i.LineNumber)
            .ToList();

        ProblemCount = issues.Count;
        TotalCount = totalLinks;
        DetailRows = issues.Select(i => new[] { i.RelativeFile, i.LineNumber.ToString(), i.LinkTarget, i.Reason }).ToList();
    }
}

public sealed class BrokenAnchorsCategory : AuditCategoryBase, IAutoFixableCategory
{
    public override string Slug => "04b-broken-anchors";
    public override string DisplayName => "Счупени #anchor котви";
    public override string GroupName => "Линкове";
    protected override string ReportTitlePrefix => "СЧУПЕНИ #ANCHOR КОТВИ";
    protected override string[] TableHeaders => new[] { "Файл източник", "Ред", "Котва (#anchor)", "Причина" };
    protected override string EmptyMessage => "🎉 Всички #anchor котви съвпадат със заглавията!";
    public string FixOptionHint => "Опция 1 -> 2 (Синхронизация на #anchor котви)";

    public BrokenAnchorsCategory(AuditStats stats, int totalAnchors)
    {
        var issues = stats.LastAuditIssues
            .Where(i => i.IsAnchorOnly)
            .OrderBy(i => i.RelativeFile)
            .ThenBy(i => i.LineNumber)
            .ToList();

        ProblemCount = issues.Count;
        TotalCount = totalAnchors;
        DetailRows = issues.Select(i => new[] { i.RelativeFile, i.LineNumber.ToString(), i.LinkTarget, i.Reason }).ToList();
    }
}

// ==================== 2. КАТЕГОРИИ ЗА СТРУКТУРА И MARKDOWN ====================

public sealed class EmptyFoldersCategory : AuditCategoryBase
{
    public override string Slug => "05-empty-folders-report";
    public override string DisplayName => "Празни папки";
    public override string GroupName => "Структура";
    protected override string ReportTitlePrefix => "ПРАЗНИ ПАПКИ ОТ DFS ОБХОЖДАНЕТО (05)";
    protected override string[] TableHeaders => new[] { "Директория" };
    protected override string EmptyMessage => "🎉 Няма празни директории в библиотеката!";

    public EmptyFoldersCategory(LibraryHealthSnapshot health, int totalFolders)
    {
        ProblemCount = health.EmptyDirs.Count;
        TotalCount = totalFolders;
        DetailRows = health.EmptyDirs.Select(d => new[] { d }).ToList();
    }
}

public sealed class MissingReadmeCategory : AuditCategoryBase
{
    public override string Slug => "05b-missing-readme";
    public override string DisplayName => "Папки без README.md";
    public override string GroupName => "Структура";
    protected override string ReportTitlePrefix => "ПАПКИ БЕЗ README.MD";
    protected override string[] TableHeaders => new[] { "Директория" };
    protected override string EmptyMessage => "🎉 Всяка непразна папка има README.md!";

    public MissingReadmeCategory(LibraryHealthSnapshot health, int totalFolders)
    {
        ProblemCount = health.MissingReadmeFolders.Count;
        TotalCount = totalFolders;
        DetailRows = health.MissingReadmeFolders.Select(d => new[] { d }).ToList();
    }
}

public sealed class UnindexedLessonsCategory : AuditCategoryBase
{
    public override string Slug => "05c-unindexed-lessons";
    public override string DisplayName => "Неиндексирани уроци в README";
    public override string GroupName => "Структура";
    protected override string ReportTitlePrefix => "НЕИНДЕКСИРАНИ УРОЦИ В README.MD";
    protected override string[] TableHeaders => new[] { "Файл урок" };
    protected override string EmptyMessage => "🎉 Всички уроци са описани в съответния README.md!";

    public UnindexedLessonsCategory(LibraryHealthSnapshot health, int totalLessons)
    {
        ProblemCount = health.UnindexedFiles.Count;
        TotalCount = totalLessons;
        DetailRows = health.UnindexedFiles.Select(f => new[] { f }).ToList();
    }
}

public sealed class NavbarHealthCategory : AuditCategoryBase, IAutoFixableCategory
{
    public override string Slug => "07a-missing-navbar";
    public override string DisplayName => "Файлове без Navbar";
    public override string GroupName => "Структура";
    protected override string ReportTitlePrefix => "УРОЦИ БЕЗ ГОРНА НАВИГАЦИЯ (NAVBAR)";
    protected override string[] TableHeaders => new[] { "Файл урок" };
    protected override string EmptyMessage => "🎉 Всички уроци имат валиден Navbar!";
    public string FixOptionHint => "Опция 3 -> 1 (Генериране и синхронизация на Navbar)";

    public NavbarHealthCategory(LibraryHealthSnapshot health, AuditStats stats)
    {
        ProblemCount = health.MissingNavbarFiles.Count;
        TotalCount = stats.NavbarTotals.Full + stats.NavbarTotals.Missing + stats.NavbarTotals.Skipped;
        DetailRows = health.MissingNavbarFiles.Select(f => new[] { f }).ToList();
    }
}

public sealed class FooterHealthCategory : AuditCategoryBase, IAutoFixableCategory
{
    public override string Slug => "07b-missing-footer";
    public override string DisplayName => "Файлове без Footer";
    public override string GroupName => "Структура";
    protected override string ReportTitlePrefix => "УРОЦИ БЕЗ ДОЛЕН КОЛОНТИТУЛ (FOOTER)";
    protected override string[] TableHeaders => new[] { "Файл урок" };
    protected override string EmptyMessage => "🎉 Всички уроци имат валиден Footer!";
    public string FixOptionHint => "Опция 3 -> 2 (Генериране и синхронизация на Footer)";

    public FooterHealthCategory(LibraryHealthSnapshot health, AuditStats stats)
    {
        ProblemCount = health.MissingFooterFiles.Count;
        TotalCount = stats.FooterTotals.Full + stats.FooterTotals.Missing + stats.FooterTotals.Skipped;
        DetailRows = health.MissingFooterFiles.Select(f => new[] { f }).ToList();
    }
}

public sealed class CopyrightHealthCategory : AuditCategoryBase, IAutoFixableCategory
{
    public override string Slug => "07c-missing-copyright";
    public override string DisplayName => "Файлове без Copyright (©)";
    public override string GroupName => "Структура";
    protected override string ReportTitlePrefix => "УРОЦИ БЕЗ COPYRIGHT (©)";
    protected override string[] TableHeaders => new[] { "Файл урок" };
    protected override string EmptyMessage => "🎉 Всички уроци съдържат Copyright!";
    public string FixOptionHint => "Опция 3 -> 4 (Добавяне на Copyright ред)";

    public CopyrightHealthCategory(LibraryHealthSnapshot health, AuditStats stats)
    {
        ProblemCount = health.MissingCopyrightFiles.Count;
        TotalCount = stats.CopyrightTotals.Full + stats.CopyrightTotals.Missing + stats.CopyrightTotals.Skipped;
        DetailRows = health.MissingCopyrightFiles.Select(f => new[] { f }).ToList();
    }
}
