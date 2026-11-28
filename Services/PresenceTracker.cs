using System.Collections.Concurrent;

public class PresenceTracker
{
    private readonly ConcurrentDictionary<(string ConnectionId, string Room), string> _entries = new();

    public void Add(string connectionId, string room, string user) =>
        _entries[(connectionId, room)] = user;

    public bool Remove(string connectionId, string room) =>
        _entries.TryRemove((connectionId, room), out _);

    // On disconnect: remove every room this connection was in, and report which rooms changed
    public string[] RemoveConnection(string connectionId)
    {
        var rooms = _entries.Keys
            .Where(k => k.ConnectionId == connectionId)
            .Select(k => k.Room)
            .ToArray();

        foreach (var room in rooms)
            _entries.TryRemove((connectionId, room), out _);

        return rooms;
    }

    public bool IsIn(string connectionId, string room) =>
        _entries.ContainsKey((connectionId, room));

    public string[] UserIn(string room) =>
        _entries.Where(e => e.Key.Room == room)
                .Select(e => e.Value)
                .Distinct()
                .Order()
                .ToArray();
}
