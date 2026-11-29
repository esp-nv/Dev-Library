using System;
using System.Collections.Generic;

namespace LinkUnifier;

public class LinkIssue
{
    public int Id { get; set; }
    public string RelativeFile { get; set; } = "";
    public int LineNumber { get; set; }
    public string LinkText { get; set; } = "";
    public string LinkTarget { get; set; } = "";
    public string OriginalLink { get; set; } = "";
    public string ProposedReplacement { get; set; } = "";
    public string Reason { get; set; } = "";
    public bool IsAnchorOnly { get; set; }
}

public class ValidRefInfo
{
    public string RelativeFile { get; set; } = "";
    public bool IsAnchorOnly { get; set; }
}
