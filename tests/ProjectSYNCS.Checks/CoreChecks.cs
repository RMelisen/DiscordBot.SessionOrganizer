using System.Collections.Concurrent;
using System.Globalization;
using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;
using static Check;

// 87. The database's shape, and the small tools everything uses: work left running behind (Background), what comes
// back again and again (Loop), a line picked then filled in (ResponsePicker.Format), a reaction added
// (BotChat.ReactAsync), a private message (BotChat.DmAsync), what she takes back (SecondThoughts), a row found or
// added (AppDbContext.FindOrAddAsync), what is forgotten in time (MapSweep, BoundedMap), days as numbers (AppTime), hours
// whatever the machine's language.
public static class CoreChecks
{
    public static async Task Run()
    {
        Model();
        Days();
        await Task.WhenAll(LoopedAsync(), LoopStoppedAsync(), AtMomentsAsync(), OneByOneAsync(), DmAsync());
        MomentsOfADay();
        await LeftRunningAsync();
        await ShortcutAsideAsync();
        PickedThenFilledIn();
        await ReactedAsync();
        await TakenBackAsync();
        await FoundOrAddedAsync();
        Forgotten();
        await HoursAnywhereAsync();
    }

    // The bot doesn't start on a model that moved without a migration, and an id past the signed half must come back whole.
    private static void Model()
    {
        using var db = new TestDb();
        using (var c = db.New())
            if (c.Database.HasPendingModelChanges()) Fail("database: the model changed without a migration (dotnet ef migrations add <Name>)");

        db.Wallet(1, ulong.MaxValue, 7);
        using var read = db.New();
        var ids = new[] { 5ul, ulong.MaxValue };
        if (read.PebbleWallets.SingleOrDefault(w => ids.Contains(w.UserId)) is not { UserId: ulong.MaxValue }) Fail("database: the largest id isn't found in a list");
    }

    // One row a person, whether it is in the database, still to be saved, or not there at all.
    private static async Task FoundOrAddedAsync()
    {
        using var db = new TestDb();
        db.Wallet(1, 10, 500);
        await using var c = db.New();
        Task<PebbleWallet> WalletAsync(ulong user) =>
            c.FindOrAddAsync(w => w.GuildId == 1 && w.UserId == user, () => new PebbleWallet { GuildId = 1, UserId = user, Balance = 20 });

        var stored = await WalletAsync(10);
        if (stored.Balance != 500) Fail($"rows: a stored one read as {stored.Balance} instead of 500");
        stored.Balance = 400;
        if ((await WalletAsync(10)).Balance != 400) Fail("rows: a second look loses what the first one changed");

        var added = await WalletAsync(11);
        if (added.Balance != 20) Fail("rows: a missing one isn't made as asked");
        if (!ReferenceEquals(added, await WalletAsync(11))) Fail("rows: a second one is added for the same person before the save");
        if (db.Balance(1, 11) != 0 || db.Balance(1, 10) != 500) Fail("rows: saved before the caller does");
        await c.SaveChangesAsync();
        if ((db.Balance(1, 10), db.Balance(1, 11)) != (400, 20)) Fail($"rows: the save kept {db.Balance(1, 10)} and {db.Balance(1, 11)} instead of 400 and 20");
        await using var after = db.New();
        if (await after.PebbleWallets.CountAsync() != 2) Fail("rows: not one a person once saved");
    }

    // Mid-walk, in both kinds of map she keeps.
    private static void Forgotten()
    {
        foreach (var map in new IDictionary<int, int>[] { new Dictionary<int, int>(), new ConcurrentDictionary<int, int>() })
        {
            for (var i = 0; i < 100; i++) map[i] = i;
            var gone = map.RemoveWhere((key, value) => key % 2 == 0 || value > 90);
            if (gone != 55 || map.Count != 45 || !map.Keys.All(k => k % 2 == 1 && k < 90))
                Fail($"forgetting: {map.Count} left in a {map.GetType().Name} instead of 45, {gone} told");
        }

        // The last three: the oldest goes, one said again doesn't get younger, and one taken is taken once.
        var last = new BoundedMap<int, string>(3);
        foreach (var (key, value) in new[] { (1, "a"), (2, "b"), (3, "c"), (1, "d") }) last.Set(key, value);
        if (!last.TryGet(1, out var first) || first != "d") Fail($"remembering: the first of three is « {first} » instead of « d »");
        last.Set(4, "e");
        var kept = string.Concat(Enumerable.Range(1, 4).Select(k => last.TryGet(k, out var v) ? v : "·"));
        if (kept != "·bce") Fail($"remembering: the last three of four are « {kept} » instead of « ·bce »");
        if (!last.TryTake(3, out var taken) || taken != "c") Fail($"remembering: took « {taken} » instead of « c »");
        if (last.TryTake(3, out _) || last.TryGet(3, out _)) Fail("remembering: taken twice");
    }

