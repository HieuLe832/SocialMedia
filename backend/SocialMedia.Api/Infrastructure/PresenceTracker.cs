namespace SocialMedia.Api.Infrastructure;

// In-memory presence for a single API instance.
public sealed class PresenceTracker
{
    private sealed class Entry
    {
        public HashSet<string> Connections { get; } = [];
        public long Version;
    }

    private readonly Lock gate = new();
    private readonly Dictionary<Guid, Entry> users = [];

    // Returns true only when the user changes from offline to online.
    public bool Connect(Guid userId, string connectionId)
    {
        lock (gate)
        {
            var cameOnline = !users.TryGetValue(userId, out var entry);
            if (cameOnline)
                users[userId] = entry = new();
            entry!.Connections.Add(connectionId);
            entry.Version++;
            return cameOnline;
        }
    }

    // Returns a version when the last connection closed, to confirm after the grace period.
    public long? Disconnect(Guid userId, string connectionId)
    {
        lock (gate)
        {
            if (!users.TryGetValue(userId, out var entry) ||
                !entry.Connections.Remove(connectionId) ||
                entry.Connections.Count > 0)
                return null;
            return ++entry.Version;
        }
    }

    // Returns false if the user reconnected after that version was issued.
    public bool TryGoOffline(Guid userId, long version)
    {
        lock (gate)
        {
            if (!users.TryGetValue(userId, out var entry) ||
                entry.Version != version ||
                entry.Connections.Count > 0)
                return false;
            users.Remove(userId);
            return true;
        }
    }

    public bool IsOnline(Guid userId)
    {
        lock (gate)
            return users.ContainsKey(userId);
    }
}