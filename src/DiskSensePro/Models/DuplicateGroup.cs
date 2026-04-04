namespace DiskSensePro.Models;

public sealed class DuplicateGroup
{
    public required string Md5Hash { get; init; }
    public long FileSize { get; init; }
    public List<FileNode> Files { get; } = [];
    public long WastedSpace => FileSize * (Files.Count - 1);
}