    private static void Days()
    {
        foreach (var (day, next) in new[] { (20261130, 20261201), (20261231, 20270101), (20280228, 20280229), (20270228, 20270301) })
            if (AppTime.NextDay(day) != next) Fail($"days: {AppTime.NextDay(day)} follows {day} instead of {next}");
        if (AppTime.DayKey(new DateTime(2026, 3, 9, 23, 59, 0)) != 20260309) Fail("days: a date reads as another day");
        if (StatsPeriod.AllTime.FirstDay() != 0) Fail("days: all time starts somewhere");
        if ((StatsPeriod.Week.FirstDay(), StatsPeriod.Month.FirstDay()) != (AppTime.KeyDaysAgo(6), AppTime.KeyDaysAgo(29)))
            Fail($"days: the week starts on {StatsPeriod.Week.FirstDay()}, the month on {StatsPeriod.Month.FirstDay()}");
    }

    private static readonly TimeSpan Never = TimeSpan.FromHours(1), AtOnce = TimeSpan.FromMilliseconds(1);

    private static async Task<bool> SoonAsync(Func<bool> seen)
    {
        for (var i = 0; i < 250 && !seen(); i++) await Task.Delay(20);
        return seen();
    }

    // Each on its own clock, skipped while Discord is away, and one that goes wrong is only one.
    // The moments a day gets from its date (DayMoments), on Quokka's numbers; Ping-Qilin's are in MascotCareChecks.
    private static void MomentsOfADay()
    {
        var days = 0;
        var counts = new int[QuokkaRaid.MaxPerDay + 1];
        for (var day = new DateTime(2026, 1, 1); day < new DateTime(2030, 1, 1); day = day.AddDays(1), days++)
        {
            var key = AppTime.DayKey(day);
            var slots = QuokkaRaid.SlotsFor(key);
            if (slots.Count >= counts.Length) { Fail($"moments: {slots.Count} raids on {key}"); return; }
            counts[slots.Count]++;
            var hours = slots.Select(s => AppTime.ToZoned(s).Hour).ToList();
            if (slots.Any(s => AppTime.DayKey(s) != key) || hours.Any(h => h is < QuokkaRaid.FirstHour or > QuokkaRaid.LastHour)
                || hours.Zip(hours.Skip(1)).Any(h => h.First >= h.Second)) Fail($"moments: raids of {key} at {string.Join(", ", hours)} h");
        }
        if (counts.Any(c => c < days / 7)) Fail($"moments: over {days} days, {string.Join("/", counts)} with 0, 1, 2… raids");
    }

