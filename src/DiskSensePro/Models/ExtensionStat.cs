namespace DiskSensePro.Models;

public sealed class ExtensionStat
{
    public required string Extension { get; init; }  // ".mp4" or "" for no-ext
    public long TotalSize { get; set; }
    public int FileCount { get; set; }
    public double Percentage { get; set; }           // % of total scan size
}
