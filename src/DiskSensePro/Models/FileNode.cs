using System.IO;

namespace DiskSensePro.Models;

public sealed class FileNode : ScanNode
{
    public DateTime LastAccessTime { get; init; }
    public string? Md5Hash { get; set; }
    public bool HashSkipped { get; set; }       // true = taille 0, trop grand, ou non unique
    public string? HashError { get; set; }      // message si erreur pendant le hash
    public bool IsHardLink { get; init; }
    private string? _extension;
    public string Extension => _extension ??= Path.GetExtension(Name).ToLowerInvariant();
}