    private static async Task LoopedAsync()
    {
        var log = new LogBook();
        using var stop = new CancellationTokenSource();
        var online = true;
        var client = Fake.Of<IDiscordClient>(("get_ConnectionState", _ => online ? ConnectionState.Connected : ConnectionState.Disconnected));
        var (often, once, later, offline, wrong) = (0, 0, 0, 0, 0);
        Task Count(ref int passes) { passes++; return Task.CompletedTask; }

        _ = Loop.EveryAsync(client, log, Never, () => Count(ref once), stop.Token, first: TimeSpan.Zero);
        _ = Loop.EveryAsync(client, log, AtOnce, () => Count(ref later), stop.Token, first: Never);
        _ = Loop.EveryAsync(client, log, Never, () => Count(ref later), stop.Token);
        _ = Loop.EveryAsync(null, log, AtOnce, () => Count(ref offline), stop.Token);
        _ = Loop.EveryAsync(client, log, AtOnce, () => Count(ref often), stop.Token);
        if (!await SoonAsync(() => often > 3 && once > 0 && offline > 3)) Fail($"loops: {often} passes, {once} at the start and {offline} without Discord");
        if (once != 1) Fail($"loops: {once} passes at the start instead of one, then an hour");
        if (later != 0) Fail("loops: one that should wait an hour has passed");

        online = false;
        await Task.Delay(100);
        var (away, alone) = (often, offline);
        await Task.Delay(200);
        if (often != away) Fail("loops: passes while Discord is away");
        if (!await SoonAsync(() => offline > alone)) Fail("loops: one that needs nothing from Discord waits for it");
        online = true;
        if (!await SoonAsync(() => often > away)) Fail("loops: doesn't pick up when Discord is back");
        if (log.Lines.Count != 0) Fail("loops: complain of passes that went well: " + log.Lines[0]);

        _ = Loop.EveryAsync(client, log, AtOnce, () => ++wrong switch
        {
            1 => throw new InvalidOperationException("no cat"),
            2 => throw new TaskCanceledException("too slow"),
            _ => Task.CompletedTask,
        }, stop.Token);
        if (!await SoonAsync(() => wrong > 3)) Fail($"loops: over after {wrong} passes, the first two gone wrong");
        // The real client's own state, not a stand-in the interface would answer with.
        var state = typeof(DiscordSocketClient).GetInterfaceMap(typeof(IDiscordClient));
        if (state.TargetMethods[Array.FindIndex(state.InterfaceMethods, m => m.Name == "get_ConnectionState")].DeclaringType != typeof(DiscordSocketClient))
            Fail("loops: IDiscordClient no longer says whether the client is connected");
        if (log.Lines is not ["Error A pass failed; the next one tries again. no cat", "Error A pass failed; the next one tries again. too slow"])
            Fail("loops: what went wrong logged as « " + string.Join(" | ", log.Lines) + " »");
        stop.Cancel();
    }

    // Told to stop, a loop ends there and then, waiting or in the middle of a pass, and that is no failure.
    private static async Task LoopStoppedAsync()
    {
        var log = new LogBook();
        using var stop = new CancellationTokenSource();
        var client = Fake.Of<IDiscordClient>(("get_ConnectionState", _ => ConnectionState.Connected));
        var busy = false;
        var loops = new[]
        {
            Loop.EveryAsync(client, log, Never, () => Task.CompletedTask, stop.Token),
            Loop.AtAsync(client, log, _ => [], () => Task.CompletedTask, stop.Token),
            Loop.EveryAsync(client, log, AtOnce, () => { busy = true; return Task.Delay(Never, stop.Token); }, stop.Token),
        };
        if (!await SoonAsync(() => busy)) Fail("loops: never passes");
        if (loops.Any(l => l.IsCompleted)) Fail("loops: one is over before she is told to stop");
        stop.Cancel();
        if (!await SoonAsync(() => loops.All(l => l.IsCompleted))) Fail("loops: one goes on once she is told to stop");
        if (loops.Any(l => l.IsFaulted)) Fail("loops: one ends in an error when she is told to stop");
        if (log.Lines.Count != 0) Fail("loops: stopping logged as a failure: " + log.Lines[0]);
    }

