namespace LinkUnifier;

public static class RecommendationsCategory
{
    public static CategoryReportDocument Build(AuditStats stats, LibraryHealthSnapshot health, string timestamp)
    {
        int missingFiles = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && i.Reason.Contains("не съществува"));
        int wrongPaths = stats.LastAuditIssues.Count(i => !i.IsAnchorOnly && !i.Reason.Contains("не съществува"));
        int brokenAnchors = stats.LastAuditIssues.Count(i => i.IsAnchorOnly);
        int totalBroken = missingFiles + wrongPaths + brokenAnchors;

        int uniqueExt = stats.ExternalLinks.Select(e => e.Url).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var badExt = stats.ExternalLinks.Where(e => !e.IsValidSyntax).ToList();

        var rows = new List<List<string>>();

        void AddRow(string category, string status, string target, string actionHint)
            => rows.Add(new List<string> { category, status, target, actionHint });

        if (health.MissingReadmeFolders.Count == 0)
            AddRow("Папки без README.md", "ОК (0 бр.)", "—", "Всички непразни папки имат README.md.");
        else
            foreach (var mr in health.MissingReadmeFolders)
                AddRow("Папки без README.md", $"{health.MissingReadmeFolders.Count} бр.", $"{mr}/", "Пусни Опция 3 или Опция 8");

        if (health.UnindexedFiles.Count == 0)
            AddRow("Индексиране в README.md", "ОК (0 бр.)", "—", "Всички уроци са вписани в README.md хъбовете.");
        else
            foreach (var uf in health.UnindexedFiles)
                AddRow("Индексиране в README.md", $"{health.UnindexedFiles.Count} бр.", $"{uf}:1", "Пусни Опция 3 -> 2");

        if (health.MissingNavbarFiles.Count == 0)
            AddRow("Navbar (горен)", $"ОК ({stats.NavbarTotals.Full}/{stats.NavbarTotals.Missing})", "—", "Всички уроци имат валиден Navbar.");
        else
            foreach (var nf in health.MissingNavbarFiles)
                AddRow("Navbar (горен)", $"{health.MissingNavbarFiles.Count} липсв.", $"{nf}:1", "Опция 3 -> 3 или skipped-navbar.txt");

        if (health.MissingFooterFiles.Count == 0)
            AddRow("Footer (долен)", $"ОК ({stats.FooterTotals.Full}/{stats.FooterTotals.Missing})", "—", "Всички уроци имат валиден Footer.");
        else
            foreach (var ff in health.MissingFooterFiles)
                AddRow("Footer (долен)", $"{health.MissingFooterFiles.Count} липсв.", $"{ff}:1", "Опция 3 -> 3 или skipped-footer.txt");

        if (health.MissingCopyrightFiles.Count == 0)
            AddRow("Copyright © подпис", $"ОК ({stats.CopyrightTotals.Full}/{stats.CopyrightTotals.Missing})", "—", "Всички уроци имат валиден Copyright ©.");
        else
            foreach (var cf in health.MissingCopyrightFiles)
                AddRow("Copyright © подпис", $"{health.MissingCopyrightFiles.Count} липсв.", $"{cf}:1", "Опция 3 -> 6 или skipped-copyright.txt");

        if (badExt.Count == 0)
            AddRow("Външни URL (http/https)", $"ОК ({stats.ExternalLinks.Count} / {uniqueExt} уник.)", "—", "Всички външни URL са синтактично валидни.");
        else
            foreach (var be in badExt)
                AddRow("Външни URL (http/https)", $"{badExt.Count} невалидни", $"{be.RelativeFile}:{be.LineNumber} -> {be.Url}", "Провери синтаксиса на URL");

        AddRow("Счупени линкове и котви",
            totalBroken == 0 ? "ОК (0 бр.)" : $"{totalBroken} бр.",
            totalBroken == 0 ? "—" : $"Липсв. файлове: {missingFiles} | Грешни пътища: {wrongPaths} | #котви: {brokenAnchors}",
            totalBroken == 0 ? "Няма счупени препратки" : "Опция 4 -> 2 / 3 / 4");

        if (health.LowHealthDomains.Count == 0)
            AddRow($"Домейни под {LibraryConstants.HealthyDomainThreshold:F0}% здраве", "ОК (0 бр.)", "—", "Всички домейни са в норма.");
        else
            foreach (var ld in health.LowHealthDomains)
                AddRow($"Домейни под {LibraryConstants.HealthyDomainThreshold:F0}% здраве", $"{health.LowHealthDomains.Count} бр.", ld, "Изисква профилактика на линковете");

        if (health.RecentFiles.Count == 0)
            AddRow("Променени файлове (24ч)", "0 бр.", "—", "Няма променени файлове през последните 24ч.");
        else
            foreach (var rf in health.RecentFiles)
                AddRow("Променени файлове (24ч)", $"{health.RecentFiles.Count} бр.", rf, "Прегледай при нужда");

        if (stats.CrudLog.Count == 0)
            AddRow("CRUD операции (сесия)", "0 бр.", "—", "Няма извършени CRUD операции в тази сесия.");
        else
            foreach (var cl in stats.CrudLog)
                AddRow("CRUD операции (сесия)", $"{stats.CrudLog.Count} бр.", cl, "Записано в дневника");

        return new CategoryReportDocument
        {
            FileSlug = "10-recommendations-report",
            CategoryName = "10/ Препоръки и следващи стъпки",
            Title = $"ПЪЛЕН СПИСЪК С ПРЕПОРЪКИ И ДЕЙСТВИЯ — {timestamp}",
            Subtitle = "Детайлен одитен план по категории, папки и променени файлове",
            Headers = new List<string> { "Категория", "Статус / Брой", "Засегнат елемент / Папка", "Препоръчано действие" },
            Rows = rows,
            FooterNote = $"Общо редове с препоръки: {rows.Count}"
        };
    }
}
