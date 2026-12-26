namespace LinkUnifier;

public static class ReportsCoordinator
{
    public static IReadOnlyList<IReportExporter> AllExporters { get; } = new IReportExporter[]
    {
        new TxtReportExporter(),
        new MdReportExporter(),
        new CsvReportExporter(),
        new PdfReportExporter()
    };

    public static void ExportAllFormats(CategoryReportDocument doc, string reportsRootDir)
    {
        Directory.CreateDirectory(reportsRootDir);
        foreach (var exporter in AllExporters)
            exporter.Export(doc, reportsRootDir);
    }

    public static void ExportBatchAllFormats(IEnumerable<CategoryReportDocument> docs, string reportsRootDir)
    {
        Directory.CreateDirectory(reportsRootDir);

        var expectedFormats = new HashSet<string>(
            AllExporters.Select(e => e.FormatFolder),
            StringComparer.OrdinalIgnoreCase);

        foreach (var subDir in Directory.GetDirectories(reportsRootDir))
        {
            string folderName = Path.GetFileName(subDir);
            if (!expectedFormats.Contains(folderName))
            {
                try
                {
                    Directory.Delete(subDir, recursive: true);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }

        var allDocs = docs.ToList();
        var activeDocs = allDocs.Where(HasRealRecords).ToList();

        // Изтриваме стари файлове от предишни пускания, които сега са станали с 0 записа
        var activeSlugs = new HashSet<string>(
            activeDocs.Select(d => d.FileSlug).Append("00-reports-catalog"),
            StringComparer.OrdinalIgnoreCase);

        foreach (var exporter in AllExporters)
        {
            string formatDir = Path.Combine(reportsRootDir, exporter.FormatFolder);
            if (!Directory.Exists(formatDir)) continue;

            foreach (var oldFile in Directory.GetFiles(formatDir, "*" + exporter.Extension))
            {
                string slug = Path.GetFileNameWithoutExtension(oldFile);
                if (!activeSlugs.Contains(slug))
                {
                    try { File.Delete(oldFile); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        foreach (var doc in activeDocs)
            ExportAllFormats(doc, reportsRootDir);

        var catalogDoc = ReportsCatalogBuilder.Build(allDocs, activeDocs);
        ExportAllFormats(catalogDoc, reportsRootDir);
    }

    public static bool HasRealRecords(CategoryReportDocument doc)
    {
        if (doc.FileSlug.StartsWith("00-", StringComparison.OrdinalIgnoreCase))
            return true;

        if (doc.Title.Contains("(0 бр.)", StringComparison.OrdinalIgnoreCase))
            return false;

        if (doc.Subtitle != null &&
            (doc.Subtitle.Contains("Проблемни: 0 /", StringComparison.OrdinalIgnoreCase)
             || doc.Subtitle.Contains("Записи: 0 |", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return doc.Rows.Count > 0 || doc.RawPreformattedBlocks.Count > 0;
    }
}