    // The day's moments: those already past are gone, one that comes during a pass too, and none comes twice.
    private static async Task AtMomentsAsync()
    {
        var log = new LogBook();
        using var stop = new CancellationTokenSource();
        var client = Fake.Of<IDiscordClient>(("get_ConnectionState", _ => ConnectionState.Connected));
        var start = DateTimeOffset.UtcNow;
        var moments = new[] { -60_000, 150, 250, 900 }.Select(ms => start.AddMilliseconds(ms)).ToList();
        var asked = new ConcurrentDictionary<int, bool>();
        var passes = new ConcurrentQueue<double>();
        _ = Loop.AtAsync(client, log, day =>
        {
            asked[day] = true;
            return day == AppTime.DayKey(start) ? moments : [];
        }, async () =>
        {
            passes.Enqueue((DateTimeOffset.UtcNow - start).TotalMilliseconds);
            if (passes.Count == 1) await Task.Delay(300);
            if (passes.Count == 2) throw new InvalidOperationException("no cat");
        }, stop.Token);
        await SoonAsync(() => passes.Count > 1);
        await Task.Delay(200);
        var at = passes.ToArray();
        if (at.Length != 2 || at[0] < 130 || at[1] < 880) Fail($"moments: passes at {string.Join(", ", at.Select(ms => $"{ms:0}"))} ms instead of 150 and 900");
        var days = new[] { AppTime.DayKey(start), AppTime.NextDay(AppTime.DayKey(start)) };
        if (!asked.Keys.OrderBy(d => d).SequenceEqual(days)) Fail($"moments: asked for {string.Join(", ", asked.Keys)} instead of today and tomorrow");
        if (log.Lines is not ["Error A pass failed; the next one tries again. no cat"]) Fail("moments: logged « " + string.Join(" | ", log.Lines) + " »");
        stop.Cancel();
    }

    private static async Task OneByOneAsync()
    {
        var log = new LogBook();
        var fed = new List<int>();
        await Loop.EachAsync(log, new[] { 1, 2, 3 }, cat => $"feed cat {cat}", async cat =>
        {
            await Task.Yield();
            if (cat == 2) throw new InvalidOperationException("no fish");
            fed.Add(cat);
        });
        if (!fed.SequenceEqual(new[] { 1, 3 })) Fail($"one by one: fed {string.Join(", ", fed)} instead of 1 and 3");
        await Loop.TryAsync(log, "feed the dog", () => throw new InvalidOperationException("no dog"));
        await Loop.TryAsync(log, "feed the bird", () => Task.CompletedTask);
        if (log.Lines is not ["Error Failed to feed cat 2. no fish", "Error Failed to feed the dog. no dog"])
            Fail("one by one: logged « " + string.Join(" | ", log.Lines) + " »");

        // What is due is read in one scope and each done in its own, gone before the next one's.
        await using var services = new ServiceCollection().AddScoped<Basket>().BuildServiceProvider();
        var (reader, baskets) = (new List<Basket>(), new List<(int Cat, Basket Basket)>());
        var due = await Loop.SweepAsync(services, log, s =>
        {
            reader.Add(s.GetRequiredService<Basket>());
            return Task.FromResult(new List<int> { 4, 5, 6 });
        }, cat => $"wash cat {cat}", async (s, cat) =>
        {
            if (reader.Concat(baskets.Select(b => b.Basket)).Any(b => !b.Gone)) Fail($"one by one: cat {cat} finds another's basket still out");
            baskets.Add((cat, s.GetRequiredService<Basket>()));
            await Task.Yield();
            if (cat == 5) throw new InvalidOperationException("it scratches");
        });
        if (due != 3 || !baskets.Select(b => b.Cat).SequenceEqual(new[] { 4, 5, 6 })) Fail($"one by one: {due} due, {baskets.Count} done instead of 3");
        if (baskets.Select(b => b.Basket).Concat(reader).Distinct().Count() != 4 || baskets.Any(b => !b.Basket.Gone)) Fail("one by one: a basket is shared, or left out");
        if (log.Lines.Count != 3 || log.Lines[2] != "Error Failed to wash cat 5. it scratches") Fail("one by one: logged « " + string.Join(" | ", log.Lines) + " »");

        // Not knowing what is due isn't having nothing to do: the pass fails, and its loop says so.
        try
        {
            await Loop.SweepAsync<int>(services, log, _ => throw new InvalidOperationException("no list"), _ => "", (_, _) => Task.CompletedTask);
            Fail("one by one: a list that can't be read passes for an empty one");
        }
        catch (InvalidOperationException) { }
    }

    private sealed class Basket : IDisposable
    {
        public bool Gone { get; private set; }
        public void Dispose() => Gone = true;
    }

