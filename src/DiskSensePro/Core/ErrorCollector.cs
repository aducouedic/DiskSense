using DiskSensePro.Models;
using System.Collections.Concurrent;

namespace DiskSensePro.Core;

/// <summary>Thread-safe accumulator for scan errors. Never throws.</summary>
public sealed class ErrorCollector
{
    private readonly ConcurrentBag<ScanError> _errors = new();

    public void Add(string path, ScanErrorType type, Exception ex)
        => _errors.Add(new ScanError { Path = path, Type = type, Message = ex.Message });

    public void Add(string path, ScanErrorType type, string message)
        => _errors.Add(new ScanError { Path = path, Type = type, Message = message });

    public IReadOnlyList<ScanError> GetAll() => [.. _errors];

    public int Count => _errors.Count;
}
