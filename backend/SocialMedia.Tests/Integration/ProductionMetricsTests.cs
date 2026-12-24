using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Net;

namespace SocialMedia.Tests.Integration;

public sealed class ProductionMetricsTests : ApiTest
{
    [Fact]
    public async Task Request_metrics_use_route_templates_and_bounded_labels()
    {
        var observations = new ConcurrentQueue<(string Name, KeyValuePair<string, object?>[] Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, owner) =>
        {
            if (instrument.Meter.Name == "Mach.Api") owner.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((instrument, _, tags, _) => observations.Enqueue((instrument.Name, tags.ToArray())));
        listener.SetMeasurementEventCallback<double>((instrument, _, tags, _) => observations.Enqueue((instrument.Name, tags.ToArray())));
        listener.Start();
        var (_, client, _) = await Register("metrics_user");
        using var response = await client.GetAsync(Api + "/users/" + Guid.NewGuid() + "?secret=private-query");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(observations, item => item.Name == "mach.http.requests" &&
            item.Tags.Any(tag => tag.Key == "route" && Equals(tag.Value, "/api/v1/users/{id:guid}")) &&
            item.Tags.Any(tag => tag.Key == "status" && Equals(tag.Value, 404)));
        Assert.Contains(observations, item => item.Name == "mach.http.request.duration");
        Assert.All(observations.SelectMany(item => item.Tags), tag =>
            Assert.DoesNotContain("private-query", tag.Value?.ToString() ?? ""));
    }
}
