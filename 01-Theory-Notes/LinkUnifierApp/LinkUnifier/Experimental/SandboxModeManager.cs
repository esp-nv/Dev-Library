using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace LinkUnifier;

public static class SandboxModeManager
{
    public static AppContextPaths BuildPathsForCurrentMode(string projectDir, string originalRootNotesDir, string toolFolderName, ref LinkUnifierConfig cfg)
    {
        if (!cfg.ExperimentMode)
        {
            string reportsDir = Path.Combine(projectDir, cfg.ReportsFolderName);
            Directory.CreateDirectory(reportsDir);
            return new AppContextPaths
            {
                ProjectDir = projectDir,
                RootNotesDir = originalRootNotesDir,
                ToolFolderName = toolFolderName,
                ReportsDir = reportsDir,
                JsonMapPath = Path.Combine(reportsDir, cfg.JsonMapFileName),
                MdMapPath = Path.Combine(reportsDir, cfg.TreeMapReportFile)
            };
        }

        string sandboxRoot = Path.Combine(projectDir, cfg.SandboxFolderName);
        string configsDir = Path.Combine(sandboxRoot, "Configs");
        string templateDir = Path.Combine(sandboxRoot, "TemplateBrokenNotes");
        string activeDir = Path.Combine(sandboxRoot, "ActiveNotes");
        string sandboxReports = Path.Combine(sandboxRoot, "reports");

        Directory.CreateDirectory(configsDir);
        Directory.CreateDirectory(templateDir);
        Directory.CreateDirectory(activeDir);
        Directory.CreateDirectory(sandboxReports);

        string mainCfg = Path.Combine(projectDir, "linkunifier.config.json");
        string origBackup = Path.Combine(configsDir, "linkunifier.original.json");
        string expCfg = Path.Combine(configsDir, "linkunifier.experimental.json");

        if (!File.Exists(origBackup) && File.Exists(mainCfg))
            File.Copy(mainCfg, origBackup, overwrite: true);

        if (!File.Exists(expCfg))
        {
            var copy = JsonSerializer.Deserialize<LinkUnifierConfig>(JsonSerializer.Serialize(cfg)) ?? new LinkUnifierConfig();
            copy.ExperimentMode = true;
            SaveJson(expCfg, copy);
        }
        else if (TryLoadJson(expCfg, out var loadedExp))
        {
            loadedExp.ExperimentMode = true;
            cfg = loadedExp;
        }

        if (!Directory.EnumerateFileSystemEntries(templateDir).Any())
        {
            SandboxFolderCopier.SeedDefaultFolders(originalRootNotesDir, templateDir, toolFolderName);
            SandboxFolderCopier.ResetActiveNotesFromTemplate(projectDir, cfg, silent: true);
        }
        else if (!Directory.EnumerateFileSystemEntries(activeDir).Any())
        {
            SandboxFolderCopier.ResetActiveNotesFromTemplate(projectDir, cfg, silent: true);
        }

        return new AppContextPaths
        {
            ProjectDir = projectDir,
            RootNotesDir = activeDir,
            ToolFolderName = $"{toolFolderName}/{cfg.SandboxFolderName}",
            ReportsDir = sandboxReports,
            JsonMapPath = Path.Combine(sandboxReports, cfg.JsonMapFileName),
            MdMapPath = Path.Combine(sandboxReports, cfg.TreeMapReportFile)
        };
    }

    public static void ToggleMode(ref AppContextPaths paths, AuditStats stats, ref LinkUnifierConfig cfg, ref FolderNode? rootTree, string originalRootNotesDir)
    {
        string projectDir = paths.ProjectDir;
        string sandboxRoot = Path.Combine(projectDir, cfg.SandboxFolderName);
        string configsDir = Path.Combine(sandboxRoot, "Configs");
        string mainCfg = Path.Combine(projectDir, "linkunifier.config.json");
        string origBackup = Path.Combine(configsDir, "linkunifier.original.json");
        string expCfg = Path.Combine(configsDir, "linkunifier.experimental.json");

        Directory.CreateDirectory(configsDir);

        if (!cfg.ExperimentMode)
        {
            SaveJson(origBackup, cfg);
            cfg.ExperimentMode = true;
            SaveJson(mainCfg, cfg);
        }
        else
        {
            SaveJson(expCfg, cfg);
            if (TryLoadJson(origBackup, out var orig)) cfg = orig;
            cfg.ExperimentMode = false;
            SaveJson(mainCfg, cfg);
        }

        stats.Reset();
        rootTree = null;
        paths = BuildPathsForCurrentMode(projectDir, originalRootNotesDir, Path.GetFileName(projectDir), ref cfg);
    }

    public static void SaveActiveConfig(string projectDir, LinkUnifierConfig cfg)
    {
        SaveJson(Path.Combine(projectDir, "linkunifier.config.json"), cfg);
        if (cfg.ExperimentMode)
            SaveJson(Path.Combine(projectDir, cfg.SandboxFolderName, "Configs", "linkunifier.experimental.json"), cfg);
    }

    private static void SaveJson(string path, LinkUnifierConfig cfg) =>
        File.WriteAllText(path, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));

    private static bool TryLoadJson(string path, out LinkUnifierConfig cfg)
    {
        cfg = new LinkUnifierConfig();
        if (!File.Exists(path)) return false;
        try
        {
            var loaded = JsonSerializer.Deserialize<LinkUnifierConfig>(File.ReadAllText(path));
            if (loaded != null) { cfg = loaded; return true; }
        }
        catch { }
        return false;
    }
}
