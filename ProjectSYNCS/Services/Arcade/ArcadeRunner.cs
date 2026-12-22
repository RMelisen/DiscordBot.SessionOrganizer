using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

/// <summary>
/// Runs the /arcade games past the click that started them: duels and heists, and what every game needs — its
/// timers, its card redrawn, its messages, its settlement (PartyRunner has the other games). Singleton: it holds
/// no state of its own, that's <see cref="ArcadeTables"/>, and opens a scope around each settlement, like every
/// singleton here. Each ending is claimed with <see cref="ArcadeTables.End"/> first, so a timer and a click
/// racing to end the same game can't both settle it.
/// </summary>
public sealed class ArcadeRunner
{
    // Between two beats of a heist's narration: long enough to read, and well clear of the
    // message-edit rate limit.
    private static readonly TimeSpan BeatPause = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan WatchEvery = TimeSpan.FromSeconds(30);

    private readonly ArcadeTables _tables;
    private readonly IServiceProvider _services;
    private readonly DiscordSocketClient _client;
    private readonly ResponsePicker _picker;
    private readonly ILogger<ArcadeRunner> _logger;
    private readonly BadgeAwarder _badges;

    public ArcadeRunner(ArcadeTables tables, IServiceProvider services, DiscordSocketClient client,
        ResponsePicker picker, ILogger<ArcadeRunner> logger, BadgeAwarder badges)
    {
        _tables = tables;
        _services = services;
        _client = client;
        _picker = picker;
        _logger = logger;
        _badges = badges;
    }

    // ---- Duels ------------------------------------------------------------------------------------

    /// <summary>Unanswered, or accepted and a move still missing: called off, and nobody pays.</summary>
    public void WatchDuel(DuelGame duel) => Watch(duel, d =>
        CloseDuelAsync(d, _picker.Pick(d.Accepted ? BotResponses.DuelAbandonedLines : BotResponses.DuelExpiredLines)));

    /// <summary>Both have played: settles the duel and shows both moves. The caller has claimed the end.</summary>
    public async Task FinishDuelAsync(DuelGame duel)
    {
        var (challengerMove, opponentMove) = (duel.Picks[duel.ChallengerId], duel.Picks[duel.OpponentId]);
        var winner = Duel.Compare(challengerMove, opponentMove) > 0 ? duel.ChallengerId : duel.OpponentId;
        var broke = await SettleBetweenAsync(duel, winner);

        var line = duel.AgainstHer ? _picker.Format(BotResponses.DuelHerWinLines, $"<@{duel.ChallengerId}>")
            : broke.Count > 0 ? _picker.Pick(BotResponses.DuelBrokeLines)
            : _picker.Format(BotResponses.DuelWinLines, $"<@{winner}>", $"<@{duel.Other(winner)}>");
        await RepostAsync(duel, ArcadeCards.DuelResult(duel, line, ArcadeCards.StakesLine(duel, winner, broke)));
    }

    /// <summary>
    /// The duel moved on (accepted, a move played, a tie): its card again, as it stands now, pinging
    /// <paramref name="ping"/> with <paramref name="text"/> when there's news for them.
    /// </summary>
    public async Task ShowDuelAsync(DuelGame duel, string? text = null, ulong? ping = null)
    {
        if (Draw(duel, ArcadeCards.DuelCard) is { } card) await RepostAsync(duel, card, text, ping);
    }

    /// <summary>The duel is over without a winner: <paramref name="line"/> says why. The caller has claimed the end.</summary>
    public Task CloseDuelAsync(DuelGame duel, string line) => RepostAsync(duel, ArcadeCards.DuelClosed(duel, line));

    // Every step of a duel moves its card to the bottom of the channel: a new message, then the old one deleted,
    // so it never ends up buried under the conversation. A new message also notifies, which an edit never does.
    // Swallows and logs: a lost repost leaves the old card, which still works.
    private async Task RepostAsync(DuelGame duel, (Embed Embed, MessageComponent Buttons) card, string? text = null, ulong? ping = null)
    {
        await duel.CardGate.WaitAsync();
        try
        {
            if (ChannelOf(duel) is not { } channel) return;
            var old = duel.MessageId;
            var message = await channel.SendMessageAsync(text, embed: card.Embed, components: card.Buttons,
                allowedMentions: ping is { } who ? new AllowedMentions { UserIds = new List<ulong> { who } } : AllowedMentions.None);
            duel.MessageId = message.Id;
            if (old == 0) return;
            try
            {
                await channel.DeleteMessageAsync(old);
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "Old duel card {MessageId} not deleted.", old);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to repost duel {DuelId}'s card.", duel.Id);
        }
        finally
        {
            duel.CardGate.Release();
        }
    }

