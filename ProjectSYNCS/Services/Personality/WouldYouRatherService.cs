using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

/// <summary>One open /wouldyourather: two options, hidden votes, a deadline.</summary>
public sealed class WyrRound
{
    public int Id { get; init; }
    public ulong ChannelId { get; init; }
    // Set once the card is up; until then a click can't reach it anyway.
    public ulong MessageId { get; set; }
    public string A { get; init; } = string.Empty;
    public string B { get; init; } = string.Empty;
    public string Intro { get; init; } = string.Empty;
    public DateTimeOffset EndsAt { get; init; }
    // Who chose what: 0 for A, 1 for B. Changeable until the end. Guarded by the service's lock.
    public Dictionary<ulong, int> Votes { get; } = new();
    // Every edit of the card goes through here, so a count redraw can never land after the reveal.
    public SemaphoreSlim Edits { get; } = new(1, 1);
    // Set under Edits once the reveal starts: later count redraws skip.
    public bool Closed { get; set; }
}

/// <summary>
/// The open /wouldyourather rounds, and the timer that closes each one. Singleton: the votes live
/// here, in memory, so a restart drops open rounds by design (their buttons then answer « expiré »).
/// The close is a fire-and-forget task that catches everything, like ArcadeRunner's timers, and
/// reaches the card through the client — no database involved.
/// </summary>
public sealed class WouldYouRatherService
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    private readonly object _lock = new();
    private readonly Dictionary<int, WyrRound> _rounds = new();
    private int _nextId;

    private readonly DiscordSocketClient _client;
    private readonly ResponsePicker _picker;
    private readonly ILogger<WouldYouRatherService> _logger;

    public WouldYouRatherService(DiscordSocketClient client, ResponsePicker picker, ILogger<WouldYouRatherService> logger)
    {
        _client = client;
        _picker = picker;
        _logger = logger;
    }

    public WyrRound Open(ulong channelId, string a, string b, string intro)
    {
        lock (_lock)
        {
            var round = new WyrRound
            {
                Id = ++_nextId, ChannelId = channelId, A = a, B = b, Intro = intro,
                EndsAt = DateTimeOffset.UtcNow + Window,
            };
            _rounds[round.Id] = round;
            return round;
        }
    }

    // The card never went up: forget the round.
    public void Drop(int id)
    {
        lock (_lock) _rounds.Remove(id);
    }

    /// <summary>
    /// Records a vote. Null when the round is gone (closed, or lost to a restart) or the click
    /// came from another message — ids restart at 1 after a restart, so an old card's button could
    /// otherwise vote in a new round.
    /// </summary>
    public WyrRound? Vote(int id, ulong messageId, ulong userId, int side)
    {
        lock (_lock)
        {
            if (!_rounds.TryGetValue(id, out var round) || round.MessageId != messageId) return null;
            round.Votes[userId] = side;
            return round;
        }
    }

    /// <summary>Redraws the open card's vote count. Skipped once the reveal has started.</summary>
    public Task RefreshCountAsync(WyrRound round, IUserMessage message) => EditAsync(round, () =>
    {
        if (round.Closed) return Task.CompletedTask;
        int votes;
        lock (_lock) votes = round.Votes.Count;
        var (embed, buttons) = WouldYouRatherCards.Open(round, votes);
        return message.ModifyAsync(m => m.Rewrite(embed: embed, buttons: buttons));
    });

    public void ScheduleClose(WyrRound round) => Background.Run(_logger, $"close would-you-rather {round.Id}",
        () => CloseAsync(round), round.EndsAt - DateTimeOffset.UtcNow);

    private Task CloseAsync(WyrRound round)
    {
        // Out of the table, no vote can reach it any more.
        lock (_lock) _rounds.Remove(round.Id);
        var (embed, buttons) = WouldYouRatherCards.Result(round, _picker);
        return EditAsync(round, async () =>
        {
            round.Closed = true;
            if (_client.GetChannel(round.ChannelId) is IMessageChannel channel)
                await channel.ModifyMessageAsync(round.MessageId, m => m.Rewrite(embed: embed, buttons: buttons));
        });
    }

    // One edit of a card at a time. A card deleted in the meantime is only logged.
    private async Task EditAsync(WyrRound round, Func<Task> edit)
    {
        await round.Edits.WaitAsync();
        try
        {
            await edit();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update would-you-rather {RoundId}.", round.Id);
        }
        finally
        {
            round.Edits.Release();
        }
    }
}
