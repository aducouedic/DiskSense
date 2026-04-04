namespace DiskSensePro.Models;

public sealed record ScanProgress(
    int FilesScanned,
    int DirectoriesScanned,
    long BytesScanned,
    string? CurrentPath,
    double FilesPerSecond,
    bool IsHashingPhase = false
);
