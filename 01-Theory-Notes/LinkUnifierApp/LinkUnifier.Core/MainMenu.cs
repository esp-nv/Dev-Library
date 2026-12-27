namespace LinkUnifier;

public enum MenuId
{
    Root,
    StructureAudit,
    StructureCrud,
    CrudFolderAudit,
    CrudCreate,
    CrudEdit,
    CrudRename,
    CrudDelete,
    CrudBack,
    TemplatesAndSync,
    TemplatesAuditReadOnly,
    TemplatesQuickSync,
    TemplatesNavbarFooter,
    TemplatesToc,
    TemplatesMap,
    TemplatesCopyright,
    LinkAuditHub,
    AuditReadOnly,
    AuditReadOnlyFullAndShort,
    AuditReadOnlyShort,
    AuditReadOnlyDomains,
    FixAllBroken,
    FixAnchorsOnly,
    FixMissingFilesOnly,
    ExternalUrls,
    AuditByCategories,
    AuditByDomainFolderFile,
    LinkAuditBack,
    GenerateAllReports,
    FullExtendedCycle,
    FullShortCycle,
    ExtraReadmes,
    ResetHistoryAndReports,
    DemoMode,
    AuditHistory,
    SandboxHub,
    SandboxShortAudit,
    SandboxFullAudit,
    SandboxByCategories,
    SandboxByDomainFolderFile,
    SandboxReset,
    SandboxBack,
    ResetTestFiles,
    ClearScreen,
    RebuildAndRestart,
    Exit,
    AuditActionApprove,
    AuditActionSkip,
    AuditActionMarkInProgress,
    AuditActionChangePathOnly,
    AuditActionChangeTextAndPath,
    AuditActionDeleteLine,
    AuditActionApproveAllRemaining,
    AuditActionOpenInVsCode,
    AuditActionBatchReplaceSameLink,
    AuditActionStop
}

public sealed record MenuOption(
    string Key,
    string Label,
    IReadOnlyList<MenuOption>? SubItems = null);

public sealed record MenuLevel(
    string Path,
    string? ParentPath,
    MenuOption? Current,
    IReadOnlyList<MenuOption> Items);

public sealed class MenuTreeNode
{
    public MenuTreeNode(
        MenuId id,
        string key,
        string label,
        params MenuTreeNode[] children)
    {
        Id = id;
        Key = key;
        Label = label;
        Children = children;

        foreach (var child in children)
            child.Parent = this;
    }

    public MenuId Id { get; }
    public string Key { get; }
    public string Label { get; }
    public MenuTreeNode? Parent { get; private set; }
    public IReadOnlyList<MenuTreeNode> Children { get; }

    public string GetNumericPath()
    {
        var segments = new Stack<string>();
        for (var current = this; current is not null && !string.IsNullOrEmpty(current.Key); current = current.Parent)
            segments.Push(current.Key);

        return string.Join('/', segments);
    }

    public IEnumerable<MenuTreeNode> SelfAndDescendants()
    {
        yield return this;
        foreach (var child in Children)
        {
            foreach (var descendant in child.SelfAndDescendants())
                yield return descendant;
        }
    }

    public MenuOption ToMenuOption() =>
        new(
            Key,
            Label,
            Children.Count > 0
                ? Children.Select(c => c.ToMenuOption()).ToList()
                : null);
}

public static class MainMenu
{
    private static MenuTreeNode[] CreateInteractiveAuditActions() =>
    [
        new(MenuId.AuditActionApprove, "1", "Одобри предложението"),
        new(MenuId.AuditActionSkip, "2", "Пропусни"),
        new(MenuId.AuditActionMarkInProgress, "3", "Маркирай *(в разработка)* (без линк)"),
        new(MenuId.AuditActionChangePathOnly, "4", "Промени САМО пътя (избор от топ 5 файла или свой път)"),
        new(MenuId.AuditActionChangeTextAndPath, "5", "Промени И текста [текст], И пътя (път)"),
        new(MenuId.AuditActionDeleteLine, "6", "Изтрий целия ред"),
        new(MenuId.AuditActionApproveAllRemaining, "7", "Одобри всички останали до края"),
        new(MenuId.AuditActionOpenInVsCode, "8", "Отвори отново файла във VS Code на този ред"),
        new(MenuId.AuditActionBatchReplaceSameLink, "9", "Поправи САМО този линк в други файлове (масово / файл / папка / домейн)"),
        new(MenuId.AuditActionStop, "0", "Спри одита")
    ];

