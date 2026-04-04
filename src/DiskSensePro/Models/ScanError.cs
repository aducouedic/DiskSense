namespace DiskSensePro.Models;

public enum ScanErrorType { AccessDenied, PathTooLong, IoError, SymlinkLoop, HashError }

public sealed class ScanError
{
    public required string Path { get; init; }
    public required ScanErrorType Type { get; init; }
    public required string Message { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
