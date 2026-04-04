using DiskSensePro.Core;
using Xunit;

namespace DiskSensePro.Tests.Core;

public class SymlinkGuardTests
{
    [Fact]
    public void FirstVisit_ReturnsTrue()
    {
        var guard = new SymlinkGuard();
        Assert.True(guard.TryVisit(1, 100));
    }

    [Fact]
    public void SecondVisit_SameId_ReturnsFalse()
    {
        var guard = new SymlinkGuard();
        guard.TryVisit(1, 100);
        Assert.False(guard.TryVisit(1, 100));
    }

    [Fact]
    public void DifferentFileIndex_SameVolume_ReturnsTrue()
    {
        var guard = new SymlinkGuard();
        guard.TryVisit(1, 100);
        Assert.True(guard.TryVisit(1, 101));
    }

    [Fact]
    public void SameFileIndex_DifferentVolume_ReturnsTrue()
    {
        var guard = new SymlinkGuard();
        guard.TryVisit(1, 100);
        Assert.True(guard.TryVisit(2, 100));
    }

    [Fact]
    public void Reset_ClearsState()
    {
        var guard = new SymlinkGuard();
        guard.TryVisit(1, 100);
        guard.Reset();
        Assert.True(guard.TryVisit(1, 100));
    }
}
