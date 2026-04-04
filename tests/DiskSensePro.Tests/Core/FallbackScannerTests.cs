using DiskSensePro.Core;
using DiskSensePro.Models;
using DiskSensePro.Tests.Helpers;
using Xunit;

namespace DiskSensePro.Tests.Core;

public class FallbackScannerTests
{
    private static FakeFileSystem BuildSimpleTree()
    {
        return new FakeFileSystem()
            .AddDirectory(@"C:\root")
            .AddDirectory(@"C:\root\sub", @"C:\root")
            .AddFile(@"C:\root\file1.txt", @"C:\root", 1000)
            .AddFile(@"C:\root\sub\file2.txt", @"C:\root\sub", 2000);
    }

    [Fact]
    public async Task EnumeratesAllFiles()
    {
        var fs = BuildSimpleTree();
        var scanner = new FallbackScanner(fs, new SymlinkGuard(), new ErrorCollector());
        var entries = new List<DiskSensePro.Core.Models.FileSystemEntry>();
        await foreach (var e in scanner.EnumerateAsync(@"C:\root",
            new Progress<ScanProgress>(), CancellationToken.None))
            entries.Add(e);

        var files = entries.Where(e => !e.IsDirectory).ToList();
        Assert.Equal(2, files.Count);
        Assert.Contains(files, f => f.Name == "file1.txt" && f.LogicalSize == 1000);
        Assert.Contains(files, f => f.Name == "file2.txt" && f.LogicalSize == 2000);
    }

    [Fact]
    public async Task EnumeratesSubdirectories()
    {
        var fs = BuildSimpleTree();
        var scanner = new FallbackScanner(fs, new SymlinkGuard(), new ErrorCollector());
        var entries = new List<DiskSensePro.Core.Models.FileSystemEntry>();
        await foreach (var e in scanner.EnumerateAsync(@"C:\root",
            new Progress<ScanProgress>(), CancellationToken.None))
            entries.Add(e);

        var dirs = entries.Where(e => e.IsDirectory).ToList();
        Assert.Contains(dirs, d => d.Name == "sub");
    }

    [Fact]
    public async Task SymlinkLoop_DoesNotRepeatEntry()
    {
        var fs = new FakeFileSystem()
            .AddDirectory(@"C:\root")
            .AddDirectory(@"C:\root\loop", @"C:\root");
        // Simulate a file with same fileIndex as root (loop scenario)
        fs.AddFile(@"C:\root\loop\target", @"C:\root\loop", 0,
            isSymlink: false, volumeSerial: 1, fileIndex: 1); // fileIndex 1 = root

        var guard = new SymlinkGuard();
        guard.TryVisit(1, 1); // pre-register root
        var scanner = new FallbackScanner(fs, guard, new ErrorCollector());
        var entries = new List<DiskSensePro.Core.Models.FileSystemEntry>();
        await foreach (var e in scanner.EnumerateAsync(@"C:\root",
            new Progress<ScanProgress>(), CancellationToken.None))
            entries.Add(e);

        // Should not have infinite entries
        Assert.True(entries.Count < 10);
    }

    [Fact]
    public async Task CancellationToken_StopsScan()
    {
        var fs = new FakeFileSystem().AddDirectory(@"C:\root");
        for (int i = 0; i < 100; i++)
            fs.AddFile($@"C:\root\file{i}.txt", @"C:\root", 100);

        var scanner = new FallbackScanner(fs, new SymlinkGuard(), new ErrorCollector());
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var count = 0;
        await foreach (var _ in scanner.EnumerateAsync(@"C:\root",
            new Progress<ScanProgress>(), cts.Token))
            count++;

        Assert.True(count < 100);
    }

    [Fact]
    public async Task EmptyDirectory_ReturnsNoFiles()
    {
        var fs = new FakeFileSystem().AddDirectory(@"C:\empty");
        var scanner = new FallbackScanner(fs, new SymlinkGuard(), new ErrorCollector());
        var entries = new List<DiskSensePro.Core.Models.FileSystemEntry>();
        await foreach (var e in scanner.EnumerateAsync(@"C:\empty",
            new Progress<ScanProgress>(), CancellationToken.None))
            entries.Add(e);

        Assert.Empty(entries.Where(e => !e.IsDirectory));
    }
}
