using System.Diagnostics;

namespace SocialMedia.Application;

public sealed record CounterStep(double StartMs, double EndMs, int Before, int After);
public sealed record CounterRun(int Count, CounterStep[] Steps);
public sealed record ConcurrencyResult(CounterRun Sequential, CounterRun Unsafe, CounterRun Atomic);

public static class ConcurrencyLab
{
    private enum Mode { Sequential, Unsafe, Atomic }

    public static async Task<ConcurrencyResult> RunAsync(int workers, CancellationToken cancellationToken)
    {
        using var activity = LayerActivity.Start("ConcurrencyLab.RunAsync");
        if (workers is < 2 or > 8)
            throw new UseCaseException(ErrorKind.Validation, "Chọn từ 2 đến 8 tác vụ.");

        return new ConcurrencyResult(
            await MeasureAsync(Mode.Sequential, workers, cancellationToken),
            await MeasureAsync(Mode.Unsafe, workers, cancellationToken),
            await MeasureAsync(Mode.Atomic, workers, cancellationToken));
    }

    private static async Task<CounterRun> MeasureAsync(Mode mode, int workers, CancellationToken cancellationToken)
    {
        var counter = 0;
        var clock = Stopwatch.StartNew();
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<CounterStep> IncrementAsync()
        {
            var start = clock.Elapsed.TotalMilliseconds;
            var snapshot = counter;
            await ready.Task;
            await Task.Delay(80, cancellationToken); // Simulate waiting for I/O.

            if (mode == Mode.Atomic)
            {
                var value = Interlocked.Increment(ref counter);
                return new CounterStep(start, clock.Elapsed.TotalMilliseconds, value - 1, value);
            }

            // Deliberately write from the old snapshot to illustrate a lost update.
            counter = snapshot + 1;
            return new CounterStep(start, clock.Elapsed.TotalMilliseconds, snapshot, snapshot + 1);
        }

        CounterStep[] steps;
        if (mode == Mode.Sequential)
        {
            ready.SetResult();
            steps = new CounterStep[workers];
            for (var i = 0; i < workers; i++)
                steps[i] = await IncrementAsync();
        }
        else
        {
            // Every task reaches the gate before any can write, even on a single core.
            var tasks = Enumerable.Range(0, workers).Select(_ => IncrementAsync()).ToArray();
            ready.SetResult();
            steps = await Task.WhenAll(tasks);
        }

        return new CounterRun(counter, steps);
    }
}
