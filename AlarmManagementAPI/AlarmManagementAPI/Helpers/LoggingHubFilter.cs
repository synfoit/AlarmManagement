namespace AlarmManagementAPI.Helpers;
using Microsoft.AspNetCore.SignalR;
using System.Text.Json;
using System.Threading.Tasks;

public class LoggingHubFilter : IHubFilter
{
    private readonly ILogger<LoggingHubFilter> _logger;
    public LoggingHubFilter(ILogger<LoggingHubFilter> logger) => _logger = logger;

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        _logger.LogInformation("Hub call {Hub}.{Method} args: {Args}",
            invocationContext.Hub.GetType().Name,
            invocationContext.HubMethodName,
            JsonSerializer.Serialize(invocationContext.HubMethodArguments));
        var result = await next(invocationContext);
        _logger.LogInformation("Hub call {Method} completed with result: {Result}",
            invocationContext.HubMethodName,
            JsonSerializer.Serialize(result));
        return result;
    }

    public async Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
    {
        _logger.LogInformation("Connected: {ConnectionId}", context.Context.ConnectionId);
        await next(context);
    }
    public async Task OnDisconnectedAsync(HubLifetimeContext context, Exception? exception, Func<HubLifetimeContext, Exception?, Task> next)
    {
        _logger.LogInformation("Disconnected: {ConnectionId} (ex: {Ex})", context.Context.ConnectionId, exception?.Message);
        await next(context, exception);
    }
}