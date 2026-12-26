using System.Text.Json.Serialization;

namespace LinkUnifier;

public sealed class LinkUnifierRulesRoot
{
    [JsonPropertyName("commands")]
    public CommandsCategory Commands { get; set; } = new();

    [JsonPropertyName("auditRules")]
    public AuditRulesCategory AuditRules { get; set; } = new();
}

public sealed class CommandsCategory
{
    [JsonPropertyName("global")]
    public GlobalCommandsSub Global { get; set; } = new();

    [JsonPropertyName("treeNavigation")]
    public TreeNavCommandsSub TreeNavigation { get; set; } = new();

    [JsonPropertyName("confirmations")]
    public ConfirmationCommandsSub Confirmations { get; set; } = new();
}

public sealed class GlobalCommandsSub
{
    [JsonPropertyName("clearScreen")]
    public List<string> ClearScreen { get; set; } = new() { "99", "c" };

    [JsonPropertyName("restartApp")]
    public List<string> RestartApp { get; set; } = new() { "00" };

    [JsonPropertyName("back")]
    public List<string> Back { get; set; } = new() { "0" };
}

public sealed class TreeNavCommandsSub
{
    [JsonPropertyName("folderUp")]
    public List<string> FolderUp { get; set; } = new() { "b", ".." };

    [JsonPropertyName("resetSession")]
    public List<string> ResetSession { get; set; } = new() { "r" };

    [JsonPropertyName("selectAll")]
    public List<string> SelectAll { get; set; } = new() { "all" };

    [JsonPropertyName("addPrefix")]
    public string AddPrefix { get; set; } = "+";

    [JsonPropertyName("removePrefix")]
    public string RemovePrefix { get; set; } = "-";
}

public sealed class ConfirmationCommandsSub
{
    [JsonPropertyName("yes")]
    public List<string> Yes { get; set; } = new() { "1", "y", "yes", "д", "да" };

    [JsonPropertyName("no")]
    public List<string> No { get; set; } = new() { "0", "n", "no", "н", "не" };

    [JsonPropertyName("backToSession")]
    public List<string> BackToSession { get; set; } = new() { "2", "e" };
}

public sealed class AuditRulesCategory
{
    [JsonPropertyName("valid")]
    public ValidRulesSub Valid { get; set; } = new();

    [JsonPropertyName("invalid")]
    public InvalidRulesSub Invalid { get; set; } = new();

    [JsonPropertyName("excluded")]
    public ExcludedRulesSub Excluded { get; set; } = new();

    [JsonPropertyName("forbidden")]
    public ForbiddenRulesSub Forbidden { get; set; } = new();
}

public sealed class ValidRulesSub
{
    [JsonPropertyName("tocHeaders")]
    public List<string> TocHeaders { get; set; } = new() { "## 📑 Съдържание", "## 🧭 Съдържание на темата", "## Съдържание" };

    [JsonPropertyName("mapHeaders")]
    public List<string> MapHeaders { get; set; } = new() { "## 🗺️ Карта на модулите", "## 🗺️ Карта на Подмодулите", "## 🗺️ Карта" };

    [JsonPropertyName("wipMarkers")]
    public List<string> WipMarkers { get; set; } = new() { "*(в разработка)*", "*(WIP)*" };
}

public sealed class InvalidRulesSub
{
    [JsonPropertyName("deprecatedHeaders")]
    public List<string> DeprecatedHeaders { get; set; } = new() { "## Table of Contents", "## Map" };

    [JsonPropertyName("invalidFilePatterns")]
    public List<string> InvalidFilePatterns { get; set; } = new() { "*-Draft.md", "*.tmp" };

    [JsonPropertyName("invalidLinkPrefixes")]
    public List<string> InvalidLinkPrefixes { get; set; } = new() { "http://localhost", "C:\\", "D:\\" };
}

public sealed class ExcludedRulesSub
{
    [JsonPropertyName("folders")]
    public List<string> Folders { get; set; } = new() { ".git", ".vs", "bin", "obj", "LinkUnifier", "Sandbox" };

    [JsonPropertyName("files")]
    public List<string> Files { get; set; } = new() { "LICENSE.md", "CHANGELOG.md" };

    [JsonPropertyName("skipStructurePaths")]
    public List<string> SkipStructurePaths { get; set; } = new() { "00-Learning-Roadmaps/01-Personal-Checklists/*" };
}

public sealed class ForbiddenRulesSub
{
    [JsonPropertyName("secretPatterns")]
    public List<string> SecretPatterns { get; set; } = new() { "API_KEY=", "password =", "TODO: SECRET" };

    [JsonPropertyName("protectedRoots")]
    public List<string> ProtectedRoots { get; set; } = new() { "01-Theory-Notes" };
}