    // The message that went out, or null: closed DMs are an ordinary answer, and nothing ever throws.
    private static async Task DmAsync()
    {
        var log = new LogBook();
        object?[]? sent = null;
        var message = Fake.Of<IUserMessage>();
        IUser Someone(Func<object?[], object?> send) => Fake.Of<IUser>(
            ("CreateDMChannelAsync", _ => Task.FromResult(Fake.Of<IDMChannel>(("SendMessageAsync", send)))));
        Exception Refused(DiscordErrorCode code) => new Discord.Net.HttpException(System.Net.HttpStatusCode.Forbidden, null!, code);
        var people = new Dictionary<ulong, IUser>
        {
            [1] = Someone(a => { sent = a; return Task.FromResult(message); }),
            [2] = Someone(_ => Task.FromException<IUserMessage>(Refused(DiscordErrorCode.CannotSendMessageToUser))),
            [3] = Someone(_ => Task.FromException<IUserMessage>(new InvalidOperationException("no cat"))),
        };
        var client = Fake.Of<IDiscordClient>(("GetUserAsync", a => Task.FromResult(people.GetValueOrDefault((ulong)a[0]!))));

        var buttons = new ComponentBuilder().WithButton("Oui", "x").Build();
        var embed = new EmbedBuilder().WithTitle("t").Build();
        if (await BotChat.DmAsync(client, 1, "Coucou" + Sticker.Bored, log, "hello", buttons, embed) != message) Fail("dm: one that went out isn't told");
        if (sent is null || !sent.Contains("Coucou") || !sent.Contains(buttons) || !sent.Contains(embed)) Fail("dm: went out without its line, its buttons or its embed");
        if (sent?.OfType<AllowedMentions>().SingleOrDefault() is not { } pings || pings.AllowedTypes is not (null or AllowedMentionTypes.None)) Fail("dm: may ping");
        if (log.Lines.Count != 0) Fail("dm: complains of one that went well: " + log.Lines[0]);

        foreach (var user in new ulong[] { 2, 3, 4 })
            if (await BotChat.DmAsync(client, user, "Coucou", log, "hello") is not null) Fail($"dm: told as sent to {user}");
        if (log.Lines.Count != 3 || !log.Lines[0].StartsWith("Information User 2 takes no DMs") || !log.Lines[1].StartsWith("Warning Failed to send hello to user 3. no cat")
            || !log.Lines[2].StartsWith("Information User 4 ")) Fail("dm: logged « " + string.Join(" | ", log.Lines) + " »");
    }

    // It waits when there is something to wait for, never holds its caller, and a failure ends in the log.
    private static async Task LeftRunningAsync()
    {
        var log = new LogBook();
        var (soon, now) = (new TaskCompletionSource<TimeSpan>(), new TaskCompletionSource());
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Background.Run(log, "ring", () => { soon.SetResult(clock.Elapsed); return Task.CompletedTask; }, TimeSpan.FromMilliseconds(200));
        Background.Run(log, "ring now", () => { now.SetResult(); return Task.CompletedTask; }, TimeSpan.FromHours(-1));
        if (await Task.WhenAny(now.Task, Task.Delay(5000)) != now.Task) Fail("background: a time already past is waited for");
        if (await Task.WhenAny(soon.Task, Task.Delay(5000)) != soon.Task) Fail("background: never rang");
        else if (await soon.Task < TimeSpan.FromMilliseconds(150)) Fail($"background: rang after {(await soon.Task).TotalMilliseconds:0} ms instead of 200");
        if (log.Lines.Count != 0) Fail("background: complains of work that went well: " + log.Lines[0]);

        Background.Run(log, "feed the cat", () => throw new InvalidOperationException("no cat"));
        for (var i = 0; i < 100 && log.Lines.Count == 0; i++) await Task.Delay(20);
        if (log.Lines is not ["Warning Failed to feed the cat. no cat"]) Fail("background: a failure logged as « " + string.Join(" | ", log.Lines) + " »");
    }

