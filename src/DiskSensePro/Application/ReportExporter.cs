using DiskSensePro.Models;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiskSensePro.Application;

public static class ReportExporter
{
    public static async Task ExportCsvAsync(DiskScanResult result, string outputPath)
    {
        await using var writer = new StreamWriter(outputPath, false, Encoding.UTF8);
        await writer.WriteLineAsync("Path,Name,LogicalSize,AllocatedSize,LastWriteTime,Md5Hash");

        var allFiles = new List<FileNode>();
        CollectFiles(result.RootNode, allFiles);

        foreach (var f in allFiles.OrderByDescending(f => f.LogicalSize))
        {
            var line = string.Join(",",
                EscapeCsv(f.FullPath),
                EscapeCsv(f.Name),
                f.LogicalSize,
                f.AllocatedSize,
                f.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                EscapeCsv(f.Md5Hash ?? "")
            );
            await writer.WriteLineAsync(line);
        }
    }

    public static async Task ExportJsonAsync(DiskScanResult result, string outputPath)
    {
        var allFiles = new List<FileNode>();
        CollectFiles(result.RootNode, allFiles);

        var payload = new
        {
            totalLogicalSize = result.TotalLogicalSize,
            totalAllocatedSize = result.TotalAllocatedSize,
            totalFileCount = result.TotalFileCount,
            totalDirectoryCount = result.TotalDirectoryCount,
            topFiles = result.TopFiles.Select(f => new
            {
                path = f.FullPath,
                name = f.Name,
                logicalSize = f.LogicalSize,
                allocatedSize = f.AllocatedSize,
                lastWriteTime = f.LastWriteTime,
                md5Hash = f.Md5Hash
            }),
            extensionStats = result.ExtensionStats.Select(e => new
            {
                extension = e.Extension,
                totalSize = e.TotalSize,
                fileCount = e.FileCount,
                percentage = Math.Round(e.Percentage, 2)
            }),
            duplicateGroups = result.DuplicateGroups.Select(g => new
            {
                md5Hash = g.Md5Hash,
                fileSize = g.FileSize,
                wastedSpace = g.WastedSpace,
                files = g.Files.Select(f => f.FullPath)
            }),
            errors = result.Errors.Select(e => new
            {
                path = e.Path,
                type = e.Type.ToString(),
                message = e.Message,
                occurredAt = e.OccurredAt
            })
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        var json = JsonSerializer.Serialize(payload, options);
        await File.WriteAllTextAsync(outputPath, json, Encoding.UTF8);
    }

    private static void CollectFiles(DirectoryNode node, List<FileNode> result)
    {
        foreach (var child in node.Children)
        {
            if (child is FileNode f) result.Add(f);
            else if (child is DirectoryNode d) CollectFiles(d, result);
        }
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
