using AlarmManagementAPI.Models;
using AlarmManagementAPI.Services.AlarmKPI;
using Microsoft.AspNetCore.SignalR;

namespace AlarmManagementAPI.Services.SignalRservice
{
    public record FeedKey(string Feed, string CollectorName, int CollectorId)
    {
        public string Group => $"{Feed}:{CollectorName}:{CollectorId}";
    }

    public interface IDashboardFeed
    {
        string Name { get; }
        TimeSpan Interval { get; }
        Task PublishAsync(IServiceProvider sp, IClientProxy target, FeedKey key, CancellationToken ct);
    }

    public class CollectorFeed : IDashboardFeed
    {
        public const string FeedName = "Collector";

        public string Name => FeedName;
        public TimeSpan Interval => TimeSpan.FromSeconds(3);

        public async Task PublishAsync(IServiceProvider sp, IClientProxy target, FeedKey key, CancellationToken ct)
        {
            var svc = sp.GetRequiredService<IAlarmService>();

            var data = await svc.GetAlarmsAsync(
                new AlarmQuery { CollectorName = key.CollectorName, CollectorId = key.CollectorId }, ct);

            // Key included so the client can route the payload
            await target.SendAsync("CollectorUpdated",
                new { collectorName = key.CollectorName, id = key.CollectorId, data }, ct);
        }
    }

    public class DashboardSubscriptions
    {
        private readonly Dictionary<string, HashSet<FeedKey>> _byConnection = new();
        private readonly object _lock = new();

        public void Add(string connId, FeedKey key)
        {
            lock (_lock)
            {
                if (!_byConnection.TryGetValue(connId, out var set))
                    _byConnection[connId] = set = new();
                set.Add(key);
            }
        }

        public void Remove(string connId, FeedKey key)
        {
            lock (_lock)
            {
                if (_byConnection.TryGetValue(connId, out var set))
                {
                    set.Remove(key);
                    if (set.Count == 0) _byConnection.Remove(connId);
                }
            }
        }

        public void RemoveConnection(string connId)
        {
            lock (_lock) _byConnection.Remove(connId);
        }

        public int CountFor(string connId)
        {
            lock (_lock) return _byConnection.TryGetValue(connId, out var s) ? s.Count : 0;
        }

        // Only keys that at least one connection is watching
        public List<FeedKey> ActiveKeys()
        {
            lock (_lock) return _byConnection.Values.SelectMany(s => s).Distinct().ToList();
        }
    }
}