using System.Diagnostics;
using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SocialMedia.Api.Infrastructure;

public sealed class SystemActivityHub : Hub
{
    public const string Path = "/api/system/activity";
}

public sealed class SystemActivityActionFilter : IAsyncActionFilter
{
    private static readonly ActivitySource Source = new("Mach.Api");

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var action = (ControllerActionDescriptor)context.ActionDescriptor;
        using var activity = Source.StartActivity(action.ControllerTypeInfo.Name + "." + action.MethodInfo.Name);
        await next();
    }
}

public sealed record SystemActivityEvent(string RequestId, int Sequence, string Method, string Route,
    string Layer, string? From, string Operation, string Phase, long Timestamp, int? Status, double? DurationMs);

public sealed class SystemActivityPublisher(IHubContext<SystemActivityHub> hub, ILogger<SystemActivityPublisher> logger) : BackgroundService
{
    private static readonly AsyncLocal<RequestActivity?> Current = new();
    private readonly Channel<SystemActivityEvent> events = Channel.CreateBounded<SystemActivityEvent>(new BoundedChannelOptions(2048)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.DropOldest
    });

    private static string? Layer(string source) => source switch
    {
        "Mach.Api" => "api",
        "Mach.Application" => "application",
        "Mach.Domain" => "domain",
        "Mach.Infrastructure" => "infrastructure",
        "Mach.PostgreSQL" => "postgres",
        _ => null
    };

    public RequestActivity Begin(string method, string route)
    {
        var activity = new RequestActivity(this, method, route, Current.Value);
        Current.Value = activity;
        activity.Emit("api", null, "HTTP request", "entered");
        return activity;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => Layer(source.Name) is not null,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => Current.Value?.Owner == this
                ? ActivitySamplingResult.PropagationData : ActivitySamplingResult.None,
            SampleUsingParentId = (ref ActivityCreationOptions<string> _) => Current.Value?.Owner == this
                ? ActivitySamplingResult.PropagationData : ActivitySamplingResult.None,
            ActivityStarted = activity =>
            {
                if (Current.Value is not { } request || request.Owner != this) return;
                var layer = Layer(activity.Source.Name)!;
                var parent = activity.Parent;
                while (parent is not null && Layer(parent.Source.Name) is null) parent = parent.Parent;
                request.Emit(layer, parent is null ? "api" : Layer(parent.Source.Name), activity.OperationName, "entered");
            }
        };
        ActivitySource.AddActivityListener(listener);
        await foreach (var item in events.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await hub.Clients.All.SendAsync("Activity", item, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not broadcast system activity");
            }
        }
    }

    public sealed class RequestActivity : IDisposable
    {
        private readonly string id = Guid.NewGuid().ToString("N");
        private readonly string method;
        private readonly string route;
        private readonly RequestActivity? previous;
        private readonly object gate = new();
        private int sequence;
        private bool completed;
        internal SystemActivityPublisher Owner { get; }

        internal RequestActivity(SystemActivityPublisher owner, string method, string route, RequestActivity? previous)
        {
            Owner = owner;
            this.method = method;
            this.route = route;
            this.previous = previous;
        }

        internal void Emit(string layer, string? from, string operation, string phase, int? status = null, double? elapsed = null)
        {
            lock (gate)
            {
                if (completed) return;
                Owner.events.Writer.TryWrite(new SystemActivityEvent(id, ++sequence, method, route, layer, from,
                    operation, phase, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), status, elapsed));
                completed = phase == "completed";
            }
        }

        public void Complete(int status, double elapsed) => Emit("api", null, "HTTP response", "completed", status, elapsed);

        public void Dispose()
        {
            Current.Value = previous;
        }
    }
}
