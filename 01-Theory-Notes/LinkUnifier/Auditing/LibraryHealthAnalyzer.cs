using System.Text;

namespace LinkUnifier;

public sealed class LibraryHealthSnapshot
{
    public List<string> UnindexedFiles { get; } = new();
    public List<string> RecentFiles { get; } = new();
    public List<string> MissingNavbarFiles { get; } = new();
    public List<string> MissingFooterFiles { get; } = new();
    public List<string> MissingCopyrightFiles { get; } = new();
    public List<string> MissingNavOrFooterFiles { get; } = new();
    public List<string> LowHealthDomains { get; } = new();
    public List<string> EmptyDirs { get; } = new();
    public List<string> MissingReadmeFolders { get; } = new();
}

public static class LibraryHealthAnalyzer
{
    private static bool IsToolOrSandboxFolder(string folderName) =>
        folderName.Equals("LinkUnifier", StringComparison.OrdinalIgnoreCase) ||
        folderName.Equals("Sandbox", StringComparison.OrdinalIgnoreCase);

    public static LibraryHealthSnapshot Analyze(
        FolderNode rootTree,
        AuditStats stats,
        string rootNotesDir,
        string reportsDir,
        Encoding enc)
    {
        var snapshot = new LibraryHealthSnapshot();
        TreeScanner.CollectEmptyNodes(rootTree, snapshot.EmptyDirs);

        var skippedNav = LoadSkipSet(Path.Combine(reportsDir, LibraryConstants.SkippedNavbarFileName));
        var skippedFooter = LoadSkipSet(Path.Combine(reportsDir, LibraryConstants.SkippedFooterFileName));
        var skippedCopy = LoadSkipSet(Path.Combine(reportsDir, LibraryConstants.SkippedCopyrightFileName));

        int navFull = 0, navMiss = 0, navSkip = 0, navApp = 0;
        int footFull = 0, footMiss = 0, footSkip = 0, footApp = 0;
        int copyFull = 0, copyMiss = 0, copySkip = 0, copyApp = 0;

        DateTime recentThreshold = DateTime.Now.AddHours(-24);

        CollectFolderDiagnostics(
            rootTree, rootNotesDir, enc, recentThreshold, snapshot,
            skippedNav, skippedFooter, skippedCopy,
            ref navFull, ref navMiss, ref navSkip, ref navApp,
            ref footFull, ref footMiss, ref footSkip, ref footApp,
            ref copyFull, ref copyMiss, ref copySkip, ref copyApp);

        stats.NavbarTotals = (navFull, navMiss, navSkip, navApp);
        stats.FooterTotals = (footFull, footMiss, footSkip, footApp);
        stats.CopyrightTotals = (copyFull, copyMiss, copySkip, copyApp);

        CollectLowHealthDomains(rootTree, stats, snapshot);
        return snapshot;
    }

