using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// Her games for cailloux. A group because the games are many and belong together. A command checks who can play,
// builds the game, puts it on the table (ArcadeTables) and deals its card; the buttons live in
// ArcadeComponentHandler, the timers and settlements in ArcadeRunner and PartyRunner. Guild-only: a wallet
// belongs to one server.
//
// No defer unless a command has much to read first: most do one or two small reads before they answer (like
// /work), and a deferred reply can't turn a refusal private afterwards.
[Group("arcade", "Les jeux de SYNCS, avec des cailloux en jeu")]
[CommandContextType(InteractionContextType.Guild)]
public partial class ArcadeModule : ArcadeModuleBase
{
    private readonly PlynlingService _plynlings;
    private readonly ChatOffers _offers;
    private readonly ILogger<ArcadeModule> _logger;
    // XpTracker is internal and a module's constructor is public: resolved when needed instead.
    private readonly IServiceProvider _services;

    public ArcadeModule(ArcadeTables tables, ArcadeRunner arcade, PartyRunner party, ArcadeService wallets, ResponsePicker picker,
        PlynlingService plynlings, ChatOffers offers, ILogger<ArcadeModule> logger, IServiceProvider services)
        : base(tables, arcade, party, wallets, picker)
    {
        _plynlings = plynlings;
        _offers = offers;
        _logger = logger;
        _services = services;
    }

    private string Me => $"<@{Context.User.Id}>";

    private ulong Her => Context.Client.CurrentUser.Id;

    // ---- Every game -------------------------------------------------------------------------------

    /// <summary>
    /// A game stands in the way of theirs (<see cref="ArcadeTables.Open"/>): says so, and where. False when there is
    /// none. <paramref name="what"/> opens the sentence (« Une course »).
    /// </summary>
    private async Task<bool> RefuseRunningAsync(ArcadeGame? running, string what)
    {
        if (running is null) return false;
        var where = running.MessageId == 0 ? "." : $" : {MessageFormat.Link(running.GuildId, running.ChannelId, running.MessageId)}";
        var refusal = $"{what} est déjà en cours{where}";
        if (Context.Interaction.HasResponded) await FollowupAsync(refusal, ephemeral: true);
        else await RespondAsync(refusal, ephemeral: true);
        return true;
    }

    /// <summary>
    /// Answers with the card of a game just put on the table, pinging whoever it challenges, then starts its timer.
    /// When the card can't be posted, the game is off the table again.
    /// </summary>
    private async Task DealAsync<T>(T game, Func<T, (Embed, MessageComponent)> draw, Action<T> start) where T : ArcadeGame
    {
        try
        {
            var challenged = game is TwoPlayerGame { AgainstHer: false } challenge ? new List<ulong> { challenge.OpponentId } : [];
            var message = await PostCardAsync(draw(game), challenged.Count == 0 ? null : FrenchText.Mentions(challenged),
                mentions: new AllowedMentions { UserIds = challenged });
            game.MessageId = message.Id;
            start(game);
        }
        catch
        {
            Tables.End(game.Id);
            throw;
        }
    }

    /// <summary>Whether they can play this person for this stake: not themselves, not another bot, and both can pay. Says why not.</summary>
    private async Task<bool> CanChallengeAsync(IUser opponent, long stake)
    {
        string refusal;
        if (opponent.Id == Context.User.Id) refusal = Picker.Pick(BotResponses.ChallengeSelfLines);
        else if (opponent.IsBot && opponent.Id != Her) refusal = Picker.Pick(BotResponses.ChallengeBotLines);
        else if (!await CanPayAsync(stake)) return false;
        else if (stake == 0 || opponent.Id == Her || await Wallets.BalanceAsync(Context.Guild.Id, opponent.Id) >= stake) return true;
        else refusal = $"<@{opponent.Id}> n'a pas de quoi suivre une mise de **{PebbleEconomy.Cailloux(stake)}**.";

        await RespondAsync(refusal, ephemeral: true, allowedMentions: AllowedMentions.None);
        return false;
    }

    // ---- Duel -------------------------------------------------------------------------------------

    [SlashCommand("duel", "Défier quelqu'un à pierre-feuille-ciseaux, avec des cailloux en jeu")]
    public Task DuelAsync(
        [Summary("opponent", "Qui tu défies (moi aussi, si tu l'oses)")] IUser opponent,
        [Summary("stake", "Combien de cailloux chacun met en jeu")]
        [MinValue(Duel.MinStake)] [MaxValue(Duel.MaxStake)] int stake) => StartDuelAsync(opponent, stake);

    // True when the duel is on, false when it was refused (the click on a chat offer wants to know).
    private async Task<bool> StartDuelAsync(IUser opponent, int stake)
    {
        if (!await CanChallengeAsync(opponent, stake)) return false;

        var duel = new DuelGame
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id,
            ChallengerId = Context.User.Id, OpponentId = opponent.Id, AgainstHer = opponent.Id == Her, Stake = stake,
        };
        if (await RefuseRunningAsync(Tables.Open(duel, duel.SharesAPlayer), "Un duel avec toi ou ton adversaire")) return false;

        // She always accepts. And always wins. She doesn't say so.
        duel.Line = duel.AgainstHer
            ? Picker.Format(BotResponses.DuelHerAcceptLines, Me)
            : Picker.Format(BotResponses.DuelChallengeLines, Me, $"<@{opponent.Id}>");
        // Challenging Papa: she warns the challenger. Talk only — the game stays fair.
        if (opponent.Id == AvailabilityService.OwnerId) duel.Line += "\n\n" + Picker.Pick(BotResponses.DuelOwnerWarningLines);
        await DealAsync(duel, ArcadeCards.DuelCard, Arcade.WatchDuel);
        return true;
    }

    // ---- Heist ------------------------------------------------------------------------------------

    [SlashCommand("heist", "Monter une équipe pour braquer la planque de Quokka")]
    public async Task HeistAsync()
    {
        if (!await CanPayAsync(Heist.Stake, "pour la cagoule")) return;

        var heist = new HeistGame
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id, OrganizerId = Context.User.Id,
            LobbyEndsAt = DateTimeOffset.UtcNow + Heist.LobbyTime,
        };
        heist.Crew.Add(Context.User.Id);
        if (await RefuseRunningAsync(Tables.OpenHeist(heist, out var alertUntil), "Un casse")) return;
        if (alertUntil is { } until)
        {
            await RespondAsync(Picker.Format(BotResponses.HeistCooldownLines, $"<t:{until.ToUnixTimeSeconds()}:R>"), ephemeral: true);
            return;
        }

        heist.Line = Picker.Format(BotResponses.HeistIntroLines, Me);
        await DealAsync(heist, ArcadeCards.HeistLobby, Arcade.ScheduleHeist);
    }
}
