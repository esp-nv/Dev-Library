namespace LinkUnifier;

public static class ReportsCatalogBuilder
{
    private static readonly Dictionary<string, string> KnownDescriptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["00-summary-report"] = "Главно обобщение: общо здраве, категории и разбивка по домейни",
        ["00-library-tree-map"] = "Пълна дървовидна карта на папките и уроците в библиотеката",
        ["01-approved-links"] = "Одобрени и реално приложени поправки по линкове",
        ["02-deleted-lines"] = "Изтрити редове при автоматично или интерактивно почистване",
        ["04-grouped-audit-report"] = "Всички счупени пътища и #anchor котви с предложения",
        ["04-wrong-relative-paths"] = "Счупени или грешни относителни пътища между файлове",
        ["04b-broken-anchors"] = "Невалидни вътрешни #anchor котви спрямо заглавията",
        ["05-empty-folders-report"] = "Празни папки без уроци или подмодули",
        ["05b-missing-readme"] = "Папки, в които липсва индексен файл README.md",
        ["05c-unindexed-lessons"] = "Уроци (.md), които не са описани в README.md",
        ["06-crud-operations-report"] = "Журнал на извършените CRUD операции при текущото пускане",
        ["07a-missing-navbar"] = "Уроци без навигационна лента (Navbar)",
        ["07b-missing-footer"] = "Уроци без долен колонтитул (Footer)",
        ["07c-missing-copyright"] = "Уроци без Copyright (©) ред",
        ["09-missing-target-files"] = "Линкове към несъществуващи целеви файлове",
        ["10-recommendations-report"] = "Препоръки за поправка, групирани по папки и файлове",
        ["12-structure-domain-breakdown"] = "Структурна разбивка по домейни (Navbar, Footer, Copyright, карта)"
    };

    public static CategoryReportDocument Build(
        IReadOnlyList<CategoryReportDocument> allDocs,
        IReadOnlyList<CategoryReportDocument> activeDocs)
    {
        var activeSet = new HashSet<string>(activeDocs.Select(d => d.FileSlug), StringComparer.OrdinalIgnoreCase);

        var rows = allDocs
            .OrderBy(d => d.FileSlug, StringComparer.OrdinalIgnoreCase)
            .Select(d =>
            {
                bool exported = activeSet.Contains(d.FileSlug);
                string purpose = KnownDescriptions.TryGetValue(d.FileSlug, out var desc)
                    ? desc
                    : d.CategoryName;

                return new List<string>
                {
                    d.FileSlug,
                    purpose,
                    exported ? "Генериран" : "Пропуснат (0 записа)",
                    exported ? "txt, md, csv, pdf" : "—"
                };
            })
            .ToList();

        return new CategoryReportDocument
        {
            FileSlug = "00-reports-catalog",
            CategoryName = "Каталог на експортираните отчети",
            Title = $"КАТАЛОГ НА ЕКСПОРТИРАНИТЕ ОТЧЕТИ ({activeDocs.Count} активни / {allDocs.Count} общо)",
            Subtitle = "Описва предназначението на всеки файл и наличните формати (txt / md / csv / pdf)",
            Headers = new List<string> { "Файл (slug)", "Каква информация съдържа", "Статус", "Формати" },
            Rows = rows,
            FooterNote = "Отчетите с 0 записа не се създават като празни файлове."
        };
    }
}
