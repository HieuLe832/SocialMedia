using SocialMedia.Application;
using Microsoft.AspNetCore.Hosting;

namespace SocialMedia.Tests.Integration;

public sealed class ConcurrencyTests : ApiTest
{
    private const string Path = "/system/concurrency";
    protected override void ConfigureHost(IWebHostBuilder builder) =>
        builder.UseSetting("TrafficLimits:Concurrency", "2");

    [Fact]
    public async Task Anonymous_runs_are_isolated_and_show_the_lost_updates_and_the_atomic_fix()
    {
        var client = Client();
        await Task.WhenAll(Check(2), Check(8));
        using var rejected = await Send(client, "POST", Path, 429, new { workers = 4 });
        Assert.NotNull(rejected.Headers.RetryAfter);

        async Task Check(int workers)
        {
            var result = await Json<ConcurrencyResult>(client, "POST", Path, 200, new { workers });
            foreach (var run in new[] { result.Sequential, result.Unsafe, result.Atomic })
            {
                Assert.Equal(workers, run.Steps.Length);
                Assert.All(run.Steps, step =>
                {
                    Assert.True(step.EndMs > step.StartMs);
                    Assert.Equal(step.Before + 1, step.After);
                });
            }

            var expected = Enumerable.Range(1, workers);
            Assert.Equal(workers, result.Sequential.Count);
            Assert.Equal(expected, result.Sequential.Steps.Select(s => s.After));
            for (var i = 1; i < workers; i++)
                Assert.True(result.Sequential.Steps[i].StartMs >= result.Sequential.Steps[i - 1].EndMs);

            foreach (var run in new[] { result.Unsafe, result.Atomic })
                Assert.True(run.Steps.Max(s => s.StartMs) < run.Steps.Min(s => s.EndMs));

            Assert.Equal(1, result.Unsafe.Count);
            Assert.All(result.Unsafe.Steps, step => Assert.Equal(0, step.Before));
            Assert.Equal(workers, result.Atomic.Count);
            Assert.Equal(expected, result.Atomic.Steps.Select(s => s.After).Order());
        }
    }

    [Fact]
    public async Task Rejects_counts_outside_the_lab_limits()
    {
        await Expect(Client(), "POST", Path, 400, new { workers = 1 });
        await Expect(Client(), "POST", Path, 400, new { workers = 9 });
    }
}