    public static MenuTreeNode Root { get; } = new(
        MenuId.Root,
        "",
        "Главно меню",
        new(MenuId.StructureAudit, "1", "Пълен одит на структурата (library-map.json + визуална таблица/йерархия .md)"),
        new(MenuId.StructureCrud, "2", "CRUD управление на файлове и папки (подменю: одит, създаване, редакция, преименуване, изтриване)",
            new(MenuId.CrudFolderAudit, "1", "Одит на папка (празни папки, липсващ README.md и неномерирани файлове)"),
            new(MenuId.CrudCreate, "2", "Създаване на нов файл или папка (с готов шаблон)"),
            new(MenuId.CrudEdit, "3", "Редакция на файл (търсене по име от картата + отваряне във VS Code)"),
            new(MenuId.CrudRename, "4", "Преименуване, преномериране и масова смяна на модулен префикс (00- -> 02-)"),
            new(MenuId.CrudDelete, "5", "Изтриване на файл или папка (с двойно предупреждение)"),
            new(MenuId.CrudBack, "0", "Обратно към Главното меню")),
        new(MenuId.TemplatesAndSync, "3", "Управление на структура и шаблони (Navbar, Footer, Copyright ©, TOC, Карта + авто-синхронизация)",
            new(MenuId.TemplatesAuditReadOnly, "1", "Одит (Read-Only):"),
            new(MenuId.TemplatesQuickSync, "2", "Бърза авто-синхронизация на цялата библиотека (с преглед на параметри и потвърждение)"),
            new(MenuId.TemplatesNavbarFooter, "3", "Интерактивен CRUD: Navbar + Footer (избор на файл/папка/домейн, изглед, одит, изтриване)"),
            new(MenuId.TemplatesToc, "4", "Интерактивен CRUD: Съдържание на темата (TOC)"),
            new(MenuId.TemplatesMap, "5", "Интерактивен CRUD: Карта на Подмодулите (MAP)"),
            new(MenuId.TemplatesCopyright, "6", "Интерактивен CRUD: Copyright © подпис")),
        new(MenuId.LinkAuditHub, "4", "Одит и поправка на линкове, #anchor котви и външни URL (всички, само котви, липсващи файлове, http)",
            new(MenuId.AuditReadOnly, "1", "Одит на линкове и котви (Read-Only):",
                new(MenuId.AuditReadOnlyFullAndShort, "10", "Пълен + Съкратен заедно (и двете таблици)"),
                new(MenuId.AuditReadOnlyShort, "11", "Съкратен одит по категории (1/ Линкове, 2/ #anchor, 3/ Външни URL)"),
                new(MenuId.AuditReadOnlyDomains, "12", "Пълен одит по домейни (подробна разбивка по папки)")),
            new(MenuId.FixAllBroken, "2", "Поправка на ВСИЧКИ счупени линкове + #anchor котви (пълен интерактивен одит)", CreateInteractiveAuditActions()),
            new(MenuId.FixAnchorsOnly, "3", "Поправка САМО на вътрешни котви (#anchors)", CreateInteractiveAuditActions()),
            new(MenuId.FixMissingFilesOnly, "4", "Поправка САМО на линкове към несъществуващи файлове (текст + път)", CreateInteractiveAuditActions()),
            new(MenuId.ExternalUrls, "5", "Външни URL линкове (http/https - преглед на списъка + проверка за невалидни)"),
            new(MenuId.AuditByCategories, "6", "Одит по категории (филтриране по избрани одитни категории - съкратен/пълен)"),
            new(MenuId.AuditByDomainFolderFile, "7", "Одит по домейн / папка / файл (навигация + всички проблеми по категории)"),
            new(MenuId.LinkAuditBack, "0", "Изход към главното меню")),
        new(MenuId.GenerateAllReports, "5", "Генериране на всички отделни отчети в папка reports/"),
        new(MenuId.FullExtendedCycle, "6", "Пълен разширен цикъл (1 -> 2 -> 3 -> 4 -> 5 -> 8 с избор на всяка стъпка)"),
        new(MenuId.FullShortCycle, "7", "Пълен съкратен цикъл (САМО одит на всичко + генериране на всички отчети)"),
        new(MenuId.ExtraReadmes, "8", "Допълнителни README.md / # 01–00. Intro подмодули с авто-номер и котва"),
        new(MenuId.ResetHistoryAndReports, "9", "Изчистване на историята и отчетите (Reset за нова библиотека / чист старт)"),
        new(MenuId.DemoMode, "10", "Демо режим (сканиране на samples/demo-library -> samples/demo-reports)"),
        new(MenuId.AuditHistory, "11", "История на одитите и поправките по дати (преглед, търсене и прогрес във времето)"),
        new(MenuId.SandboxHub, "12", "Sandbox & Experimental център (текущ: EXPERIMENTAL)",
            new(MenuId.SandboxShortAudit, "1", "Съкратен одит (бърз преглед на ActiveNotes в 1 компактна таблица)"),
            new(MenuId.SandboxFullAudit, "2", "Пълен одит (обобщени таблици по домейни/подпапки + отчети в 4 формата)"),
            new(MenuId.SandboxByCategories, "3", "По категории (филтриране по избрани одитни категории - съкратен/пълен)"),
            new(MenuId.SandboxByDomainFolderFile, "4", "По домейн / папка / файл (навигация + всички проблеми по категории)"),
            new(MenuId.SandboxReset, "5", "Ресет (изчистване на кеш/отчети + чисто повторно сканиране)"),
            new(MenuId.SandboxBack, "0", "Назад")),
        new(MenuId.ResetTestFiles, "13", "Нулирай тестовите файлове (ActiveNotes <- TemplateBrokenNotes)"),
        new(MenuId.ClearScreen, "99", "Изчисти екрана (99 / C)"),
        new(MenuId.RebuildAndRestart, "00", "Прекомпилирай и рестартирай LinkUnifier"),
        new(MenuId.Exit, "0", "Изход"));

    public static IReadOnlyDictionary<MenuId, MenuTreeNode> ById { get; } =
        Root.SelfAndDescendants()
            .GroupBy(n => n.Id)
            .ToDictionary(g => g.Key, g => g.First());

    public static IReadOnlyList<MenuOption> InteractiveAuditActions { get; } =
        CreateInteractiveAuditActions()
            .Select(n => n.ToMenuOption())
            .ToList();

    public static IReadOnlyList<MenuOption> Items { get; } =
        Root.Children
            .Select(n => n.ToMenuOption())
            .ToList();

    public static MenuLevel Resolve(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return new("", null, null, Items);

        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var active = new List<string>();
        IReadOnlyList<MenuOption> currentList = Items;
        MenuOption? current = null;

        foreach (var part in parts)
        {
            var next = currentList.FirstOrDefault(x => x.Key == part);
            if (next?.SubItems is not { Count: > 0 })
                break;

            active.Add(next.Key);
            current = next;
            currentList = next.SubItems;
        }

        var resolvedPath = string.Join('/', active);
        var parentPath = active.Count > 1 ? string.Join('/', active[..^1]) : "";
        return new(resolvedPath, active.Count > 0 ? parentPath : null, current, currentList);
    }
}
