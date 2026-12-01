namespace LinkUnifier;

public static class ReportsCoordinator
{
    private static readonly IReportExporter[] Exporters =
    {
        new TxtReportExporter(),
        new MdReportExporter(),
        new CsvReportExporter(),
        new DocxReportExporter(),
        new PdfReportExporter()
    };

    public static void ExportDocumentAllFormats(CategoryReportDocument doc, string reportsRootDir)
    {
        foreach (var exporter in Exporters)
            exporter.Export(doc, reportsRootDir);
    }

    public static void ExportBatchAllFormats(IEnumerable<CategoryReportDocument> docs, string reportsRootDir)
    {
        foreach (var doc in docs)
            ExportDocumentAllFormats(doc, reportsRootDir);
    }
}