    // « ;pl » draws a card, and on the Pi that can outlast the 3 seconds a click has: whoever heard the message moves on
    // at once, a repeat is dropped, and each is counted once it has answered, well or not.
    private static async Task ShortcutAsideAsync()
    {
        await using var nothing = new ServiceCollection().BuildServiceProvider();
        var counter = new ActivityCounter();
        var shortcuts = new PlynlingShortcutService(nothing, Microsoft.Extensions.Logging.Abstractions.NullLogger<PlynlingShortcutService>.Instance, counter);
        var at = new DateTimeOffset(2026, 11, 2, 20, 0, 0, TimeSpan.Zero);
        var drawn = new TaskCompletionSource();
        var ran = 0;
        Task Draw() { Interlocked.Increment(ref ran); return drawn.Task; }
        var heard = Task.Run(() =>
        {
            shortcuts.Start(1, 7, ShortcutKind.View, at, Draw);
            shortcuts.Start(1, 7, ShortcutKind.View, at, Draw);
            shortcuts.Start(1, 8, ShortcutKind.Work, at, () => throw new InvalidOperationException("no cat"));
        });
        if (await Task.WhenAny(heard, Task.Delay(2000)) != heard) Fail("shortcut: whoever heard it waits for the card");
        drawn.SetResult();
        await heard;

        var counted = new Dictionary<CommandKey, CommandTally>();
        for (var i = 0; i < 100 && counted.Count < 2; i++)
        {
            foreach (var (key, tally) in counter.Drain().Commands) counted.Add(key, tally);
            await Task.Delay(20);
        }
        if (ran != 1) Fail($"shortcut: held down, it runs {ran} times");
        if (counted.GetValueOrDefault(new CommandKey(1, 20261102, ";pl")) != new CommandTally(1, 0)) Fail("shortcut: a card shown isn't counted as one");
        if (counted.GetValueOrDefault(new CommandKey(1, 20261102, ";work")) != new CommandTally(1, 1)) Fail("shortcut: a failure isn't counted as one");
    }

    // The caller learns which emote is there, and that none is when Discord refuses.
    private static async Task ReactedAsync()
    {
        var log = new LogBook();
        IEmote? added = null;
        var message = Fake.Of<IUserMessage>(("AddReactionAsync", a => { added = (IEmote)a[0]!; return Task.CompletedTask; }));
        var emote = await BotChat.ReactAsync(message, "<:heart:123456789012345678>", log, "nod");
        if (emote is not Emote { Id: 123456789012345678 } || !emote.Equals(added)) Fail($"react: added « {added} », told « {emote} »");
        if (log.Lines.Count != 0) Fail("react: complains of a reaction that went well: " + log.Lines[0]);

        var refuses = Fake.Of<IUserMessage>(("AddReactionAsync", _ => Task.FromException(new InvalidOperationException("no right"))),
            ("get_Channel", _ => Fake.Of<IMessageChannel>(("get_Id", _ => 42ul))));
        if (await BotChat.ReactAsync(refuses, "👍", log, "nod") is not null) Fail("react: told an emote is there when it was refused");
        if (log.Lines is not ["Warning Failed to add the nod in channel 42. no right"]) Fail("react: a refusal logged as « " + string.Join(" | ", log.Lines) + " »");
    }