    private static void CollectFolderDiagnostics(
        FolderNode node,
        string rootNotesDir,
        Encoding enc,
        DateTime recentThreshold,
        LibraryHealthSnapshot snapshot,
        HashSet<string> skippedNav,
        HashSet<string> skippedFooter,
        HashSet<string> skippedCopy,
        ref int navFull, ref int navMiss, ref int navSkip, ref int navApp,
        ref int footFull, ref int footMiss, ref int footSkip, ref int footApp,
        ref int copyFull, ref int copyMiss, ref int copySkip, ref int copyApp)
    {
        if (IsToolOrSandboxFolder(node.FolderName))
            return;

        if (node.Depth >= 1 && !node.IsEmpty)
        {
            string dir = Path.Combine(rootNotesDir, node.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            string rPath = Path.Combine(dir, LibraryConstants.ReadmeFileName);
            bool readmeExists = File.Exists(rPath);

            if (!readmeExists)
                snapshot.MissingReadmeFolders.Add(node.RelativePath.Replace('\\', '/'));

            if (node.Lessons.Count > 0)
            {
                string rText = readmeExists ? File.ReadAllText(rPath, enc) : "";

                foreach (var lesson in node.Lessons)
                {
                    if (!rText.Contains(lesson.FileName, StringComparison.OrdinalIgnoreCase))
                        snapshot.UnindexedFiles.Add(lesson.RelativePath);

                    string fullLessonPath = Path.Combine(dir, lesson.FileName);
                    if (!File.Exists(fullLessonPath)) continue;

                    var info = new FileInfo(fullLessonPath);
                    if (info.CreationTime >= recentThreshold || info.LastWriteTime >= recentThreshold)
                        snapshot.RecentFiles.Add($"{lesson.RelativePath} ({info.LastWriteTime:yyyy-MM-dd HH:mm})");

                    var lines = File.ReadAllLines(fullLessonPath, enc);
                    string rel = lesson.RelativePath.Replace('\\', '/');

                    // 1. Проверка на Navbar (в първите 10 непразни реда)
                    var topLines = lines.Where(l => !string.IsNullOrWhiteSpace(l)).Take(10).ToList();
                    bool hasNavbar = topLines.Any(l =>
                        l.Contains($"{LibraryConstants.ReadmeFileName})", StringComparison.OrdinalIgnoreCase) ||
                        l.Contains("🏠"));

                    // 2. Проверка на Footer (в последните 10 непразни реда)
                    var bottomLines = lines.Where(l => !string.IsNullOrWhiteSpace(l)).TakeLast(10).ToList();
                    bool hasFooter = bottomLines.Any(l =>
                        l.Contains($"{LibraryConstants.ReadmeFileName})", StringComparison.OrdinalIgnoreCase) ||
                        l.Contains("⬅️") || l.Contains("➡️") || l.Contains("🏠"));

                    // 3. Проверка на Copyright маркер
                    bool hasCopyright = lines.Any(l =>
                        l.Contains(LibraryConstants.CopyrightMarker, StringComparison.OrdinalIgnoreCase));

                    bool anyMissing = false;

                    if (hasNavbar) navFull++;
                    else if (skippedNav.Contains(rel)) { navSkip++; navApp++; }
                    else { navMiss++; snapshot.MissingNavbarFiles.Add(rel); anyMissing = true; }

                    if (hasFooter) footFull++;
                    else if (skippedFooter.Contains(rel)) { footSkip++; footApp++; }
                    else { footMiss++; snapshot.MissingFooterFiles.Add(rel); anyMissing = true; }

                    if (hasCopyright) copyFull++;
                    else if (skippedCopy.Contains(rel)) { copySkip++; copyApp++; }
                    else { copyMiss++; snapshot.MissingCopyrightFiles.Add(rel); anyMissing = true; }

                    if (anyMissing)
                        snapshot.MissingNavOrFooterFiles.Add(rel);
                }
            }
        }

        foreach (var sub in node.SubFolders)
        {
            CollectFolderDiagnostics(
                sub, rootNotesDir, enc, recentThreshold, snapshot,
                skippedNav, skippedFooter, skippedCopy,
                ref navFull, ref navMiss, ref navSkip, ref navApp,
                ref footFull, ref footMiss, ref footSkip, ref footApp,
                ref copyFull, ref copyMiss, ref copySkip, ref copyApp);
        }
    }

    private static HashSet<string> LoadSkipSet(string filePath)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(filePath)) return set;

        foreach (var raw in File.ReadAllLines(filePath, Encoding.UTF8))
        {
            string line = raw.Trim();
            if (!string.IsNullOrEmpty(line) && !line.StartsWith("#"))
                set.Add(line.Replace('\\', '/'));
        }
        return set;
    }

    private static void CollectLowHealthDomains(
        FolderNode rootTree,
        AuditStats stats,
        LibraryHealthSnapshot snapshot)
    {
        foreach (var d in rootTree.SubFolders)
        {
            if (IsToolOrSandboxFolder(d.FolderName))
                continue;

            string prefix = d.FolderName + "/";
            int dValid = stats.ValidRefs.Count(v => v.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            int dBroken = stats.LastAuditIssues.Count(i => i.RelativeFile.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            double health = (dValid + dBroken) == 0 ? 100.0 : (dValid * 100.0) / (dValid + dBroken);

            if (health < LibraryConstants.HealthyDomainThreshold)
                snapshot.LowHealthDomains.Add($"{d.FolderName} ({health:F1}% здраве — {dBroken} счупени препратки)");
        }
    }
}
