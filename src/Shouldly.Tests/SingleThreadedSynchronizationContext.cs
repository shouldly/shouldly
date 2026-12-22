using System.Collections.Concurrent;

namespace Shouldly.Tests;

/// <summary>
/// Runs everything posted to it on the thread that called <see cref="Run"/>, as UI frameworks do.
/// While that thread is blocked nothing posted runs, so waiting on such work never finishes.
/// </summary>
internal sealed class SingleThreadedSynchronizationContext : SynchronizationContext
{
    private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> posted = new();

    private SingleThreadedSynchronizationContext()
    {
    }

    public static void Run(Action action)
    {
        var original = Current;
        var context = new SingleThreadedSynchronizationContext();
        SetSynchronizationContext(context);
        try
        {
            action();

            while (context.posted.TryDequeue(out var work))
                work.Callback(work.State);
        }
        finally
        {
            SetSynchronizationContext(original);
        }
    }

    public override void Post(SendOrPostCallback d, object? state) => posted.Enqueue((d, state));
}
