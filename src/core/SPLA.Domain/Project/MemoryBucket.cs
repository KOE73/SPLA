using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SPLA.Domain.Project;

/// <summary>
/// A non-disk bucket: keys and values (text or binary) live in a dictionary, nothing touches the
/// file system. The reference "there is no host path" backend — <see cref="MapToHostDirectory"/>
/// returns null, which is exactly the shape a server backend (DB rows, object storage, a per-user
/// cloud folder) presents. Any store that works over this works over those; the disk-bound path
/// (<c>MapToHostDirectory</c> != null) is the special case, not the rule.
/// </summary>
public sealed class MemoryBucket : IBucket
{
    private readonly ConcurrentDictionary<string, byte[]> _entries = new(StringComparer.Ordinal);

    public MemoryBucket(string name) => Name = name;

    public string Name { get; }

    public bool Exists(string key) => _entries.ContainsKey(key);

    public string? ReadText(string key)
        => _entries.TryGetValue(key, out var bytes) ? Encoding.UTF8.GetString(bytes) : null;

    public void WriteText(string key, string content)
        => _entries[key] = Encoding.UTF8.GetBytes(content ?? string.Empty);

    public byte[]? ReadBytes(string key)
        => _entries.TryGetValue(key, out var bytes) ? bytes.ToArray() : null;

    public void WriteBytes(string key, byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        _entries[key] = content.ToArray();
    }

    public long? GetSize(string key)
        => _entries.TryGetValue(key, out var bytes) ? bytes.LongLength : null;

    public void Delete(string key) => _entries.TryRemove(key, out _);

    public IReadOnlyList<string> ListKeys()
        => _entries.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();

    /// <summary>Always null — this bucket has no host directory. Disk-bound consumers must degrade;
    /// key/value and binary consumers work unchanged.</summary>
    public string? MapToHostDirectory() => null;
}
