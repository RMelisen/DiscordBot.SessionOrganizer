using Discord;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// What her hosted loops share: when a pass comes, and that nothing gets out of one. An exception escaping a
/// hosted service's ExecuteAsync stops the whole bot, so it ends in the log here and the work goes on.
/// </summary>
public static class Loop
{
    /// <summary>
    /// <paramref name="pass"/> again and again until <paramref name="stop"/>, <paramref name="interval"/> after the
    /// last one ended; the first comes after <paramref name="first"/>, an interval too when left out.
    /// </summary>
    /// <param name="client">
    /// Discord, for a loop that needs it: while disconnected its cache is stale and every send would fail, so the
    /// pass is skipped and what was due waits for the next one. Null for a loop that works without.
    /// </param>
    public static async Task EveryAsync(IDiscordClient? client, ILogger logger, TimeSpan interval, Func<Task> pass, CancellationToken stop, TimeSpan? first = null)
    {
        await Task.Delay(first ?? interval, stop);
        while (true)
        {
            await PassAsync(client, logger, pass, stop);
            await Task.Delay(interval, stop);
        }
    }

    /// <summary>
    /// <paramref name="pass"/> at each of the day's moments until <paramref name="stop"/>. <paramref name="momentsOf"/>
    /// gives those of a Paris day (yyyymmdd) in order, the same ones each time it is asked: a restart goes on with
    /// them. One that came while she was down, disconnected or in a pass is gone.
    /// </summary>
    public static async Task AtAsync(IDiscordClient client, ILogger logger, Func<int, IEnumerable<DateTimeOffset>> momentsOf, Func<Task> pass, CancellationToken stop)
    {
        var last = DateTimeOffset.MinValue;
        while (true)
        {
            var now = DateTimeOffset.UtcNow;
            var today = AppTime.DayKey(now);
            // A timer may ring a hair early: the moment just done is behind her all the same.
            var next = momentsOf(today).Concat(momentsOf(AppTime.NextDay(today))).FirstOrDefault(t => t > now && t > last);
            if (next == default)
            {
                await Task.Delay(TimeSpan.FromHours(1), stop);
                continue;
            }

            await Task.Delay(next - now, stop);
            last = next;
            await PassAsync(client, logger, pass, stop);
        }
    }

    private static async Task PassAsync(IDiscordClient? client, ILogger logger, Func<Task> pass, CancellationToken stop)
    {
        if (client is not null && client.ConnectionState != ConnectionState.Connected) return;
        try
        {
            await pass();
        }
        // A request of its own that timed out is a cancellation too: only hers ends the loop.
        catch (Exception ex) when (ex is not OperationCanceledException || !stop.IsCancellationRequested)
        {
            logger.LogError(ex, "A pass failed; the next one tries again.");
        }
    }

    /// <summary>
    /// Each of <paramref name="items"/> on its own: one that fails is logged as « Failed to {what}. » and costs the
    /// others nothing.
    /// </summary>
    public static async Task EachAsync<T>(ILogger logger, IEnumerable<T> items, Func<T, string> what, Func<T, Task> work)
    {
        foreach (var item in items)
        {
            try
            {
                await work(item);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to {What}.", what(item));
            }
        }
    }

    /// <summary>
    /// Reads what is due, then does each of them on its own (<see cref="EachAsync"/>) in a scope of its own: what a
    /// refused save leaves behind never reaches the next one's. Returns how many were due.
    /// </summary>
    public static async Task<int> SweepAsync<T>(IServiceProvider services, ILogger logger,
        Func<IServiceProvider, Task<List<T>>> due, Func<T, string> what, Func<IServiceProvider, T, Task> work)
    {
        List<T> items;
        await using (var scope = services.CreateAsyncScope()) items = await due(scope.ServiceProvider);
        await EachAsync(logger, items, what, async item =>
        {
            await using var scope = services.CreateAsyncScope();
            await work(scope.ServiceProvider, item);
        });
        return items.Count;
    }

    /// <summary>One step of a pass on its own, as in <see cref="EachAsync"/>: what comes after it still runs.</summary>
    public static Task TryAsync(ILogger logger, string what, Func<Task> work) => EachAsync(logger, [what], w => w, _ => work());
}
