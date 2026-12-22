namespace AlarmManagementAPI.SignalR;

using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.AlarmKPI;
using AlarmManagementAPI.Services.SignalRservice;
using Microsoft.AspNetCore.SignalR;

public class AlarmHub : Hub
{
    private const int MaxSubscriptionsPerConnection = 20;

    private readonly DashboardSubscriptions _subs;
    private readonly IServiceScopeFactory _scopeFactory;

    public AlarmHub(DashboardSubscriptions subs,
                    IServiceScopeFactory scopeFactory)
    {
        _subs = subs;
        _scopeFactory = scopeFactory;
    }

    public async Task Subscribe(string collectorName, int collectorId)
    {
        if (string.IsNullOrWhiteSpace(collectorName) || collectorName.Length > 100)
            throw new HubException("Invalid collector name");

        if (_subs.CountFor(Context.ConnectionId) >= MaxSubscriptionsPerConnection)
            throw new HubException("Too many subscriptions");

        var key = new FeedKey(CollectorFeed.FeedName, collectorName, collectorId);
        var ct = Context.ConnectionAborted;

        using var scope = _scopeFactory.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<IAlarmService>();

        if (!await svc.CollectorExistsAsync(collectorName, collectorId, ct))
            throw new HubException("Collector not found");

        await Groups.AddToGroupAsync(Context.ConnectionId, key.Group, ct);
        _subs.Add(Context.ConnectionId, key);

        // Immediate snapshot to this caller only
        var data = await svc.GetAlarmsAsync(
            new AlarmQuery { CollectorName = key.CollectorName, CollectorId = key.CollectorId }, ct);

        await Clients.Caller.SendAsync("CollectorUpdated",
            new { collectorName = key.CollectorName, id = key.CollectorId, data }, ct);
    }

    public async Task Unsubscribe(string collectorName, int collectorId)
    {
        if (string.IsNullOrWhiteSpace(collectorName) || collectorName.Length > 100)
            return;

        var key = new FeedKey(CollectorFeed.FeedName, collectorName, collectorId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, key.Group);
        _subs.Remove(Context.ConnectionId, key);
    }

    public override Task OnDisconnectedAsync(Exception? ex)
    {
        _subs.RemoveConnection(Context.ConnectionId);   // SignalR removes groups itself
        return base.OnDisconnectedAsync(ex);
    }
}