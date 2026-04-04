using DiskSensePro.Core;
using DiskSensePro.Models;
using Xunit;

namespace DiskSensePro.Tests.Core;

public class DuplicateDetectorTests
{
    private static FileNode MakeNode(string name, long size, string? hash) =>
        new() { Name = name, FullPath = $@"C:\{name}", LogicalSize = size,
                AllocatedSize = size, LastWriteTime = DateTime.UtcNow,
                CreationTime = DateTime.UtcNow, Md5Hash = hash };

    [Fact]
    public void TwoFilesWithSameHash_FormGroup()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 100, "abc123"),
            MakeNode("b.txt", 100, "abc123"),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Single(groups);
        Assert.Equal(2, groups[0].Files.Count);
        Assert.Equal(100, groups[0].WastedSpace);
    }

    [Fact]
    public void ThreeFilesWithSameHash_WastedSpaceIsDoubleSize()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 500, "deadbeef"),
            MakeNode("b.txt", 500, "deadbeef"),
            MakeNode("c.txt", 500, "deadbeef"),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Equal(1000, groups[0].WastedSpace); // 500 × (3-1)
    }

    [Fact]
    public void FilesWithNullHash_AreExcluded()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 100, null),
            MakeNode("b.txt", 100, null),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Empty(groups);
    }

    [Fact]
    public void FilesWithUniqueHash_ProduceNoGroup()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 100, "hash1"),
            MakeNode("b.txt", 200, "hash2"),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Empty(groups);
    }

    [Fact]
    public void TwoGroupsOfDuplicates_ReturnedSortedByWastedSpaceDesc()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 1000, "big"),
            MakeNode("b.txt", 1000, "big"),
            MakeNode("c.txt", 10, "small"),
            MakeNode("d.txt", 10, "small"),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Equal(2, groups.Count);
        Assert.Equal("big", groups[0].Md5Hash); // 1000 wasted > 10 wasted
    }
}
