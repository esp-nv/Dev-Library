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

        foreach (var doc in docs)
            ExportAllFormats(doc, reportsRootDir);
    }
}
