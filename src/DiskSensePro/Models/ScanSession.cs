namespace DiskSensePro.Models;

public enum ScanMode { Fallback, Mft }

public sealed class ScanSession
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime StartedAt { get; init; } = DateTime.UtcNow;
    public TimeSpan Duration { get; set; }
    public required string RootPath { get; init; }
    public ScanMode Mode { get; init; }
    public bool IsAdminMode { get; init; }
    public DiskScanResult? Result { get; set; }
}
