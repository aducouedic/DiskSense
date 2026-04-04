using DiskSensePro.Application;
using DiskSensePro.Models;
using System.Text.Json;
using Xunit;

namespace DiskSensePro.Tests.Application;

public class ReportExporterTests
{
    private static DiskScanResult MakeResult()
    {
        var root = new DirectoryNode
        {
            Name = "C:\\", FullPath = "C:\\",
            LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow
        };
        var file = new FileNode
        {
            Name = "test.txt", FullPath = @"C:\test.txt",
            LogicalSize = 1024, AllocatedSize = 4096,
            LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow,
            Md5Hash = "abc123"
        };
        root.AddChild(file);
        return new DiskScanResult
        {
            RootNode = root,
            TopFiles = [file],
            ExtensionStats = [new ExtensionStat { Extension = ".txt", TotalSize = 1024, FileCount = 1, Percentage = 100 }],
            Errors = [],
            DuplicateGroups = []
        };
    }

    [Fact]
    public async Task ExportCsv_ContainsHeader()
    {
        var result = MakeResult();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.csv");
        try
        {
            await ReportExporter.ExportCsvAsync(result, path);
            var text = await File.ReadAllTextAsync(path);
            Assert.Contains("Path,Name,LogicalSize,AllocatedSize,LastWriteTime,Md5Hash", text);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task ExportCsv_ContainsFileRow()
    {
        var result = MakeResult();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.csv");
        try
        {
            await ReportExporter.ExportCsvAsync(result, path);
            var text = await File.ReadAllTextAsync(path);
            Assert.Contains("test.txt", text);
            Assert.Contains("1024", text);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task ExportJson_IsValidJson()
    {
        var result = MakeResult();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        try
        {
            await ReportExporter.ExportJsonAsync(result, path);
            var text = await File.ReadAllTextAsync(path);
            var doc = JsonDocument.Parse(text); // throws if invalid
            Assert.NotNull(doc);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task ExportJson_ContainsTotalSize()
    {
        var result = MakeResult();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        try
        {
            await ReportExporter.ExportJsonAsync(result, path);
            var text = await File.ReadAllTextAsync(path);
            Assert.Contains("totalLogicalSize", text);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