    // The three ways she thinks better of it, side by side: each stands a few seconds, then goes the way it should.
    private static async Task TakenBackAsync()
    {
        var log = new LogBook();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var seen = new ConcurrentDictionary<string, TimeSpan>();
        Task Saw(string what) { seen[what] = clock.Elapsed; return Task.CompletedTask; }

        IUserMessage Sent(string text) => Fake.Of<IUserMessage>(
            ("DeleteAsync", _ => Saw($"{text} deleted")),
            ("ModifyAsync", a =>
            {
                var edit = new MessageProperties();
                ((Action<MessageProperties>)a[0]!)(edit);
                return Saw($"{text} edited into {edit.Content.GetValueOrDefault()}");
            }));
        var channel = Fake.Of<IMessageChannel>(("SendMessageAsync", a =>
        {
            Saw($"{a[0]} said");
            return Task.FromResult(Sent((string)a[0]!));
        }));
        var her = Fake.Of<IUser>(("get_Id", _ => 7ul));
        var message = Fake.Of<IUserMessage>(("get_Channel", _ => channel),
            ("RemoveReactionAsync", a => Saw($"{a[0]} of {(a[1] as IUser)?.Id} taken back")));

        SecondThoughts.TakeBack(message, new Emoji("👍"), her, log);
        var said = await Task.WhenAll(SecondThoughts.SayThenDeleteAsync(message, "miss you", log, "line"),
            SecondThoughts.SayThenDenyAsync(message, "I love it", "I hate it", log, "slip"));
        if (said is not [true, true]) Fail("second thoughts: a line that went out reads as not sent");
        if (seen.Keys.FirstOrDefault(k => k.Contains("deleted") || k.Contains("edited")) is { } early) Fail($"second thoughts: « {early} » at once");

        foreach (var (what, after, least, most) in new[]
                 {
                     ("👍 of 7 taken back", "", 2000, 4000), ("miss you deleted", "miss you said", 4000, 6000),
                     ("I love it edited into I hate it", "I love it said", 3500, 5000),
                 })
        {
            while (!seen.ContainsKey(what) && clock.Elapsed < TimeSpan.FromSeconds(10)) await Task.Delay(50);
            if (!seen.TryGetValue(what, out var at)) { Fail($"second thoughts: « {what} » never happened"); continue; }
            var stood = (at - seen.GetValueOrDefault(after)).TotalMilliseconds;
            if (stood < least - 50 || stood > most + 1000) Fail($"second thoughts: « {what} » after {stood:0} ms instead of {least} to {most}");
        }
        if (log.Lines.Count != 0) Fail("second thoughts: " + log.Lines[0]);

        var draws = Enumerable.Range(0, 200).Select(_ => Background.Within((20, 40)).TotalMilliseconds).ToList();
        if (draws.Min() < 20 || draws.Max() >= 40 || draws.Distinct().Count() < 5) Fail($"background: a wait of 20 to 40 ms drew {draws.Min()} to {draws.Max()}");

        // Refused: nothing to delete, and she knows.
        var closed = Fake.Of<IUserMessage>(("get_Channel", _ => Fake.Of<IMessageChannel>(("get_Id", _ => 42ul),
            ("SendMessageAsync", _ => Task.FromException<IUserMessage>(new InvalidOperationException("no right"))))));
        if (await SecondThoughts.SayThenDeleteAsync(closed, "miss you", log, "line")) Fail("second thoughts: a line refused reads as sent");
    }

    // An hour is written the same whatever language the machine is set to: Finnish has « 21.05 ».
    private static async Task HoursAnywhereAsync()
    {
        var was = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fi-FI");
        try
        {
            var at = AppTime.AtWallClock(new DateTime(2027, 3, 5, 21, 5, 0));
            using var db = new TestDb();
            using var c = db.New();
            var store = new PersonalReminderStore(c);
            await store.AddAsync(1, 2, 3, "sortir les poubelles", at);
            var reminder = (await RemindCards.BuildListAsync(store, 3)).Buttons.Components.OfType<ActionRowComponent>()
                .SelectMany(r => r.Components).OfType<SelectMenuComponent>().Single().Options.Single().Description;
            var unanswered = (string)asm.GetType("ProjectSYNCS.Commands.AnswerStatsCards")!.GetMethod("BuildExamples")!
                .Invoke(null, [new[] { new UnansweredMessage(at, "reply", "comeback", "message") }, 30])!;
            foreach (var (where, text) in new[]
            {
                ("the session picker", SessionTime.Preview(at)), ("the reminders menu", reminder), ("the unanswered messages", unanswered),
            })
                if (!text.Contains("21:05")) Fail($"hours: {where} reads « {text} » on a machine set to Finnish");
        }
        finally { CultureInfo.CurrentCulture = was; }
    }

    // What she remembers is the template: filled in differently each time, the same line would come back at once.
    private static void PickedThenFilledIn()
    {
        var picker = new ResponsePicker();
        string[] pool = ["{0} gagne.", "Bravo {0}."];
        var last = "";
        for (var i = 0; i < 20; i++)
        {
            var line = picker.Format(pool, i);
            var template = line.Replace(i.ToString(), "{0}");
            if (!pool.Contains(template) || template == last) { Fail($"picker: « {line} » after « {last} »"); return; }
            last = template;
        }
    }

    private sealed class LogBook : ILogger
    {
        private readonly List<string> _lines = new();

        public List<string> Lines { get { lock (_lines) return _lines.ToList(); } }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => true;

        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState, Exception?, string> say)
        {
            lock (_lines) _lines.Add($"{level} {say(state, error)} {error?.Message}");
        }
    }
}
