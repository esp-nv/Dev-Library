using System;
using System.Collections.Generic;

namespace LinkUnifier;

public class AuditStats
{
    public int RenamedSyntaxFiles { get; set; }
    public int CreatedReadmes { get; set; }
    public int UpdatedNavFiles { get; set; }

    public (int Full, int Missing, int Skipped, int Approved) NavbarTotals { get; set; }
    public (int Full, int Missing, int Skipped, int Approved) FooterTotals { get; set; }
    public (int Full, int Missing, int Skipped, int Approved) CopyrightTotals { get; set; }

    public List<LinkIssue> LastAuditIssues { get; set; } = new();
    public List<ValidRefInfo> ValidRefs { get; set; } = new();
    public List<ValidRefInfo> InProgressRefs { get; set; } = new();
    public List<ExternalLinkRef> ExternalLinks { get; set; } = new();

    public List<string> ApprovedLog { get; set; } = new();
    public List<string> RejectedLog { get; set; } = new();
    public List<string> SkippedLog { get; set; } = new();
    public List<string> DeletedLinesLog { get; set; } = new();
    public List<string> CrudLog { get; set; } = new();
    public List<string> NavSyncLog { get; set; } = new();

    public (int Full, int Missing, int Skipped, int Approved) TocTotals { get; set; }
    public (int Full, int Missing, int Skipped, int Approved) MapTotals { get; set; }

    public Dictionary<string, (int Full, int Missing, int Skipped, int Approved)> DomainTocStats { get; set; }
        = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, (int Full, int Missing, int Skipped, int Approved)> DomainMapStats { get; set; }
        = new(StringComparer.OrdinalIgnoreCase);

    public void Reset()
    {
        RenamedSyntaxFiles = 0;
        CreatedReadmes = 0;
        UpdatedNavFiles = 0;

        NavbarTotals = default;
        FooterTotals = default;
        CopyrightTotals = default;

        LastAuditIssues.Clear();
        ValidRefs.Clear();
        InProgressRefs.Clear();
        ExternalLinks.Clear();

        ApprovedLog.Clear();
        RejectedLog.Clear();
        SkippedLog.Clear();
        DeletedLinesLog.Clear();
        CrudLog.Clear();
        NavSyncLog.Clear();

        TocTotals = default;
        MapTotals = default;
        DomainTocStats.Clear();
        DomainMapStats.Clear();
    }
}
