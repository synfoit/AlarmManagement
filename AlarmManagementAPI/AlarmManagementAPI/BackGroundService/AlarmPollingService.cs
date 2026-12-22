//using AlarmManagementAPI.SignalR;
//using Microsoft.AspNetCore.SignalR;

//namespace AlarmManagementAPI.Services.SignalRservice
//{
//    public class DashboardPollingService : BackgroundService
//    {
//        private readonly IHubContext<AlarmHub> _hub;
//        private readonly DashboardSubscriptions _subs;
//        private readonly IEnumerable<IDashboardFeed> _feeds;
//        private readonly IServiceScopeFactory _scopeFactory;
//        private readonly ILogger<DashboardPollingService> _log;
//        private readonly Dictionary<FeedKey, DateTime> _lastRun = new();


//        public DashboardPollingService(IHubContext<AlarmHub> hub,
//                                       DashboardSubscriptions subs,
//                                       IEnumerable<IDashboardFeed> feeds,
//                                       IServiceScopeFactory scopeFactory,
//                                       ILogger<DashboardPollingService> log)
//        {
//            _hub = hub; _subs = subs; _feeds = feeds; _scopeFactory = scopeFactory; _log = log;
//        }


//        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//        {
//            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

//            while (await timer.WaitForNextTickAsync(stoppingToken))
//            {
//                var active = _subs.ActiveKeys();

//                // Forget keys nobody watches any more
//                foreach (var stale in _lastRun.Keys.Except(active).ToList())
//                    _lastRun.Remove(stale);

//                var now = DateTime.Now;
//                var due = new List<(FeedKey Key, IDashboardFeed Feed)>();

//                foreach (var key in active)
//                {
//                    var feed = _feeds.FirstOrDefault(f => f.Name == key.CollectorName);
//                    if (feed is null) continue;

//                    if (!_lastRun.TryGetValue(key, out var last) || now - last >= feed.Interval)
//                    {
//                        _lastRun[key] = now;
//                        due.Add((key, feed));
//                    }
//                }

//                // One DB query per key, shared by every client in that group
//                await Task.WhenAll(due.Select(d => RunFeedAsync(d.Feed, d.Key, stoppingToken)));
//            }
//        }

//        private async Task RunFeedAsync(IDashboardFeed feed, FeedKey key, CancellationToken ct)
//        {
//            try
//            {
//                using var scope = _scopeFactory.CreateScope();
//                await feed.PublishAsync(scope.ServiceProvider, _hub.Clients.Group(key.Group), key, ct);
//            }
//            catch (OperationCanceledException) {

//            }
//            catch (Exception ex)
//            {
//                _log.LogError(ex, "Feed {Feed} failed for {Group}", feed.Name, key.Group);
//            }
//        }
//    }
//}

using AlarmManagementAPI.SignalR;

using Microsoft.AspNetCore.SignalR;

namespace AlarmManagementAPI.Services.SignalRservice

{

    public class DashboardPollingService : BackgroundService

    {

        private readonly IHubContext<AlarmHub> _hub;

        private readonly DashboardSubscriptions _subs;

        private readonly IEnumerable<IDashboardFeed> _feeds;

        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<DashboardPollingService> _log;

        private readonly Dictionary<FeedKey, DateTime> _lastRun = new();

        // so the "no feed found" warning is written once per key, not every second

        private readonly HashSet<FeedKey> _warnedNoFeed = new();

        public DashboardPollingService(IHubContext<AlarmHub> hub,

                                       DashboardSubscriptions subs,

                                       IEnumerable<IDashboardFeed> feeds,

                                       IServiceScopeFactory scopeFactory,

                                       ILogger<DashboardPollingService> log)

        {

            _hub = hub; _subs = subs; _feeds = feeds; _scopeFactory = scopeFactory; _log = log;

        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)

        {

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

            var tick = 0;

            while (await timer.WaitForNextTickAsync(stoppingToken))

            {

                tick++;

                var active = _subs.ActiveKeys().ToList();

                // DEBUG: every 10 seconds show what the poller sees (remove later)

                if (tick % 10 == 0)

                {

                    _log.LogInformation(

                        "Dashboard poll: {Count} active key(s) [{Keys}] | registered feeds [{Feeds}]",

                        active.Count,

                        string.Join(", ", active.Select(k => k.Group)),

                        string.Join(", ", _feeds.Select(f => f.Name)));

                }

                // Forget keys nobody watches any more

                foreach (var stale in _lastRun.Keys.Except(active).ToList())

                    _lastRun.Remove(stale);

                var now = DateTime.UtcNow;

                var due = new List<(FeedKey Key, IDashboardFeed Feed)>();

                foreach (var key in active)

                {

                    var feed = _feeds.FirstOrDefault(f => f.Name == key.Feed);

                    if (feed is null)

                    {

                        // This used to be a silent "continue" -> nothing was ever published

                        if (_warnedNoFeed.Add(key))

                        {

                            _log.LogWarning(

                                "No IDashboardFeed with Name '{Name}' for group {Group}. Registered feeds: [{Feeds}]",

                                key.CollectorName,

                                key.Group,

                                string.Join(", ", _feeds.Select(f => f.Name)));

                        }

                        continue;

                    }

                    // 100 ms tolerance: timer ticks drift, otherwise a 1s interval can skip a tick

                    if (!_lastRun.TryGetValue(key, out var last) ||

                        now - last >= feed.Interval - TimeSpan.FromMilliseconds(100))

                    {

                        _lastRun[key] = now;

                        due.Add((key, feed));

                    }

                }

                // One DB query per key, shared by every client in that group

                await Task.WhenAll(due.Select(d => RunFeedAsync(d.Feed, d.Key, stoppingToken)));

            }

        }

        private async Task RunFeedAsync(IDashboardFeed feed, FeedKey key, CancellationToken ct)

        {

            try

            {

                using var scope = _scopeFactory.CreateScope();

                // DEBUG (remove later)

                _log.LogInformation("Publishing feed {Feed} to group {Group}", feed.Name, key.Group);

                await feed.PublishAsync(scope.ServiceProvider, _hub.Clients.Group(key.Group), key, ct);

            }

            catch (OperationCanceledException) { }

            catch (Exception ex)

            {

                _log.LogError(ex, "Feed {Feed} failed for {Group}", feed.Name, key.Group);

            }

        }

    }

}
