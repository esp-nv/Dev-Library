using System.Text;

namespace LinkUnifier;

public sealed class SandboxSnapshotStats
{
    public int Domains { get; set; }
    public int Folders { get; set; }
    public int MdFiles { get; set; }
    public int ReadmeFiles { get; set; }
    public int ValidLinks { get; set; }
    public int WipLinks { get; set; }
    public int BrokenLinks { get; set; }
    public int BrokenAnchors { get; set; }
    public int MissingToc { get; set; }
    public int MissingMap { get; set; }
    public int MissingCopyright { get; set; }

    public int TotalTrackedLinks => ValidLinks + WipLinks + BrokenLinks + BrokenAnchors;
    public double LinkHealthPct => TotalTrackedLinks == 0 ? 100.0 : (ValidLinks * 100.0 / TotalTrackedLinks);
}

public static class SandboxAuditPreviewer
{
    public static SandboxSnapshotStats MeasureDirectory(string dir, LinkUnifierConfig cfg)
    {
        var snap = new SandboxSnapshotStats();
        if (!Directory.Exists(dir)) return snap;

        snap.Domains = Directory.GetDirectories(dir).Length;
        snap.Folders = Directory.GetDirectories(dir, "*", SearchOption.AllDirectories).Length;

        var mdFiles = Directory.GetFiles(dir, "*.md", SearchOption.AllDirectories);
        snap.MdFiles = mdFiles.Length;

        foreach (var file in mdFiles)
        {
            string text = File.ReadAllText(file, Encoding.UTF8);
            bool isReadme = Path.GetFileName(file).Equals("README.md", StringComparison.OrdinalIgnoreCase);
            if (isReadme) snap.ReadmeFiles++;

            if (!text.Contains("## 📑 Съдържание", StringComparison.OrdinalIgnoreCase)) snap.MissingToc++;
            if (isReadme && !text.Contains("## 🗺️ Карта", StringComparison.OrdinalIgnoreCase)) snap.MissingMap++;
            if (!text.Contains(cfg.CopyrightText, StringComparison.OrdinalIgnoreCase)) snap.MissingCopyright++;
        }

        if (mdFiles.Length > 0)
        {
            var tempStats = new AuditStats();
            LinkScanner.ScanAll(dir, tempStats, cfg);
            snap.ValidLinks = tempStats.ValidRefs.Count;
            snap.WipLinks = tempStats.InProgressRefs.Count;
            snap.BrokenLinks = tempStats.LastAuditIssues.Count(i => !i.IsAnchorOnly);
            snap.BrokenAnchors = tempStats.LastAuditIssues.Count(i => i.IsAnchorOnly);
        }

        return snap;
    }

    public static void PrintSingleDirectoryAudit(string dir, LinkUnifierConfig cfg, string title)
    {
        var writer = new ConsoleWriter();
        var s = MeasureDirectory(dir, cfg);
        int emptyFolders = Directory.Exists(dir)
            ? Directory.GetDirectories(dir, "*", SearchOption.AllDirectories)
                .Count(d => !Directory.EnumerateFileSystemEntries(d).Any())
            : 0;

        int missingReadmes = Directory.Exists(dir)
            ? Directory.GetDirectories(dir, "*", SearchOption.AllDirectories)
                .Count(d => !File.Exists(Path.Combine(d, "README.md")))
            : 0;

        writer.WriteLine();
        writer.WriteLine("========================================================================================================");
        writer.WriteLine($"🔎 {title}");
        writer.WriteLine("========================================================================================================");
        writer.WriteLine($"  Домейни: {s.Domains} бр. | Папки: {s.Folders} бр. | Файлове (.md): {s.MdFiles} бр.");
        writer.WriteLine($"  Празни папки: {emptyFolders} бр. | Папки без README.md: {missingReadmes} бр.");
        writer.WriteLine("--------------------------------------------------------------------------------------------------------");
        PrintRow(writer, "Файлове (.md)", s.MdFiles, 100.0);
        PrintRow(writer, "Валидни линкове", s.ValidLinks, s.LinkHealthPct);
        PrintRow(writer, "В разработка (WIP)", s.WipLinks, Pct(s.WipLinks, s.TotalTrackedLinks));
        PrintRow(writer, "Счупени линкове", s.BrokenLinks, Pct(s.BrokenLinks, s.TotalTrackedLinks));
        PrintRow(writer, "Счупени #anchor котви", s.BrokenAnchors, Pct(s.BrokenAnchors, s.TotalTrackedLinks));
        PrintRow(writer, "Без ## 📑 Съдържание", s.MissingToc, HealthyPct(s.MissingToc, s.MdFiles));
        PrintRow(writer, "README без ## 🗺️ Карта", s.MissingMap, HealthyPct(s.MissingMap, s.ReadmeFiles));
        PrintRow(writer, "Без Copyright (©)", s.MissingCopyright, HealthyPct(s.MissingCopyright, s.MdFiles));
        writer.WriteLine("--------------------------------------------------------------------------------------------------------");
        PrintRow(writer, "ОБЩО ЗДРАВЕ НА ЛИНКОВЕТЕ", s.ValidLinks, s.LinkHealthPct);
        writer.WriteLine("========================================================================================================");
    }

