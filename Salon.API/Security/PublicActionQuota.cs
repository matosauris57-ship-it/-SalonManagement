using System.Collections.Concurrent;

namespace Salon.API.Security;

/// <summary>In-memory counters for anonymous uploads and code requests.</summary>
public sealed class PublicActionQuota
{
    private readonly ConcurrentDictionary<string, List<long>> _hits = new();

    public bool TryConsume(string bucket, string key, int limit, TimeSpan window)
    {
        var now = DateTime.UtcNow.Ticks;
        var span = window.Ticks;
        var list = _hits.GetOrAdd(bucket + "|" + key, _ => new List<long>());
        lock (list)
        {
            list.RemoveAll(tick => now - tick > span);
            if (list.Count >= limit)
                return false;
            list.Add(now);
            return true;
        }
    }
}
