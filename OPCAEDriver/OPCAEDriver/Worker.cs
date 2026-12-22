using System.Threading.Channels;
using Opc;
using Opc.Ae;

namespace OPCAEDriver
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly QueryDependency _query;

        public Worker(ILogger<Worker> logger, QueryDependency query)
        {
            _logger = logger;
            _query = query;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // 1. Load OPC AE configurations from the table
            await _query.FillTagsData(stoppingToken);
            var configs = _query.GetCollectorConfigs();

            if (configs.Count == 0)
            {
                _logger.LogWarning("No OPC AE collector configuration found.");
                return;
            }

            var tasks = new List<Task>();

            // 2. Per collector: own channel + own writer (own LiteDB file) + own thread
            foreach (var config in configs)
            {
                var cfg = config;

                var channel = Channel.CreateUnbounded<AlarmEvent>(new UnboundedChannelOptions
                {
                    SingleReader = true,
                    SingleWriter = false
                });

                // Writer -> alarm_data_{CollectorId}.lite.db
                tasks.Add(Task.Run(
                    () => WriterLoopAsync(cfg, channel.Reader, stoppingToken),
                    CancellationToken.None));

                // Dedicated long-running thread for this OPC AE server
                tasks.Add(Task.Factory.StartNew(
                    () => CollectorLoop(cfg, channel.Writer, stoppingToken),
                    CancellationToken.None,
                    TaskCreationOptions.LongRunning,
                    TaskScheduler.Default));
            }

            await Task.WhenAll(tasks);
        }

        // ------------------------------------------------------------
        // One collector = one OPC AE server. Reconnects automatically.
        // ------------------------------------------------------------
        private void CollectorLoop(
            CollectorConfigDTO config,
            ChannelWriter<AlarmEvent> writer,
            CancellationToken token)
        {
            string url;

            try
            {
                url = config.ConnectionJson;

                if (string.IsNullOrWhiteSpace(url))
                    throw new InvalidOperationException("ConnectionJson is empty.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{Name}] Invalid ConnectionJson. Collector not started.", config.CollectorName);
                return;
            }

            while (!token.IsCancellationRequested)
            {
                Opc.Ae.Server? server = null;
                ISubscription? subscription = null;
                EventChangedEventHandler? handler = null;

                try
                {
                    _logger.LogInformation("[{Name}] Connecting to {Url}", config.CollectorName, url);

                    server = new Opc.Ae.Server(new OpcCom.Factory(), new Opc.URL(url));
                    server.Connect();

                    var state = new SubscriptionState
                    {
                        Name = $"Sub_{config.CollectorId}",
                        Active = true,
                        BufferTime = config.PollIntervalSeconds,
                        MaxSize = 0,
                        ClientHandle = Guid.NewGuid().ToString()
                    };

                    subscription = server.CreateSubscription(state);

                    handler = (events, refresh, lastRefresh) =>
                        OnEventChanged(config, writer, events, refresh);
                    subscription.EventChanged += handler;

                    // Get alarms that are already active
                    subscription.Refresh();

                    _logger.LogInformation("[{Name}] Subscribed.", config.CollectorName);

                    // Stay here while connected; leave on cancel or connection loss
                    while (!token.IsCancellationRequested && server.IsConnected)
                    {
                        token.WaitHandle.WaitOne(TimeSpan.FromSeconds(5));
                    }

                    if (!token.IsCancellationRequested)
                        _logger.LogWarning("[{Name}] Connection lost.", config.CollectorName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[{Name}] Collector error.", config.CollectorName);
                }
                finally
                {
                    Cleanup(config, server, subscription, handler);
                }

                // Wait before reconnect
                if (!token.IsCancellationRequested)
                    token.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
            }

            _logger.LogInformation("[{Name}] Collector stopped.", config.CollectorName);
        }

        private void Cleanup(
            CollectorConfigDTO config,
            Opc.Ae.Server? server,
            ISubscription? subscription,
            EventChangedEventHandler? handler)
        {
            try
            {
                if (subscription != null)
                {
                    if (handler != null)
                        subscription.EventChanged -= handler;
                    subscription.Dispose();
                }

                if (server != null)
                {
                    if (server.IsConnected)
                        server.Disconnect();
                    server.Dispose();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[{Name}] Cleanup error: {Msg}", config.CollectorName, ex.Message);
            }
        }

        // Called on a COM callback thread: keep it fast, just queue
        private void OnEventChanged(
            CollectorConfigDTO config,
            ChannelWriter<AlarmEvent> writer,
            EventNotification[] events,
            bool refresh)
        {
            foreach (var evt in events)
            {
                // NewState bit mask: 0x1 = Enabled, 0x2 = Active, 0x4 = Acknowledged
                var alarm = new AlarmEvent
                {
                   EventID = Guid.NewGuid(),
                    SourceName = evt.SourceID,
                    ServerName = config.CollectorName,
                    EventTimeStamp = evt.Time,
                    Priority = 2,
                    Severity = evt.Severity,
                    Message = evt.Message,
                    ConditionName = evt.ConditionName,
                    SubConditionName = evt.SubConditionName,
                    AlarmClass = evt.EventType.ToString(),
                    Active = (evt.NewState & 0x2) != 0,
                    Acked = (evt.ChangeMask & 0x4) != 0,
                    Inserted = false
                };

                writer.TryWrite(alarm);
            }
        }

        // ------------------------------------------------------------
        // Writer per collector: batches events into that collector's LiteDB
        // ------------------------------------------------------------
        private async Task WriterLoopAsync(
            CollectorConfigDTO config,
            ChannelReader<AlarmEvent> reader,
            CancellationToken token)
        {
            var batch = new List<AlarmEvent>();

            while (true)
            {
                try
                {
                    await reader.WaitToReadAsync(token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                DrainAndSave(config, reader, batch);

                try
                {
                    await Task.Delay(1000, token);   // batching interval
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }

            // Flush whatever is left on shutdown
            DrainAndSave(config, reader, batch);
        }

        private void DrainAndSave(
            CollectorConfigDTO config,
            ChannelReader<AlarmEvent> reader,
            List<AlarmEvent> batch)
        {
            batch.Clear();

            while (batch.Count < 1000 && reader.TryRead(out var item))
                batch.Add(item);

            if (batch.Count == 0)
                return;

            try
            {
                LiteDBService.SaveAlarmToDatabase(config.CollectorId,config.CollectorName, batch);
                _logger.LogDebug("[{Name}] Saved {Count} alarm events.", config.CollectorName, batch.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{Name}] LiteDB save failed for {Count} events.", config.CollectorName, batch.Count);
            }
        }
    }
}