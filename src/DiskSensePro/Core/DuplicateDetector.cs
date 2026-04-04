using DiskSensePro.Models;

namespace DiskSensePro.Core;

public static class DuplicateDetector
{
    /// <summary>
    /// Groups FileNodes that share the same non-null MD5 hash.
    /// Returns groups sorted by WastedSpace descending.
    /// </summary>
    public static List<DuplicateGroup> Build(IEnumerable<FileNode> files)
    {
        var groups = files
            .Where(f => f.Md5Hash is not null)
            .GroupBy(f => f.Md5Hash!)
            .Where(g => g.Count() > 1)
            .Select(g =>
            {
                var group = new DuplicateGroup
                {
                    Md5Hash = g.Key,
                    FileSize = g.First().LogicalSize
                };
                group.Files.AddRange(g);
                return group;
            })
            .OrderByDescending(g => g.WastedSpace)
            .ToList();

        return groups;
    }
}
