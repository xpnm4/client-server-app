using System.Collections.Concurrent;

namespace EventHub.CsrfDemo;

public sealed class DemoRegistrations
{
    private readonly ConcurrentDictionary<string, int> counts = new();

    public int Count(string userId) => counts.GetValueOrDefault(userId);

    public int Register(string userId) => counts.AddOrUpdate(userId, 1, (_, count) => count + 1);
}
