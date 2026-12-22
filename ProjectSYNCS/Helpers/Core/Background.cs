using Microsoft.Extensions.Logging;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// Work that must not hold up what started it: the gateway handler (every handler after it would wait, and
/// Discord.Net gives it 3 seconds), a click already answered, a sweep. A restart drops it.
/// </summary>
public static class Background
{
    /// <summary>
    /// Runs <paramref name="work"/> on its own, after <paramref name="wait"/> when that's still ahead. A failure
    /// is logged as « Failed to {what}. » and goes no further.
    /// </summary>
    public static void Run(ILogger logger, string what, Func<Task> work, TimeSpan? wait = null) => _ = Task.Run(async () =>
    {
        try
        {
            if (wait is { } ahead && ahead > TimeSpan.Zero) await Task.Delay(ahead);
            await work();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to {What}.", what);
        }
    });

    /// <summary>A wait drawn between two numbers of milliseconds, so she never answers like clockwork.</summary>
    public static TimeSpan Within((int Min, int Max) ms) => TimeSpan.FromMilliseconds(Random.Shared.Next(ms.Min, ms.Max));
}
