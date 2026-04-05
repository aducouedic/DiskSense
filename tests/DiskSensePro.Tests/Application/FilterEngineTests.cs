using DiskSensePro.Application;
using DiskSensePro.Models;
using Xunit;

namespace DiskSensePro.Tests.Application;

public class FilterEngineTests
{
    private static FileNode MakeFile(string name, long size,
        DateTime? lastWrite = null) =>
        new()
        {
            Name = name,
            FullPath = $@"C:\{name}",
            LogicalSize = size,
            AllocatedSize = size,
            LastWriteTime = lastWrite ?? DateTime.UtcNow,
            CreationTime = DateTime.UtcNow
        };

    [Fact]
    public void MinSize_FiltersOutSmallFiles()
    {
        var files = new[] { MakeFile("big.txt", 1000), MakeFile("small.txt", 10) };
        var filter = new FilterEngine { MinSizeBytes = 500 };
        var result = files.Where(filter.Matches).ToList();
        Assert.Single(result);
        Assert.Equal("big.txt", result[0].Name);
    }

    [Fact]
    public void MaxSize_FiltersOutLargeFiles()
    {
        var files = new[] { MakeFile("big.txt", 1000), MakeFile("small.txt", 10) };
        var filter = new FilterEngine { MaxSizeBytes = 100 };
        var result = files.Where(filter.Matches).ToList();
        Assert.Single(result);
        Assert.Equal("small.txt", result[0].Name);
    }

    [Fact]
    public void ExtensionFilter_MatchesCaseInsensitive()
    {
        var files = new[] { MakeFile("doc.PDF", 100), MakeFile("img.jpg", 100) };
        var filter = new FilterEngine { Extensions = [".pdf"] };
        var result = files.Where(filter.Matches).ToList();
        Assert.Single(result);
    }

    [Fact]
    public void ModifiedAfter_FiltersOldFiles()
    {
        var old = MakeFile("old.txt", 100, DateTime.UtcNow.AddDays(-10));
        var recent = MakeFile("recent.txt", 100, DateTime.UtcNow.AddDays(-1));
        var filter = new FilterEngine { ModifiedAfter = DateTime.UtcNow.AddDays(-5) };
        var result = new[] { old, recent }.Where(filter.Matches).ToList();
        Assert.Single(result);
        Assert.Equal("recent.txt", result[0].Name);
    }

    [Fact]
    public void NoFilters_MatchesAll()
    {
        var files = new[] { MakeFile("a.txt", 100), MakeFile("b.jpg", 200) };
        var filter = new FilterEngine();
        Assert.Equal(2, files.Count(filter.Matches));
    }

    [Fact]
    public void NameContains_FiltersBySubstring()
    {
        var files = new[] { MakeFile("report_2025.txt", 100), MakeFile("image.jpg", 100) };
        var filter = new FilterEngine { NameContains = "report" };
        var result = files.Where(filter.Matches).ToList();
        Assert.Single(result);
        Assert.Equal("report_2025.txt", result[0].Name);
    }

    [Fact]
    public void ModifiedBefore_FiltersRecentFiles()
    {
        var old = MakeFile("old.txt", 100, DateTime.UtcNow.AddDays(-10));
        var recent = MakeFile("recent.txt", 100, DateTime.UtcNow.AddDays(-1));
        var filter = new FilterEngine { ModifiedBefore = DateTime.UtcNow.AddDays(-5) };
        var result = new[] { old, recent }.Where(filter.Matches).ToList();
        Assert.Single(result);
        Assert.Equal("old.txt", result[0].Name);
    }
}
