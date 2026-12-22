using System.Net;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using Poll = ProjectSYNCS.Models.Poll;

namespace ProjectSYNCS.Services;

public enum RepostResult
{
    Reposted,
    NotFound,
    // Closed, cancelled, drawn or expired: nothing left to answer, so nothing to bring back.
    Closed,
}

/// <summary>
/// The cards of sessions, polls, giveaways and /tonight calls, once they are in a channel: posts one,
/// redraws it where it lives, brings it back to the bottom, takes it away. The row always knows where its
/// card is, and a card that can't be posted leaves no row behind. One thing doesn't go through here: a
/// command that answers with its card (/giveaway create, /tonight). Transient, like the DB services it wraps.
/// </summary>
public sealed class PostedCards
{
    private readonly PollService _polls;
    private readonly EventService _events;
    private readonly GiveawayService _giveaways;
    private readonly TonightService _tonight;
    private readonly ILogger<PostedCards> _logger;

    public PostedCards(PollService polls, EventService events, GiveawayService giveaways, TonightService tonight,
        ILogger<PostedCards> logger)
    {
        _polls = polls;
        _events = events;
        _giveaways = giveaways;
        _tonight = tonight;
        _logger = logger;
    }

    /// <summary>
    /// Posts a new row's card in <paramref name="channel"/>. Null once it is there; when it can't be, the row
    /// is removed (nothing listed, reminded or drawn that nobody can see) and the reason comes back, ready
    /// to say.
    /// </summary>
    public async Task<string?> PublishAsync(IGuild guild, IMessageChannel channel, ICardRow row)
    {
        var card = CardOf(guild, row);
        try
        {
            await SendAsync(channel, row, card);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not post {Card} {Id}; removing it.", card.Name, row.Id);
            await card.Remove();
            return Refusal(guild, channel, card.Name);
        }
    }

    /// <summary>
    /// The same for a row that isn't PublishAsync's to remove (a weekly occurrence tried again next pass, a
    /// reward already paid for): throws when it can't be posted, the row left as it was.
    /// </summary>
    public Task PostAsync(IGuild guild, IMessageChannel channel, ICardRow row) => SendAsync(channel, row, CardOf(guild, row));

