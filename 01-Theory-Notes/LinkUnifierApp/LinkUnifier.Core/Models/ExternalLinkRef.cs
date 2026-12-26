namespace LinkUnifier;

public sealed class ExternalLinkRef
{
    public string RelativeFile { get; init; } = "";
    public int LineNumber { get; init; }
    public string Url { get; init; } = "";
    public bool IsValidSyntax { get; init; } = true;
}
