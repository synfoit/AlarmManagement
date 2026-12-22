using Microsoft.AspNetCore.SignalR;

public class NotificationHub : Hub
{
    // Optional: a client can subscribe to one alarm table only
    public Task JoinTable(string tableName) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"{tableName}");

    public Task LeaveTable(string tableName) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"{tableName}");
}