    // ---- Heists -----------------------------------------------------------------------------------

    /// <summary>The crew leaves when the lobby closes, unless its organizer launches it first.</summary>
    public void ScheduleHeist(HeistGame heist) => Run($"run heist {heist.Id}", () => LaunchHeistAsync(heist), heist.LobbyEndsAt);

    /// <summary>The organizer's « Lancer le casse »: off the click, which has already been answered.</summary>
    public void LaunchHeistNow(HeistGame heist) => Run($"run heist {heist.Id}", () => LaunchHeistAsync(heist));

    // Three beats on the card, then the roll, the settlement, the result, and a reply pinging the crew: they've
    // waited up to 25 minutes and may have wandered off.
    private async Task LaunchHeistAsync(HeistGame heist)
    {
        // The timer and the button race: one of them launches it.
        var crew = _tables.With<HeistGame, List<ulong>?>(heist.Id, h =>
        {
            if (h is null || h.Launched) return null;
            h.Launched = true;
            return h.Crew.ToList();
        });
        if (crew is null) return;

        try
        {
            foreach (var beat in new[] { BotResponses.HeistBeatOneLines, BotResponses.HeistBeatTwoLines, BotResponses.HeistBeatThreeLines })
            {
                await EditAsync(heist, ArcadeCards.HeistStory(_picker.Pick(beat), crew));
                await Task.Delay(BeatPause);
            }

            var success = false;
            ulong blamed = 0;
            var settled = await SettleAsync(heist, crew, Heist.Stake, payers =>
            {
                if (payers.Count == 0) return new Dictionary<ulong, long>();
                success = Random.Shared.NextDouble() < Heist.SuccessChance(payers.Count);
                var net = success ? Heist.Payout(payers.Count) - Heist.Stake : -Heist.Stake;
                if (!success) blamed = payers[Random.Shared.Next(payers.Count)];
                return payers.ToDictionary(p => p, _ => net);
            });

            // Settled (saved) above: a successful heist is a win for each crew member who paid in.
            if (success)
                foreach (var member in settled.Payers) _badges.Increment(heist.GuildId, member, MemberBadges.Keys.Arcade);

            var loot = PebbleEconomy.Cailloux(Heist.Payout(settled.Payers.Count));
            var story = new System.Text.StringBuilder();
            if (settled.Payers.Count == 0)
                story.Append(_picker.Pick(BotResponses.HeistBrokeLines));
            else if (success)
                story.Append(_picker.Format(BotResponses.HeistSuccessLines, loot));
            else
                story.Append(_picker.Format(BotResponses.HeistFailLines, $"<@{blamed}>"));

            if (settled.Dropped.Count > 0)
                story.Append($"\n\n-# Restés à la maison faute de quoi payer leur cagoule : " +
                             $"{FrenchText.Mentions(settled.Dropped, ", ")}.");
            if (settled.Payers.Count > 0)
                story.Append(success
                    ? $"\n-# Chacun repart avec **{loot}** (mise comprise)."
                    : $"\n-# Chacun perd sa mise de **{PebbleEconomy.Cailloux(Heist.Stake)}**.");
            story.Append($"\n-# Quokka renforce sa sécurité : prochain casse <t:{(DateTimeOffset.UtcNow + Heist.Cooldown).ToUnixTimeSeconds()}:R>.");

            await EditAsync(heist, ArcadeCards.HeistStory(story.ToString(), settled.Payers, settled.Payers.Count == 0 ? null : success));
            if (settled.Payers.Count > 0)
                await PostAsync(heist, $"{FrenchText.Mentions(settled.Payers)} " +
                    (success ? "Le casse a réussi, venez voir." : "Le casse est terminé. Venez voir les dégâts."), settled.Payers);
        }
        finally
        {
            _tables.EndHeist(heist);
        }
    }

    // ---- Every game: timers -------------------------------------------------------------------------

    /// <summary>A game's timer or long narration, off the click that started it, at <paramref name="at"/> when that's still ahead.</summary>
    public void Run(string what, Func<Task> work, DateTimeOffset? at = null) => Background.Run(_logger, what, work, at - DateTimeOffset.UtcNow);

    /// <summary>
    /// Looks at a waiting game every half minute until it's over. When nobody has played for too long, it's taken
    /// off the table and <paramref name="close"/> does the rest.
    /// </summary>
    public void Watch<T>(T game, Func<T, Task> close) where T : WaitingGame => Run($"watch {typeof(T).Name} {game.Id}", async () =>
    {
        bool running;
        do
        {
            await Task.Delay(WatchEvery);
            (running, var overdue) = _tables.EndIfOverdue<T>(game.Id, DateTimeOffset.UtcNow);
            if (overdue is not null) await close(overdue);
        } while (running);
    });