    /// <summary>
    /// Redraws a card where it lives, from anywhere but a click on the card itself. Never throws: the change
    /// is already saved, and a card a step behind is the worst case.
    /// </summary>
    /// <param name="sessionLink">For a poll that became a session: that session's card.</param>
    public async Task RedrawAsync(IGuild guild, ICardRow row, string? sessionLink = null)
    {
        if (row.MessageId == 0) return;
        try
        {
            if (await guild.GetTextChannelAsync(row.ChannelId) is not { } channel) return;
            var card = CardOf(guild, row, sessionLink);
            try
            {
                await channel.ModifyMessageAsync(row.MessageId, card.Draw);
            }
            catch (HttpException ex) when (ex.HttpCode == HttpStatusCode.BadRequest && card.IsV2 && !card.Over)
            {
                // An embed card from before October 2026 that refuses to become a V2 one: a new one takes
                // its place. Sessions are planned at most 90 days ahead, so none is left after January 2027.
                _logger.LogWarning(ex, "{Card} {Id} refused the V2 edit; reposting it.", card.Name, row.Id);
                await MoveAsync(guild, channel, row, card);
            }
        }
        catch (HttpException ex) when (ex.HttpCode == HttpStatusCode.NotFound)
        {
            _logger.LogDebug(ex, "The card of {Type} {Id} was deleted by hand; nothing to redraw.", row.GetType().Name, row.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not redraw the card of {Type} {Id}.", row.GetType().Name, row.Id);
        }
    }

    /// <summary>
    /// Redraws the card a click came from, through that <paramref name="click"/>, already deferred. Refused there, it goes
    /// through <see cref="RedrawAsync"/>, which can also post a new one, so the click is never lost.
    /// </summary>
    public async Task RedrawClickedAsync(IGuild guild, ICardRow row, IDiscordInteraction click)
    {
        var card = CardOf(guild, row);
        try
        {
            await click.ModifyOriginalResponseAsync(card.Draw);
        }
        catch (HttpException ex)
        {
            _logger.LogWarning(ex, "{Card} {Id} refused the click's edit.", card.Name, row.Id);
            await RedrawAsync(guild, row);
        }
    }

    /// <summary>
    /// Brings a card down to the bottom of <paramref name="target"/>, for the « Republier » menus, the
    /// « Gérer » panels and a reply asking her to « remonter » it. Throws when it can't be posted there: the
    /// card they had is then still where it was.
    /// </summary>
    public async Task<RepostResult> RepostAsync(IGuild guild, IMessageChannel target, CardRef card)
    {
        ICardRow? row = card.Kind switch
        {
            CardKind.Poll => await _polls.GetPollWithVotesAsync(card.Id),
            CardKind.Session => await _events.GetEventWithParticipantsAsync(card.Id),
            CardKind.Giveaway => await _giveaways.GetAsync(card.Id),
            _ => await _tonight.GetAsync(card.Id),
        };
        if (row is null || row.GuildId != guild.Id) return RepostResult.NotFound;
        var drawn = CardOf(guild, row);
        if (drawn.Over) return RepostResult.Closed;
        await MoveAsync(guild, target, row, drawn);
        return RepostResult.Reposted;
    }

    /// <summary>Deletes a row, and its card with it.</summary>
    public async Task RemoveAsync(IGuild guild, ICardRow row)
    {
        await DeleteMessageAsync(guild, row.ChannelId, row.MessageId);
        await CardOf(guild, row).Remove();
    }

    // ---- The four kinds ------------------------------------------------------

    // One row's card: how a refusal names it, whether it's over, what it shows now (a V2 card when Embed is
    // null), and how the row moves or goes. A new kind of card is one more method like the four below.
    private sealed record Card(string Name, bool Over, Embed? Embed, MessageComponent Components,
        Func<ulong, ulong, Task> SetLocation, Func<Task> Remove)
    {
        public bool IsV2 => Embed is null;

        public Task<IUserMessage> SendAsync(IMessageChannel channel) => IsV2
            ? channel.SendCardAsync(Components)
            : channel.SendMessageAsync(embed: Embed, components: Components, allowedMentions: AllowedMentions.None);

        public void Draw(MessageProperties message)
        {
            if (IsV2) message.Show(Components);
            else message.Rewrite(embed: Embed, buttons: Components);
        }
    }

    private Card CardOf(IGuild guild, ICardRow row, string? sessionLink = null) => row switch
    {
        SessionEvent session => SessionCard(guild, session),
        Poll poll => PollCard(poll, sessionLink),
        Giveaway giveaway => GiveawayCard(giveaway),
        TonightCall call => TonightCard(call),
        _ => throw new ArgumentOutOfRangeException(nameof(row), row.GetType().Name, "No card for this row."),
    };

    private Card SessionCard(IGuild guild, SessionEvent session) => new("la carte de la session", session.IsCancelled,
        null, SessionCards.Build(session, guild),
        async (channelId, messageId) =>
        {
            await _events.SetMessageLocationAsync(session.Id, channelId, messageId);
            // The native event's « Détails » link points at the card.
            await SessionEventSync.UpdateAsync(guild, session, _logger);
        },
        () => _events.DeleteEventAsync(session.Id));

    private Card PollCard(Poll poll, string? sessionLink) => new($"le {PollRules.Noun(poll.Kind)}", poll.IsClosed,
        null, PollCards.Build(poll, sessionLink),
        (channelId, messageId) => _polls.SetMessageLocationAsync(poll.Id, channelId, messageId),
        () => _polls.DeletePollAsync(poll.Id));

    private Card GiveawayCard(Giveaway giveaway)
    {
        var (embed, buttons) = GiveawayCards.Build(giveaway);
        return new("le tirage", giveaway.IsClosed, embed, buttons,
            (channelId, messageId) => _giveaways.SetMessageLocationAsync(giveaway.Id, channelId, messageId),
            () => _giveaways.DeleteAsync(giveaway.Id));
    }

    private Card TonightCard(TonightCall call)
    {
        var (embed, buttons) = TonightCards.Build(call);
        return new("l'appel", call.Closed || call.ExpiresAt <= DateTimeOffset.UtcNow, embed, buttons,
            (channelId, messageId) => _tonight.SetMessageLocationAsync(call.Id, channelId, messageId),
            // Closed rather than deleted: open with no card, it would block /tonight until midnight.
            () => _tonight.ClaimCloseAsync(call.Id));
    }

    // ---- Posting, moving, deleting ---------------------------------------------

    private async Task SendAsync(IMessageChannel channel, ICardRow row, Card card)
    {
        var message = await card.SendAsync(channel);
        try
        {
            (row.ChannelId, row.MessageId) = (channel.Id, message.Id);
            await card.SetLocation(channel.Id, message.Id);
        }
        catch
        {
            // Posted, but the row doesn't know it: nobody could answer it.
            await DeleteMessageAsync(channel, message.Id);
            throw;
        }
    }

    // The new card first, then the old one: refused here, the card they had is still there.
    private async Task MoveAsync(IGuild guild, IMessageChannel target, ICardRow row, Card card)
    {
        var (channelId, messageId) = (row.ChannelId, row.MessageId);
        await SendAsync(target, row, card);
        await DeleteMessageAsync(guild, channelId, messageId);
    }

    private async Task DeleteMessageAsync(IGuild guild, ulong channelId, ulong messageId)
    {
        if (messageId != 0 && await guild.GetTextChannelAsync(channelId) is { } channel) await DeleteMessageAsync(channel, messageId);
    }

    private async Task DeleteMessageAsync(IMessageChannel channel, ulong messageId)
    {
        try
        {
            await channel.DeleteMessageAsync(messageId);
        }
        catch (Exception ex)
        {
            // Already gone, most often: that's what was wanted.
            _logger.LogDebug(ex, "Could not delete the card {MessageId}.", messageId);
        }
    }

    // The usual cause is a permission she lacks in that channel, so it names the one missing. The French
    // names are ServerHealth's: the health check and this refusal agree.
    private static string Refusal(IGuild guild, IMessageChannel channel, string what)
    {
        if ((guild as SocketGuild)?.CurrentUser is { } me && channel is IGuildChannel here)
        {
            var missing = ServerHealth.Missing(ChannelNeed.View | ChannelNeed.Send | ChannelNeed.Embed,
                ServerHealthProbe.Have(me.GetPermissions(here)));
            if (missing.Count > 0)
                return $"Je n'ai pas pu poster {what} ici : il me manque la permission {ServerHealth.JoinNames(missing)} dans ce salon. "
                    + "Rien n'a été créé. Demande à un admin, ou relance la commande dans un autre salon.";
        }
        return $"Je n'ai pas pu poster {what} ici, et rien n'a été créé. Réessaie dans un instant — le détail est dans mes logs.";
    }
}
