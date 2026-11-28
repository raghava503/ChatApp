// Hubs/ChatHub.cs
using System.Text.RegularExpressions;
using ChatApp.Data;
using ChatApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

[Authorize]
public class ChatHub(ChatDbContext db, PresenceTracker presence) : Hub
{
    private static readonly Regex RoomPattern = new("^[a-z0-9-]{1,30}$");

    private string UserName =>
        Context.User?.Identity?.Name ?? throw new HubException("Not signed in.");

    private static string ValidRoom(string? room)
    {
        room = (room ?? "").Trim().ToLowerInvariant();
        return RoomPattern.IsMatch(room) ? room : throw new HubException("Invalid room name.");
    }

    public async Task JoinRoom(string room)
    {
        room = ValidRoom(room);
        await Groups.AddToGroupAsync(Context.ConnectionId, room);
        presence.Add(Context.ConnectionId, room, UserName);
        await Clients.Group(room).SendAsync("PresenceChanged", presence.UserIn(room));
    }

    public async Task LeaveRoom(string room)
    {
        room = ValidRoom(room);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, room);
        presence.Remove(Context.ConnectionId, room);
        await Clients.Group(room).SendAsync("PresenceChanged", presence.UserIn(room));
    }

    public async Task SendMessage(string room, string text)
    {
        room = ValidRoom(room);
        if (!presence.IsIn(Context.ConnectionId, room))
            throw new HubException("Join the room first.");

        text = (text ?? "").Trim();
        if (text.Length == 0 || text.Length > 500) return;

        var msg = new Message { Room = room, User = UserName, Text = text };
        db.Messages.Add(msg);
        await db.SaveChangesAsync();
        await Clients.Group(room).SendAsync("ReceiveMessage", msg);
    }

    public Task Typing(string room)
    {
        room = ValidRoom(room);
        if (!presence.IsIn(Context.ConnectionId, room)) return Task.CompletedTask;
        return Clients.OthersInGroup(room).SendAsync("UserTyping", UserName);
    }

    public override async Task OnDisconnectedAsync(Exception? ex)
    {
        foreach (var room in presence.RemoveConnection(Context.ConnectionId))
            await Clients.Group(room).SendAsync("PresenceChanged", presence.UserIn(room));

        await base.OnDisconnectedAsync(ex);
    }
}