    // ---- Every game: cailloux ------------------------------------------------------------------------

    /// <summary><see cref="ArcadeService.SettleAsync"/> in its own scope, with a stake per player.</summary>
    public async Task<ArcadeSettlement> SettleAsync(ArcadeGame game, IReadOnlyList<(ulong Player, long Stake)> stakes,
        Func<IReadOnlyList<ulong>, IReadOnlyDictionary<ulong, long>> decide)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ArcadeService>().SettleAsync(game.GuildId, stakes, decide);
    }

    /// <summary>The same, everybody having staked as much.</summary>
    public Task<ArcadeSettlement> SettleAsync(ArcadeGame game, IEnumerable<ulong> players, long stake,
        Func<IReadOnlyList<ulong>, IReadOnlyDictionary<ulong, long>> decide) =>
        SettleAsync(game, players.Select(p => (p, stake)).ToList(), decide);

    /// <summary>
    /// A game between two: the loser's stake goes to the winner, less the referee's share. Against her only the
    /// human's wallet moves: she pays from nowhere, and keeps nothing. Gives back who could no longer cover the
    /// stake: nobody pays then. The winning human, once settled, counts for the badge; her own wins earn nothing.
    /// </summary>
    public async Task<IReadOnlyList<ulong>> SettleBetweenAsync(TwoPlayerGame game, ulong winner)
    {
        IReadOnlyList<ulong> broke = [];
        if (game.Stake > 0)
        {
            ulong[] humans = game.AgainstHer ? [game.ChallengerId] : [winner, game.Other(winner)];
            broke = (await SettleAsync(game, humans, game.Stake, payers => payers.Count < humans.Length
                ? new Dictionary<ulong, long>()
                : payers.ToDictionary(p => p, p => p == winner ? Duel.WinnerGain(game.Stake) : -game.Stake))).Dropped;
        }
        if (broke.Count == 0 && !(game.AgainstHer && winner == game.OpponentId))
            _badges.Increment(game.GuildId, winner, MemberBadges.Keys.Arcade);
        return broke;
    }

    /// <summary>A prize for something that cost nothing to try: a quote guessed, Quokka hit.</summary>
    public Task RewardAsync(ArcadeGame game, ulong player, long amount) =>
        SettleAsync(game, new[] { player }, 0, payers => payers.ToDictionary(p => p, _ => amount));

    // Her own id: she can own a racer (Ping-Qilin) but never collects a bonus.
    public ulong BotId => _client.CurrentUser?.Id ?? 0;

    // ---- Every game: its card -----------------------------------------------------------------------

    private SocketTextChannel? ChannelOf(ArcadeGame game) => _client.GetGuild(game.GuildId)?.GetTextChannel(game.ChannelId);

    // Built under the lock, so what it shows is consistent; null once the game is over.
    private (Embed Embed, MessageComponent Buttons)? Draw<T>(T game, Func<T, (Embed, MessageComponent)> draw) where T : ArcadeGame =>
        _tables.With<T, (Embed, MessageComponent)?>(game.Id, g => g is null ? null : draw(g));

    /// <summary>A running game's card, redrawn as it stands now.</summary>
    public async Task RedrawAsync<T>(T game, Func<T, (Embed, MessageComponent)> draw) where T : ArcadeGame
    {
        if (Draw(game, draw) is { } card) await EditAsync(game, card);
    }

    /// <summary>Puts this card in place of the game's. Discord never breaks a game: a failed edit skips the frame and is logged.</summary>
    public async Task EditAsync(ArcadeGame game, (Embed Embed, MessageComponent Buttons) card)
    {
        if (game.MessageId == 0) return;
        try
        {
            if (ChannelOf(game) is { } channel)
                await channel.ModifyMessageAsync(game.MessageId, m => m.Rewrite(embed: card.Embed, buttons: card.Buttons));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to edit arcade card {MessageId}.", game.MessageId);
        }
    }

    /// <summary>
    /// A new message in the game's channel (an edit never notifies), pinging exactly <paramref name="ping"/> —
    /// users only. Swallows and logs.
    /// </summary>
    public async Task PostAsync(ArcadeGame game, string text, IReadOnlyCollection<ulong> ping)
    {
        try
        {
            if (ChannelOf(game) is not { } channel) return;
            await channel.SendMessageAsync(text,
                allowedMentions: new AllowedMentions { UserIds = ping.ToList() },
                messageReference: game.MessageId == 0 ? null : new MessageReference(game.MessageId));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to post for arcade game {GameId}.", game.Id);
        }
    }
}
