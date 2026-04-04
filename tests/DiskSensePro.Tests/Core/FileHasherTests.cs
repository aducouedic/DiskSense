using DiskSensePro.Core;
using DiskSensePro.Models;
using Xunit;

namespace DiskSensePro.Tests.Core;

public class FileHasherTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    public FileHasherTests() => Directory.CreateDirectory(_tempDir);
    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(_tempDir, name);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public async Task SameContent_SameHash()
    {
        var p1 = WriteFile("a.txt", "hello world");
        var p2 = WriteFile("b.txt", "hello world");
        var nodes = new List<FileNode>
        {
            new() { Name = "a.txt", FullPath = p1, LogicalSize = 11, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
            new() { Name = "b.txt", FullPath = p2, LogicalSize = 11, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
        };
        var hasher = new FileHasher(new ErrorCollector());
        await hasher.ComputeHashesAsync(nodes, new Progress<ScanProgress>(), CancellationToken.None);

        Assert.NotNull(nodes[0].Md5Hash);
        Assert.Equal(nodes[0].Md5Hash, nodes[1].Md5Hash);
    }

    [Fact]
    public async Task DifferentContent_DifferentHash()
    {
        var p1 = WriteFile("c.txt", "hello");
        var p2 = WriteFile("d.txt", "world");
        var nodes = new List<FileNode>
        {
            new() { Name = "c.txt", FullPath = p1, LogicalSize = 5, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
            new() { Name = "d.txt", FullPath = p2, LogicalSize = 5, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
        };
        var hasher = new FileHasher(new ErrorCollector());
        await hasher.ComputeHashesAsync(nodes, new Progress<ScanProgress>(), CancellationToken.None);

        Assert.NotEqual(nodes[0].Md5Hash, nodes[1].Md5Hash);
    }

    [Fact]
    public async Task EmptyFile_GetsKnownMd5()
    {
        var p = WriteFile("empty.txt", "");
        var nodes = new List<FileNode>
        {
            new() { Name = "empty.txt", FullPath = p, LogicalSize = 0, AllocatedSize = 0,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
        };
        var hasher = new FileHasher(new ErrorCollector());
        await hasher.ComputeHashesAsync(nodes, new Progress<ScanProgress>(), CancellationToken.None);

        // MD5 of empty content is d41d8cd98f00b204e9800998ecf8427e
        Assert.Equal("d41d8cd98f00b204e9800998ecf8427e", nodes[0].Md5Hash);
    }

    [Fact]
    public async Task UniqueBySize_SkipsHash()
    {
        var p = WriteFile("unique.txt", "unique content 123");
        var nodes = new List<FileNode>
        {
            new() { Name = "unique.txt", FullPath = p, LogicalSize = 18, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
        };
        var hasher = new FileHasher(new ErrorCollector());
        // Single file with unique size — no duplicate possible, should be skipped
        await hasher.ComputeHashesAsync(nodes, new Progress<ScanProgress>(), CancellationToken.None);

        Assert.True(nodes[0].HashSkipped);
        Assert.Null(nodes[0].Md5Hash);
    }
}
