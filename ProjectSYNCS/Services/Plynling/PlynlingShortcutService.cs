using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// The typed shortcuts (Helpers/Plynling/PlynlingShortcut): ;pl, ;pl @x, ;pl visit @x (or ;visit @x), ;forage,
// ;work and ;daily. Each runs the code its slash command runs (EarningService, PlynlingCareService.LookAsync,
// PlynlingVisitRunner.OpenAsync) and posts the same answer as a reply, so the two entry points cannot drift.
//
// A message cannot be answered privately, so a refusal is a reply that deletes itself after
// RefusalLife — long enough to read a « prochain service dans 2 heures », short enough not to litter.
//
// A shortcut is a command, not talk: BotService ends the fan-out when this handles a message, so it
// earns no XP and no passive cailloux (Plynling actions grant none — economy.md), draws no chatter and
// counts for no tracker, exactly like the slash command it stands for. It is counted as a command
// (ActivityCounter, /report commands), never as a message.
public sealed class PlynlingShortcutService
{
    private static readonly TimeSpan RefusalLife = TimeSpan.FromSeconds(15);

    private readonly IServiceProvider _services;
    private readonly ILogger<PlynlingShortcutService> _logger;
    private readonly ActivityCounter _activity;

    // Its own gate, per person and shortcut: a held-down Enter posts one card, not five, while ;work
    // straight after ;forage still runs. A repeat inside it is dropped without a word.
    private readonly CooldownGate<(ulong User, ShortcutKind Kind)> _repeat =
        new(TimeSpan.FromSeconds(3), forget: TimeSpan.FromMinutes(10));

    public PlynlingShortcutService(IServiceProvider services, ILogger<PlynlingShortcutService> logger, ActivityCounter activity)
    {
        _activity = activity;
        _services = services;
        _logger = logger;
    }

    /// <summary>Whether the message is a shortcut; its answer is on its way when this returns (<see cref="Start"/>).</summary>
    public bool HandleMessage(SocketMessage rawMessage)
    {
        if (rawMessage is not SocketUserMessage message) return false;
        if (message.Author.IsBot || message.Author.IsWebhook) return false;
        // Guild-only, like the commands: a wallet and a Plynling belong to one server.
        if (message.Channel is not SocketGuildChannel channel) return false;
        if (PlynlingShortcut.Parse(message.Content) is not { } shortcut) return false;
        // Her name for her tag (« ;pl visit syncs »): her Ping-Qilin, like « ;pl visit @SYNCS ».
        if (shortcut.Her) shortcut = shortcut with { UserId = channel.Guild.CurrentUser.Id, Her = false };
        Start(channel.Guild.Id, message.Author.Id, shortcut.Kind, message.Timestamp, () => RunAsync(message, channel.Guild.Id, shortcut));
        return true;
    }

    /// <summary>
    /// Runs a shortcut off the gateway handler, unless it is a repeat. ;pl draws a card, and on the Pi that can outlast
    /// the 3 seconds everyone else's clicks have. Public for the checks, which have no gateway to send a message.
    /// </summary>
    public void Start(ulong guildId, ulong userId, ShortcutKind kind, DateTimeOffset sentAt, Func<Task> run)
    {
        if (!_repeat.TryClaim((userId, kind))) return;
        var command = CommandPath.Shortcut(kind);
        Background.Run(_logger, $"run {command} for {userId}", async () =>
        {
            var success = false;
            try
            {
                await run();
                success = true;
            }
            finally
            {
                // Counted like the slash command it stands for (/report commands), under its own « ; » key.
                _activity.CountCommand(guildId, command, success, sentAt, userId);
            }
        });
    }

    private async Task RunAsync(SocketUserMessage message, ulong guildId, Shortcut shortcut)
    {
        var now = DateTimeOffset.UtcNow;
        var authorId = message.Author.Id;
        await using var scope = _services.CreateAsyncScope();
        var earnings = scope.ServiceProvider.GetRequiredService<EarningService>();

        switch (shortcut.Kind)
        {
            case ShortcutKind.Work:
                await AnswerAsync(message, await earnings.WorkAsync(guildId, authorId));
                return;
            case ShortcutKind.Daily:
                await AnswerAsync(message, await earnings.DailyAsync(guildId, authorId));
                return;
            // An unknown place forages nothing and starts no wait: it only lists the places.
            case ShortcutKind.Forage when shortcut.BadPlace:
                await RefuseAsync(message, PlynlingShortcut.Where);
                return;
            case ShortcutKind.Forage:
                await AnswerAsync(message, await earnings.ForageAsync(guildId, authorId, ForagePlaces.ByKey(shortcut.Place)));
                return;
            case ShortcutKind.View:
                var care = scope.ServiceProvider.GetRequiredService<PlynlingCareService>();
                var look = await care.LookAsync(guildId, shortcut.UserId ?? authorId, authorId, now);
                await ShowAsync(message, look.Card, look.Refusal);
                return;
            case ShortcutKind.Visit when shortcut.UserId is { } hostId:
                // Mentions off, unlike /plynling visit: the person's own « ;pl visit @x » already pinged the
                // host, and a second ping for one visit is one too many.
                var opening = await scope.ServiceProvider.GetRequiredService<PlynlingVisitRunner>().OpenAsync(guildId, authorId, hostId, now);
                await ShowAsync(message, opening.Card, opening.Refusal);
                return;
            default:
                await RefuseAsync(message, shortcut.Kind == ShortcutKind.Visit ? PlynlingShortcut.VisitWho : PlynlingShortcut.Usage);
                return;
        }
    }

    private Task ShowAsync(SocketUserMessage message, MessageComponent? card, string? refusal) =>
        card is null ? RefuseAsync(message, refusal ?? PlynlingText.Unknown) : message.Channel.SendCardAsync(card, ReplyTo(message));

    private Task AnswerAsync(SocketUserMessage message, (string Text, bool Refused) reply) =>
        reply.Refused
            ? RefuseAsync(message, reply.Text)
            : message.Channel.SendMessageAsync(reply.Text, allowedMentions: AllowedMentions.None, messageReference: ReplyTo(message));

    // The private refusal of the slash command, as a passing reply.
    private async Task RefuseAsync(SocketUserMessage message, string text)
    {
        var sent = await message.Channel.SendMessageAsync(text, allowedMentions: AllowedMentions.None,
            messageReference: ReplyTo(message));
        Background.Run(_logger, "delete a shortcut's refusal", () => sent.DeleteAsync(), RefusalLife);
    }

    // Still posted if the person deleted their message in the meantime.
    private static MessageReference ReplyTo(IMessage message) =>
        new(message.Id, failIfNotExists: false);
}
