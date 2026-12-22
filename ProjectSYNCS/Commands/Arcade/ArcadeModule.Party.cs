using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// The other /arcade games: race, crash, blackjack, bomb, quote, temperature, guess and the two boards.
public partial class ArcadeModule
{
    // ---- Race -------------------------------------------------------------------------------------

    [SlashCommand("race", "Lancer une course de Plynlings, avec des paris")]
    public async Task RaceAsync()
    {
        // Looked at now to refuse privately, and again once there are racers.
        if (await RefuseRunningAsync(Tables.All<RaceGame>().FirstOrDefault(r => r.GuildId == Context.Guild.Id), "Une course")) return;

        var now = DateTimeOffset.UtcNow;
        if (PlynlingLife.IsAsleep(now))
        {
            await RespondAsync(Picker.Pick(BotResponses.RaceAsleepLines), ephemeral: true);
            return;
        }

        // Settling the living can write: defer first. The refusals that follow are public, and short.
        await DeferAsync();
        var living = await _plynlings.GetLivingAsync(Context.Guild.Id, now);
        var eligible = living.Where(p => !PlynlingLife.IsFrozen(p) && !p.WarningSent).ToList();
        if (eligible.Count < Race.MinRunners)
        {
            await FollowupAsync(Picker.Pick(BotResponses.RaceNoRunnersLines));
            return;
        }

        var picked = eligible.OrderBy(_ => Random.Shared.Next()).Take(Race.MaxRunners).ToList();
        var runners = new List<RaceRunner>();
        foreach (var p in picked)
        {
            var courage = PlynlingStats.Compute(p, await _plynlings.GetTraitsAsync(p))
                .First(s => s.Stat == PlynlingStat.Courage).Total;
            runners.Add(new RaceRunner(PlynlingCardUi.SafeName(p.Name), p.OwnerId,
                Race.Strength(courage, PlynlingLife.HappinessAt(p, now))));
        }

        var race = new RaceGame
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id,
            StartsAt = now + Race.BettingTime, Runners = runners, Line = Picker.Format(BotResponses.RaceIntroLines, Me),
        };
        if (await RefuseRunningAsync(Tables.Open(race), "Une course")) return;
        await DealAsync(race, PartyCards.RaceLobby, Party.ScheduleRace);
    }

    // ---- Crash ------------------------------------------------------------------------------------

    [SlashCommand("crash", "Une fusée décolle : encaisse avant qu'elle explose")]
    public async Task CrashAsync()
    {
        var crash = new CrashGame
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id, OrganizerId = Context.User.Id,
            LobbyEndsAt = DateTimeOffset.UtcNow + Crash.LobbyTime, CrashPoint = Crash.CrashPoint(Random.Shared),
            Line = Picker.Format(BotResponses.CrashIntroLines, Me),
        };
        if (await RefuseRunningAsync(Tables.Open(crash), "Une fusée")) return;
        await DealAsync(crash, PartyCards.CrashLobby, Party.ScheduleCrash);
    }

    // ---- Blackjack --------------------------------------------------------------------------------

    [SlashCommand("blackjack", "Une main de blackjack contre moi")]
    public async Task BlackjackAsync(
        [Summary("stake", "Ta mise")] [MinValue(Blackjack.MinStake)] [MaxValue(Blackjack.MaxStake)] int stake)
    {
        if (!await CanPayAsync(stake)) return;

        var game = new BlackjackGame
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id, PlayerId = Context.User.Id, Stake = stake,
            Line = Picker.Format(BotResponses.BlackjackDealLines, Me),
        };
        game.Deal(Random.Shared);
        if (await RefuseRunningAsync(Tables.Open(game, g => g.PlayerId == game.PlayerId), "Ta main")) return;

        // A natural: settled at once.
        if (game.Over)
        {
            Tables.End(game.Id);
            await DeferAsync();
            await SendCardAsync(await Party.FinishBlackjackAsync(game));
            return;
        }
        await DealAsync(game, g => PartyCards.BlackjackCard(g), Party.WatchBlackjack);
    }

    // ---- Bomb -------------------------------------------------------------------------------------

    [SlashCommand("bomb", "Patate chaude : passe la bombe avant qu'elle explose (mise : 20)")]
    public async Task BombAsync()
    {
        if (!await CanPayAsync(Bomb.Stake)) return;

        var bomb = new BombGame
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id, OrganizerId = Context.User.Id,
            LobbyEndsAt = DateTimeOffset.UtcNow + Bomb.LobbyTime, Line = Picker.Format(BotResponses.BombIntroLines, Me),
        };
        bomb.Players.Add(Context.User.Id);
        if (await RefuseRunningAsync(Tables.Open(bomb), "Une bombe")) return;
        await DealAsync(bomb, PartyCards.BombLobby, Party.ScheduleBomb);
    }

    // ---- Quote ------------------------------------------------------------------------------------

    [SlashCommand("quote", "Qui a dit ça ? Devine l'auteur d'un vieux message du serveur")]
    public Task QuoteAsync() => StartQuoteAsync();

    private async Task<bool> StartQuoteAsync()
    {
        if (await RefuseRunningAsync(Tables.All<QuoteRound>().FirstOrDefault(q => q.GuildId == Context.Guild.Id), "Une devinette")) return false;

        // Digging through history takes a few calls: defer first.
        await DeferAsync();
        if (await FindQuoteAsync(Context.Guild) is not var (message, choices))
        {
            await FollowupAsync(Picker.Pick(BotResponses.QuoteNothingLines));
            return false;
        }

        var round = new QuoteRound
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id,
            AuthorId = message.Author.Id, Content = message.Content.Trim(), WrittenAt = message.Timestamp,
            SourceLink = message.GetJumpUrl(), Choices = choices, Line = Picker.Pick(BotResponses.QuoteIntroLines),
        };
        if (await RefuseRunningAsync(Tables.Open(round), "Une devinette")) return false;
        await DealAsync(round, q => PartyCards.QuoteCard(q), Party.ScheduleQuote);
        return true;
    }

    /// <summary>
    /// A random old message from a channel everyone can read (not NSFW, not excluded), by a
    /// member still here, plus three decoys: other authors from the same stretch of history when
    /// there are enough, members at random otherwise. Null after a few empty digs.
    /// </summary>
    private async Task<(IMessage Message, IReadOnlyList<(ulong Id, string Name)> Choices)?> FindQuoteAsync(SocketGuild guild)
    {
        var xp = _services.GetRequiredService<XpTracker>();
        var everyone = guild.EveryoneRole;
        var me = guild.CurrentUser;
        var channels = new List<SocketTextChannel>();
        foreach (var c in guild.TextChannels)
        {
            if (c is SocketVoiceChannel or SocketThreadChannel || c.IsNsfw) continue;
            if (c.GetPermissionOverwrite(everyone)?.ViewChannel == PermValue.Deny) continue;
            if (c.Category is SocketCategoryChannel cat && cat.GetPermissionOverwrite(everyone)?.ViewChannel == PermValue.Deny) continue;
            var mine = me.GetPermissions(c);
            if (!mine.ViewChannel || !mine.ReadMessageHistory) continue;
            if (await xp.IsChannelExcludedAsync(guild.Id, c)) continue;
            channels.Add(c);
        }
        if (!everyone.Permissions.ViewChannel || channels.Count == 0) return null;

        var latest = DateTimeOffset.UtcNow - QuoteRules.MinAge;
        for (var attempt = 0; attempt < QuoteRules.Attempts; attempt++)
        {
            var channel = channels[Random.Shared.Next(channels.Count)];
            if (channel.CreatedAt >= latest) continue;
            var span = latest - channel.CreatedAt;
            var at = channel.CreatedAt + TimeSpan.FromTicks((long)(span.Ticks * Random.Shared.NextDouble()));
            IEnumerable<IMessage> batch;
            try
            {
                batch = await channel.GetMessagesAsync(SnowflakeUtils.ToSnowflake(at), Direction.After, 100).FlattenAsync();
            }
            catch
            {
                continue;
            }

            var usable = batch.Where(m => m is IUserMessage { Type: MessageType.Default or MessageType.Reply }
                                          && !m.Author.IsBot && !m.Author.IsWebhook
                                          && m.Timestamp < latest
                                          && QuoteRules.Usable(m.Content.Trim())
                                          && guild.GetUser(m.Author.Id) is not null).ToList();
            if (usable.Count == 0) continue;

            var pick = usable[Random.Shared.Next(usable.Count)];
            var decoys = batch.Select(m => m.Author.Id).Distinct()
                .Where(id => id != pick.Author.Id && guild.GetUser(id) is { IsBot: false })
                .OrderBy(_ => Random.Shared.Next())
                .Take(QuoteRules.Choices - 1)
                .ToList();
            if (decoys.Count < QuoteRules.Choices - 1)
                decoys.AddRange(guild.Users.Where(u => !u.IsBot && u.Id != pick.Author.Id && !decoys.Contains(u.Id))
                    .OrderBy(_ => Random.Shared.Next())
                    .Take(QuoteRules.Choices - 1 - decoys.Count)
                    .Select(u => u.Id));
            if (decoys.Count == 0) continue;

            var choices = decoys.Append(pick.Author.Id)
                .OrderBy(_ => Random.Shared.Next())
                .Select(id => (id, BotResponses.DisplayNameFor(guild.GetUser(id))))
                .ToList();
            return (pick, choices);
        }
        return null;
    }

    // ---- Temperature ------------------------------------------------------------------------------

    [SlashCommand("temperature", "Devine la température de mon processeur (mise : 10)")]
    public async Task TemperatureAsync()
    {
        if (PiHardware.TryReadCpuMilliCelsius() is null)
        {
            await RespondAsync(Picker.Pick(BotResponses.TempNoSensorLines), ephemeral: true);
            return;
        }

        var round = new TemperatureRound
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id,
            EndsAt = DateTimeOffset.UtcNow + TemperatureRules.Window, Line = Picker.Format(BotResponses.TempIntroLines, Me),
        };
        if (await RefuseRunningAsync(Tables.Open(round), "Un pari sur ma température")) return;
        await DealAsync(round, PartyCards.TemperatureCard, Party.ScheduleTemperature);
    }

    // ---- Guess (plus ou moins) --------------------------------------------------------------------

    [SlashCommand("guess", "Plus ou moins : trouve mon nombre en 6 essais (×1,4 ta mise)")]
    public async Task GuessAsync(
        [Summary("stake", "Une mise, si tu veux (0 par défaut)")] [MinValue(0)] [MaxValue(NumberGuess.MaxStake)] int stake = 0)
    {
        if (!await CanPayAsync(stake)) return;

        var game = new GuessGame
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id, PlayerId = Context.User.Id, Stake = stake,
            Secret = Random.Shared.Next(NumberGuess.Min, NumberGuess.Max + 1), Line = Picker.Format(BotResponses.GuessIntroLines, Me),
        };
        if (await RefuseRunningAsync(Tables.Open(game, g => g.PlayerId == game.PlayerId), "Ta partie de plus ou moins")) return;
        await DealAsync(game, g => PartyCards.GuessCard(g), Party.WatchGuess);
    }

    // ---- Boards -----------------------------------------------------------------------------------

    [SlashCommand("puissance4", "Une partie de Puissance 4, contre quelqu'un ou contre moi")]
    public Task Connect4Async(
        [Summary("opponent", "Ton adversaire (personne : c'est moi)")] IUser? opponent = null,
        [Summary("stake", "Une mise, si tu veux (0 par défaut)")] [MinValue(0)] [MaxValue(Duel.MaxStake)] int stake = 0) =>
        StartBoardAsync(BoardKind.Connect4, opponent, stake);

    [SlashCommand("morpion", "Une partie de morpion, contre quelqu'un ou contre moi")]
    public Task TicTacToeAsync(
        [Summary("opponent", "Ton adversaire (personne : c'est moi)")] IUser? opponent = null,
        [Summary("stake", "Une mise, si tu veux (0 par défaut)")] [MinValue(0)] [MaxValue(Duel.MaxStake)] int stake = 0) =>
        StartBoardAsync(BoardKind.TicTacToe, opponent, stake);

    private async Task<bool> StartBoardAsync(BoardKind kind, IUser? opponent, int stake)
    {
        opponent ??= Context.Client.CurrentUser;
        if (!await CanChallengeAsync(opponent, stake)) return false;

        var (againstHer, name) = (opponent.Id == Her, PartyCards.BoardName(kind));
        var game = new BoardGame
        {
            GuildId = Context.Guild.Id, ChannelId = Context.Channel.Id, Kind = kind,
            ChallengerId = Context.User.Id, OpponentId = opponent.Id, AgainstHer = againstHer, Stake = stake,
            Board = kind == BoardKind.Connect4 ? Connect4.NewBoard() : TicTacToe.NewBoard(),
            CheatPending = againstHer && kind == BoardKind.Connect4 && Random.Shared.Next(5) == 0,
            Line = againstHer
                ? Picker.Format(BotResponses.BoardHerStartLines, Me, name)
                : Picker.Format(BotResponses.BoardChallengeLines, Me, $"<@{opponent.Id}>", name),
        };
        if (await RefuseRunningAsync(Tables.Open(game, game.SharesAPlayer), "Une partie avec toi ou ton adversaire")) return false;
        await DealAsync(game, g => PartyCards.BoardCard(g), Party.WatchBoard);
        return true;
    }
}
