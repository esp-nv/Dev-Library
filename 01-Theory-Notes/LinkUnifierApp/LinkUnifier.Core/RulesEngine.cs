using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace LinkUnifier;

public static class RulesEngine
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static LinkUnifierRulesRoot Current { get; private set; } = new();

    public static void LoadAndValidate(string projectDir, IWriter? writer = null)
    {
        string path = Path.Combine(projectDir, "linkunifier.rules.json");
        if (!File.Exists(path))
        {
            Current = new LinkUnifierRulesRoot();
            File.WriteAllText(path, JsonSerializer.Serialize(Current, JsonOpts), Encoding.UTF8);
        }
        else
        {
            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                Current = JsonSerializer.Deserialize<LinkUnifierRulesRoot>(raw, JsonOpts) ?? new LinkUnifierRulesRoot();
            }
            catch (Exception ex)
            {
                writer?.WriteLine($"⚠️ Грешка при четене на linkunifier.rules.json ({ex.Message}). Ползват се вградените правила.");
                Current = new LinkUnifierRulesRoot();
            }
        }

        var conflicts = DetectConflicts(Current);
        if (conflicts.Count > 0)
        {
            writer?.WriteLine();
            writer?.WriteLine("🚨 ОТКРИТИ СА СБЛЪСЪЦИ В linkunifier.rules.json:");
            foreach (var c in conflicts)
                writer?.WriteLine($"   ❌ {c}");
            writer?.WriteLine();
        }
    }

    public static List<string> DetectConflicts(LinkUnifierRulesRoot rules)
    {
        var issues = new List<string>();

        // 1. Проверка за сблъсъци вътре в контекста: Global + TreeNavigation
        CheckCommandGroupCollision(issues, "Global <-> TreeNavigation", new Dictionary<string, IEnumerable<string>>
        {
            ["commands.global.clearScreen"] = rules.Commands.Global.ClearScreen,
            ["commands.global.restartApp"] = rules.Commands.Global.RestartApp,
            ["commands.global.back"] = rules.Commands.Global.Back,
            ["commands.treeNavigation.folderUp"] = rules.Commands.TreeNavigation.FolderUp,
            ["commands.treeNavigation.resetSession"] = rules.Commands.TreeNavigation.ResetSession,
            ["commands.treeNavigation.selectAll"] = rules.Commands.TreeNavigation.SelectAll
        });

        // 2. Проверка за сблъсъци вътре в контекста: Confirmations (Yes vs No vs BackToSession)
        CheckCommandGroupCollision(issues, "Confirmations", new Dictionary<string, IEnumerable<string>>
        {
            ["commands.confirmations.yes"] = rules.Commands.Confirmations.Yes,
            ["commands.confirmations.no"] = rules.Commands.Confirmations.No,
            ["commands.confirmations.backToSession"] = rules.Commands.Confirmations.BackToSession
        });

        // 3. Проверка за сблъсък между Confirmations и TreeNavigation (напр. 'b' да не се ползва и на двете места)
        CheckCommandGroupCollision(issues, "TreeNavigation <-> Confirmations", new Dictionary<string, IEnumerable<string>>
        {
            ["commands.treeNavigation.folderUp"] = rules.Commands.TreeNavigation.FolderUp,
            ["commands.treeNavigation.resetSession"] = rules.Commands.TreeNavigation.ResetSession,
            ["commands.confirmations.yes"] = rules.Commands.Confirmations.Yes,
            ["commands.confirmations.no"] = rules.Commands.Confirmations.No,
            ["commands.confirmations.backToSession"] = rules.Commands.Confirmations.BackToSession
        });

        // 4. Проверка за сблъсъци между Valid и Invalid/Forbidden правила
        var validSet = new HashSet<string>(
            rules.AuditRules.Valid.TocHeaders
                .Concat(rules.AuditRules.Valid.MapHeaders)
                .Concat(rules.AuditRules.Valid.WipMarkers),
            StringComparer.OrdinalIgnoreCase);

        foreach (var inv in rules.AuditRules.Invalid.DeprecatedHeaders.Concat(rules.AuditRules.Invalid.InvalidLinkPrefixes))
        {
            if (validSet.Contains(inv))
                issues.Add($"Правилото '{inv}' присъства едновременно в auditRules.valid и auditRules.invalid!");
        }

        foreach (var forb in rules.AuditRules.Forbidden.SecretPatterns)
        {
            if (validSet.Contains(forb))
                issues.Add($"Правилото '{forb}' присъства едновременно в auditRules.valid и auditRules.forbidden!");
        }

        return issues;
    }

    private static void CheckCommandGroupCollision(
        List<string> issues,
        string contextName,
        Dictionary<string, IEnumerable<string>> groups)
    {
        var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in groups)
        {
            foreach (var rawCmd in kv.Value)
            {
                string cmd = rawCmd.Trim();
                if (string.IsNullOrEmpty(cmd)) continue;

                if (seen.TryGetValue(cmd, out string? existingOwner))
                    issues.Add($"[{contextName}] Командата '{cmd}' се блъска между '{existingOwner}' и '{kv.Key}'!");
                else
                    seen[cmd] = kv.Key;
            }
        }
    }

    public static void EnsureMenuNoGlobalConflict(string menuName, IWriter? writer = null, params string[] menuCommands)
    {
        var g = Current.Commands.Global;
        var globalAll = new HashSet<string>(
            g.ClearScreen.Concat(g.RestartApp).Concat(g.Back),
            StringComparer.OrdinalIgnoreCase);

        foreach (var cmd in menuCommands)
        {
            if (globalAll.Contains(cmd))
                writer?.WriteLine($"🚨 СБЛЪСЪК В МЕНЮ '{menuName}': Командата '{cmd}' е резервирана в commands.global!");
        }
    }
}
