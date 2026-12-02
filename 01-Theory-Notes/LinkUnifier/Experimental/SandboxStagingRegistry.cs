using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LinkUnifier;

public sealed class StagingItemRecord
{
    public string RelativePath { get; set; } = "";
    public string ItemType { get; set; } = "File"; // "File" | "Folder"
    public string CreatedAt { get; set; } = "";
    public string ModifiedAt { get; set; } = "";
    public long SizeBytes { get; set; }
    public string SizeFormatted { get; set; } = "";
    public string ContentHash { get; set; } = "";
    public string Status { get; set; } = ""; // НОВ | ЕДНАКЪВ | РАЗЛИЧЕН | ОТХВЪРЛЕН ПРИ ПРЕДИШНА ПРОВЕРКА
    public bool ChangedSinceLastCheck { get; set; }
    public string ChangeSummary { get; set; } = "";
    public string CheckedAt { get; set; } = "";
    public string? RejectedAt { get; set; }
    public string? ImportedAt { get; set; }
    public string? ImportedAs { get; set; }
}

public static class SandboxStagingRegistry
{
    public static string GetRegistryPath(string projectDir, LinkUnifierConfig cfg) =>
        Path.Combine(projectDir, cfg.SandboxFolderName, "sandbox-staging-history.json");

    public static Dictionary<string, StagingItemRecord> Load(string projectDir, LinkUnifierConfig cfg)
    {
        string path = GetRegistryPath(projectDir, cfg);
        if (!File.Exists(path)) return new Dictionary<string, StagingItemRecord>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var list = JsonSerializer.Deserialize<List<StagingItemRecord>>(File.ReadAllText(path, Encoding.UTF8)) ?? new();
            return list.ToDictionary(x => x.RelativePath, x => x, StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new Dictionary<string, StagingItemRecord>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public static void Save(string projectDir, LinkUnifierConfig cfg, Dictionary<string, StagingItemRecord> records)
    {
        string path = GetRegistryPath(projectDir, cfg);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var ordered = records.Values.OrderBy(r => r.RelativePath, StringComparer.OrdinalIgnoreCase).ToList();
        string json = JsonSerializer.Serialize(ordered, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }

    public static StagingItemRecord InspectItem(
        string sourceFullPath,
        string relativePath,
        string templateRootDir,
        Dictionary<string, StagingItemRecord> history)
    {
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        bool isDir = Directory.Exists(sourceFullPath);

        string createdAt, modifiedAt, sizeFormatted, hash;
        long sizeBytes;

        if (isDir)
        {
            var di = new DirectoryInfo(sourceFullPath);
            createdAt = di.CreationTime.ToString("yyyy-MM-dd HH:mm:ss");
            modifiedAt = di.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
            var allFiles = Directory.GetFiles(sourceFullPath, "*", SearchOption.AllDirectories);
            sizeBytes = allFiles.Sum(f => new FileInfo(f).Length);
            sizeFormatted = FormatSize(sizeBytes);
            hash = ComputeFolderHash(sourceFullPath);
        }
        else
        {
            var fi = new FileInfo(sourceFullPath);
            createdAt = fi.CreationTime.ToString("yyyy-MM-dd HH:mm:ss");
            modifiedAt = fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
            sizeBytes = fi.Length;
            sizeFormatted = FormatSize(sizeBytes);
            hash = ComputeFileHash(sourceFullPath);
        }

        history.TryGetValue(relativePath, out var prev);

        bool changedSinceLast = false;
        string changeSummary = "Първа проверка";
        if (prev != null)
        {
            var diffs = new List<string>();
            if (prev.ModifiedAt != modifiedAt) diffs.Add($"промяна: {prev.ModifiedAt} -> {modifiedAt}");
            if (prev.SizeBytes != sizeBytes) diffs.Add($"размер: {prev.SizeFormatted} -> {sizeFormatted}");
            if (prev.ContentHash != hash) diffs.Add("променено съдържание");

            changedSinceLast = diffs.Count > 0;
            changeSummary = changedSinceLast ? string.Join(", ", diffs) : "Без промяна от предишната проверка";
        }

        string targetInTemplate = Path.Combine(templateRootDir, relativePath);
        string status;
        if (prev != null && !string.IsNullOrEmpty(prev.RejectedAt))
        {
            status = "ОТХВЪРЛЕН ПРИ ПРЕДИШНА ПРОВЕРКА";
        }
        else if (isDir)
        {
            if (!Directory.Exists(targetInTemplate)) status = "НОВ";
            else status = ComputeFolderHash(targetInTemplate) == hash ? "ЕДНАКЪВ" : "РАЗЛИЧЕН";
        }
        else
        {
            if (!File.Exists(targetInTemplate)) status = "НОВ";
            else status = ComputeFileHash(targetInTemplate) == hash ? "ЕДНАКЪВ" : "РАЗЛИЧЕН";
        }

        var record = new StagingItemRecord
        {
            RelativePath = relativePath,
            ItemType = isDir ? "Folder" : "File",
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt,
            SizeBytes = sizeBytes,
            SizeFormatted = sizeFormatted,
            ContentHash = hash,
            Status = status,
            ChangedSinceLastCheck = changedSinceLast,
            ChangeSummary = changeSummary,
            CheckedAt = now,
            RejectedAt = prev?.RejectedAt,
            ImportedAt = prev?.ImportedAt,
            ImportedAs = prev?.ImportedAs
        };

        history[relativePath] = record;
        return record;
    }

    public static string GetUniqueNumberedPath(string targetFullPath)
    {
        if (!File.Exists(targetFullPath)) return targetFullPath;
        string dir = Path.GetDirectoryName(targetFullPath)!;
        string nameNoExt = Path.GetFileNameWithoutExtension(targetFullPath);
        string ext = Path.GetExtension(targetFullPath);

        int counter = 2;
        while (true)
        {
            string candidate = Path.Combine(dir, $"{nameNoExt} ({counter}){ext}");
            if (!File.Exists(candidate)) return candidate;
            counter++;
        }
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{Math.Ceiling(bytes / 1024.0):0} KB";
        return $"{bytes / (1024.0 * 1024.0):0.0} MB";
    }

    private static string ComputeFileHash(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return Convert.ToHexString(sha.ComputeHash(fs))[..16];
    }

    private static string ComputeFolderHash(string dir)
    {
        var files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();
        using var sha = SHA256.Create();
        var sb = new StringBuilder();
        foreach (var f in files)
        {
            string rel = Path.GetRelativePath(dir, f).Replace('\\', '/');
            sb.Append(rel).Append(':').Append(ComputeFileHash(f)).Append(';');
        }
        return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString())))[..16];
    }
}
