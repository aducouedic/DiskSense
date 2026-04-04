using DiskSensePro.Core.Abstractions;
using DiskSensePro.Core.Models;
using Microsoft.Win32.SafeHandles;
using System.IO;
using System.Runtime.InteropServices;

namespace DiskSensePro.Infrastructure;

public sealed class RealFileSystem : IFileSystem
{
    public string NormalizePath(string path)
    {
        if (path.StartsWith(@"\\?\") || path.StartsWith(@"\\.\"))
            return path;
        if (path.StartsWith(@"\\"))
            return @"\\?\UNC\" + path[2..];
        return @"\\?\" + path;
    }

    public IEnumerable<FileSystemEntry> EnumerateChildren(string path, out Exception? error)
    {
        error = null;
        var normalized = NormalizePath(path);
        try
        {
            var dirInfo = new DirectoryInfo(normalized);
            var results = new List<FileSystemEntry>();
            foreach (var fsi in dirInfo.EnumerateFileSystemInfos("*", new EnumerationOptions
            {
                IgnoreInaccessible = false,
                AttributesToSkip = 0
            }))
            {
                if (TryBuildEntry(fsi, path, out var entry) && entry is not null)
                    results.Add(entry);
            }
            return results;
        }
        catch (Exception ex)
        {
            error = ex;
            return [];
        }
    }

    public bool TryGetEntry(string path, out FileSystemEntry? entry, out Exception? error)
    {
        error = null;
        entry = null;
        try
        {
            var normalized = NormalizePath(path);
            if (Directory.Exists(normalized))
            {
                var di = new DirectoryInfo(normalized);
                TryBuildEntry(di, Path.GetDirectoryName(path), out entry);
            }
            else if (File.Exists(normalized))
            {
                var fi = new FileInfo(normalized);
                TryBuildEntry(fi, Path.GetDirectoryName(path), out entry);
            }
            return entry is not null;
        }
        catch (Exception ex)
        {
            error = ex;
            return false;
        }
    }

    private static bool TryBuildEntry(FileSystemInfo fsi, string? parentPath, out FileSystemEntry? entry)
    {
        entry = null;
        try
        {
            var isDir = fsi is DirectoryInfo;
            var isSymlink = fsi.Attributes.HasFlag(FileAttributes.ReparsePoint);
            var isJunction = isDir && isSymlink;
            long logicalSize = 0;
            long allocatedSize = 0;
            if (fsi is FileInfo fi)
            {
                logicalSize = fi.Length;
                allocatedSize = GetAllocatedSize(fi.FullName, fi.Length);
            }

            entry = new FileSystemEntry(
                FullPath: fsi.FullName,
                Name: fsi.Name,
                ParentPath: parentPath,
                IsDirectory: isDir,
                LogicalSize: logicalSize,
                AllocatedSize: allocatedSize,
                IsSymlink: isSymlink && !isDir,
                IsJunction: isJunction,
                Attributes: fsi.Attributes,
                CreationTime: fsi.CreationTimeUtc,
                LastWriteTime: fsi.LastWriteTimeUtc,
                LastAccessTime: fsi.LastAccessTimeUtc,
                VolumeSerialNumber: GetVolumeSerial(fsi.FullName),
                FileIndex: GetFileIndex(fsi.FullName)
            );
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static long GetAllocatedSize(string path, long logicalSize)
    {
        uint lo = GetCompressedFileSizeW(path, out uint hi);
        if (lo == 0xFFFFFFFF && Marshal.GetLastWin32Error() != 0)
            return logicalSize;
        long compressed = ((long)hi << 32) | lo;
        return compressed > 0 ? compressed : logicalSize;
    }

    private static ulong GetVolumeSerial(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path) ?? "C:\\";
            GetVolumeInformation(root, null, 0, out uint serial, out _, out _, null, 0);
            return serial;
        }
        catch { return 0; }
    }

    private static ulong GetFileIndex(string path)
    {
        try
        {
            using var h = CreateFile(path,
                0,
                FileShare.ReadWrite | FileShare.Delete,
                nint.Zero,
                FileMode.Open,
                FileAttributes.Normal | (FileAttributes)0x02000000, // FILE_FLAG_BACKUP_SEMANTICS
                nint.Zero);
            if (h.IsInvalid) return 0;
            GetFileInformationByHandle(h.DangerousGetHandle(), out var info);
            return ((ulong)info.nFileIndexHigh << 32) | info.nFileIndexLow;
        }
        catch { return 0; }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetCompressedFileSizeW(string lpFileName, out uint lpFileSizeHigh);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetVolumeInformation(string lpRootPathName,
        char[]? lpVolumeNameBuffer, int nVolumeNameSize, out uint lpVolumeSerialNumber,
        out uint lpMaximumComponentLength, out uint lpFileSystemFlags,
        char[]? lpFileSystemNameBuffer, int nFileSystemNameSize);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string lpFileName, uint dwDesiredAccess,
        FileShare dwShareMode, nint lpSecurityAttributes, FileMode dwCreationDisposition,
        FileAttributes dwFlagsAndAttributes, nint hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandle(nint hFile,
        out BY_HANDLE_FILE_INFORMATION lpFileInformation);

    [StructLayout(LayoutKind.Sequential)]
    private struct BY_HANDLE_FILE_INFORMATION
    {
        public uint dwFileAttributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftCreationTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftLastAccessTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftLastWriteTime;
        public uint dwVolumeSerialNumber;
        public uint nFileSizeHigh;
        public uint nFileSizeLow;
        public uint nNumberOfLinks;
        public uint nFileIndexHigh;
        public uint nFileIndexLow;
    }
}
