using LinkUnifier.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace LinkUnifier.Web.Controllers;

public class HomeController : Controller
{
    private readonly IWebHostEnvironment _env;

    public HomeController(IWebHostEnvironment env)
    {
        _env = env;
    }

    public IActionResult Index(string? path = null, int step = 0, bool stop = false)
    {
        var level = MainMenu.Resolve(path);
        var activePath = string.IsNullOrEmpty(level.Path) ? path : level.Path;

        if (!stop && !string.IsNullOrEmpty(path) && path != level.Path && path.StartsWith(level.Path + "/", StringComparison.Ordinal))
            step++;

        if (activePath is "4/2" or "4/3" or "4/4" or "10")
        {
            var appRoot = Path.GetFullPath(Path.Combine(_env.ContentRootPath, ".."));
            var sandboxNotes = Path.Combine(appRoot, "LinkUnifier", "Sandbox", "ActiveNotes");
            var rootNotesDir = Directory.Exists(sandboxNotes) && activePath != "10"
                ? sandboxNotes
                : Path.Combine(appRoot, "LinkUnifier", "samples", "demo-library");

            if (Directory.Exists(rootNotesDir))
            {
                var cfg = new LinkUnifierConfig();
                var stats = new AuditStats();
                var allIssues = LinkScanner.ScanAll(rootNotesDir, stats, cfg);

                IEnumerable<LinkIssue> filtered = allIssues;
                if (activePath == "4/3")
                {
                    filtered = allIssues.Where(i =>
                        i.OriginalLink.Contains('#', StringComparison.Ordinal) ||
                        i.Reason.Contains("котва", StringComparison.OrdinalIgnoreCase) ||
                        i.Reason.Contains("anchor", StringComparison.OrdinalIgnoreCase));
                }
                else if (activePath == "4/4")
                {
                    filtered = allIssues.Where(i =>
                        i.Reason.Contains("не съществува", StringComparison.OrdinalIgnoreCase) ||
                        i.Reason.Contains("липсва", StringComparison.OrdinalIgnoreCase) ||
                        i.Reason.Contains("missing", StringComparison.OrdinalIgnoreCase));
                }

                var list = filtered.ToList();
                var clampedStep = Math.Clamp(step, 0, Math.Max(0, list.Count - 1));
                ViewBag.AuditIssues = list;
                ViewBag.Step = clampedStep;

                if (stop)
                {
                    var touched = list
                        .Take(Math.Min(step, list.Count))
                        .Select(i => i.RelativeFile)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .Select(rel => new
                        {
                            Relative = rel,
                            Full = Path.GetFullPath(Path.Combine(rootNotesDir, rel.Replace('/', Path.DirectorySeparatorChar)))
                        })
                        .ToList();

                    bool IsAnchor(LinkIssue i) =>
                        i.OriginalLink.Contains('#', StringComparison.Ordinal) ||
                        i.Reason.Contains("котва", StringComparison.OrdinalIgnoreCase) ||
                        i.Reason.Contains("anchor", StringComparison.OrdinalIgnoreCase);

                    bool IsMissing(LinkIssue i) =>
                        i.Reason.Contains("не съществува", StringComparison.OrdinalIgnoreCase) ||
                        i.Reason.Contains("липсва", StringComparison.OrdinalIgnoreCase) ||
                        i.Reason.Contains("missing", StringComparison.OrdinalIgnoreCase);

                    var linkIssues = allIssues.Where(i => !IsAnchor(i)).ToList();
                    var anchorIssues = allIssues.Where(IsAnchor).ToList();

                    var linkMissing = linkIssues.Count(IsMissing);
                    var linkWrongPath = linkIssues.Count - linkMissing;
                    var linkValid = stats.ValidRefs.Count(r => !r.IsAnchorOnly);
                    var linkTotal = linkValid + linkIssues.Count;

                    var anchorMissing = anchorIssues.Count(IsMissing);
                    var anchorWrongPath = anchorIssues.Count - anchorMissing;
                    var anchorValid = stats.ValidRefs.Count(r => r.IsAnchorOnly);
                    var anchorTotal = anchorValid + anchorIssues.Count;

                    var extTotal = stats.ExternalLinks.Count;
                    var extBroken = stats.ExternalLinks.Count(e => !e.IsValidSyntax);
                    var extValid = extTotal - extBroken;

                    var sumValid = linkValid + anchorValid + extValid;
                    var sumMissing = linkMissing + anchorMissing;
                    var sumWrongPath = linkWrongPath + anchorWrongPath + extBroken;
                    var sumBroken = linkIssues.Count + anchorIssues.Count + extBroken;
                    var sumTotal = linkTotal + anchorTotal + extTotal;

                    string Pct(int v, int t) => t == 0 ? "100.0%" : $"{(v * 100.0 / t):F1}%";

                    var rows = new[]
                    {
                        new { Name = "1/ Линкове", Valid = linkValid, InDev = 0, Missing = linkMissing, WrongPath = linkWrongPath, Broken = linkIssues.Count, Total = linkTotal, Health = Pct(linkValid, linkTotal) },
                        new { Name = "2/ #anchor котви", Valid = anchorValid, InDev = 0, Missing = anchorMissing, WrongPath = anchorWrongPath, Broken = anchorIssues.Count, Total = anchorTotal, Health = Pct(anchorValid, anchorTotal) },
                        new { Name = "3/ Външни URL (http)", Valid = extValid, InDev = 0, Missing = 0, WrongPath = extBroken, Broken = extBroken, Total = extTotal, Health = Pct(extValid, extTotal) },
                        new { Name = "ОБЩО (1/ + 2/ + 3/)", Valid = sumValid, InDev = 0, Missing = sumMissing, WrongPath = sumWrongPath, Broken = sumBroken, Total = sumTotal, Health = Pct(sumValid, sumTotal) }
                    };

                    ViewBag.AuditSummary = new
                    {
                        ModifiedCount = touched.Count,
                        ApprovedCount = Math.Min(step, list.Count),
                        RootNotesDir = Path.GetFullPath(rootNotesDir),
                        GeneratedAt = DateTime.Now.ToString("dddd, yyyy-MM-dd HH:mm:ss"),
                        ReportPath = rootNotesDir.Contains("Sandbox", StringComparison.OrdinalIgnoreCase)
                            ? "LinkUnifier/Sandbox/reports/01-summary-report.txt"
                            : "LinkUnifier/samples/demo-reports/01-summary-report.txt",
                        Files = touched,
                        Rows = rows
                    };
                }
            }
        }

        return View(level);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
