namespace LinkUnifier;

public interface IReportExporter
{
    string FormatFolder { get; } // "txt", "md", "csv", "docx", "pdf"
    string Extension { get; }    // ".txt", ".md", ".csv", ".docx", ".pdf"
    string Export(CategoryReportDocument doc, string reportsRootDir);
}