    public static void PrintComparisonTable(
        SandboxSnapshotStats current,
        SandboxSnapshotStats delta,
        SandboxSnapshotStats projected,
        string middleColumnTitle,
        string headerSubtitle)
    {
        var writer = new ConsoleWriter();

        writer.WriteLine();
        writer.WriteLine("========================================================================================================");
        writer.WriteLine($"🔬 ПРЕДВАРИТЕЛЕН ОДИТ (БЕЗ ЗАПИС) — {headerSubtitle}");
        writer.WriteLine("========================================================================================================");
        writer.WriteLine($"{"Категория",-27} | {"Налични (бр/здраве)",-21} | {middleColumnTitle,-24} | {"Общо след запис (бр/здраве)",-26}");
        writer.WriteLine("--------------------------------------------------------------------------------------------------------");

        PrintCompRow(writer, "Файлове (.md)",
            current.MdFiles, 100.0,
            delta.MdFiles, 100.0,
            projected.MdFiles, 100.0);

        PrintCompRow(writer, "Валидни линкове",
            current.ValidLinks, current.LinkHealthPct,
            delta.ValidLinks, delta.LinkHealthPct,
            projected.ValidLinks, projected.LinkHealthPct);

        PrintCompRow(writer, "В разработка (WIP)",
            current.WipLinks, Pct(current.WipLinks, current.TotalTrackedLinks),
            delta.WipLinks, Pct(delta.WipLinks, delta.TotalTrackedLinks),
            projected.WipLinks, Pct(projected.WipLinks, projected.TotalTrackedLinks));

        PrintCompRow(writer, "Счупени линкове",
            current.BrokenLinks, Pct(current.BrokenLinks, current.TotalTrackedLinks),
            delta.BrokenLinks, Pct(delta.BrokenLinks, delta.TotalTrackedLinks),
            projected.BrokenLinks, Pct(projected.BrokenLinks, projected.TotalTrackedLinks));

        PrintCompRow(writer, "Счупени #anchor котви",
            current.BrokenAnchors, Pct(current.BrokenAnchors, current.TotalTrackedLinks),
            delta.BrokenAnchors, Pct(delta.BrokenAnchors, delta.TotalTrackedLinks),
            projected.BrokenAnchors, Pct(projected.BrokenAnchors, projected.TotalTrackedLinks));

        PrintCompRow(writer, "Без ## 📑 Съдържание",
            current.MissingToc, HealthyPct(current.MissingToc, current.MdFiles),
            delta.MissingToc, HealthyPct(delta.MissingToc, delta.MdFiles),
            projected.MissingToc, HealthyPct(projected.MissingToc, projected.MdFiles));

        PrintCompRow(writer, "README без ## 🗺️ Карта",
            current.MissingMap, HealthyPct(current.MissingMap, current.ReadmeFiles),
            delta.MissingMap, HealthyPct(delta.MissingMap, delta.ReadmeFiles),
            projected.MissingMap, HealthyPct(projected.MissingMap, projected.ReadmeFiles));

        PrintCompRow(writer, "Без Copyright (©)",
            current.MissingCopyright, HealthyPct(current.MissingCopyright, current.MdFiles),
            delta.MissingCopyright, HealthyPct(delta.MissingCopyright, delta.MdFiles),
            projected.MissingCopyright, HealthyPct(projected.MissingCopyright, projected.MdFiles));

        writer.WriteLine("--------------------------------------------------------------------------------------------------------");
        PrintCompRow(writer, "ОБЩО ЗДРАВЕ НА ЛИНКОВЕТЕ",
            current.ValidLinks, current.LinkHealthPct,
            delta.ValidLinks, delta.LinkHealthPct,
            projected.ValidLinks, projected.LinkHealthPct);
        writer.WriteLine("========================================================================================================");
        writer.WriteLine("ℹ️ Легенда: Числото вляво е точният брой за категорията, а процентът вдясно (/) показва ЗДРАВЕТО в %");
        writer.WriteLine("   (при редовете „Без ...“ числото вляво е броят проблемни файлове, а % вдясно е делът на изрядните).");
        writer.WriteLine("--------------------------------------------------------------------------------------------------------");
    }

    private static void PrintRow(ConsoleWriter writer, string label, int count, double pct) =>
        writer.WriteLine($"  {label,-27} | {count,5} / {pct,6:F1}%");

    private static void PrintCompRow(ConsoleWriter writer, string label, int c1, double p1, int c2, double p2, int c3, double p3)
    {
        string col1 = $"{c1,4} / {p1,5:F1}%";
        string col2 = $"{c2,4} / {p2,5:F1}%";
        string col3 = $"{c3,4} / {p3,5:F1}%";
        writer.WriteLine($"{label,-27} | {col1,21} | {col2,24} | {col3,26}");
    }

    private static double Pct(int part, int total) => total == 0 ? 0.0 : (part * 100.0 / total);
    private static double HealthyPct(int broken, int total) => total == 0 ? 100.0 : Math.Max(0, (total - broken) * 100.0 / total);
}
