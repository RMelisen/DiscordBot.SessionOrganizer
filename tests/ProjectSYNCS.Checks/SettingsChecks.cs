using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;
using static Check;

// 90. What staff set with /config (GuildConfigService): each write lands once, is read back at once in spite of the
// cache, and stays on its own server.
public static class SettingsChecks
{
    private const ulong G = 1, Elsewhere = 2;

    public static async Task Run()
    {
        using var db = new TestDb();
        var settings = new GuildConfigService(db.Services, NullLogger<GuildConfigService>.Instance);
        void Expect(bool ok, string what) { if (!ok) Fail("settings: " + what); }

        // Read first, so everything after has a cached answer to get past.
        Expect((await settings.GetAsync(G)).MainChannelId == 0, "a new server has a main channel");
        await settings.SetChannelAsync(G, ChannelSlot.Main, 10);
        foreach (var slot in Enum.GetValues<ChannelSlot>()) await settings.SetChannelAsync(G, slot, 20 + (ulong)slot);
        var read = await settings.GetAsync(G);
        Expect(Channels(read) == "20 21 22 23 24 25 26", $"her channels are {Channels(read)} instead of 20 to 26, in the slots' order");

        // The default is stored as « none chosen », so a later change of default follows; one without any is cleared.
        await settings.SetChannelAsync(G, ChannelSlot.Game, PlynlingAnnouncer.DefaultGameChannelId);
        await settings.SetChannelAsync(G, ChannelSlot.Bots, BotsChannel.DefaultId);
        await settings.SetChannelAsync(G, ChannelSlot.Main, MorningGreetingService.DefaultChannelId);
        await settings.SetChannelAsync(G, ChannelSlot.Quiz, 0);
        read = await settings.GetAsync(G);
        Expect(Channels(read) == "0 0 22 0 24 25 0", $"her channels are {Channels(read)} instead of 0 0 22 0 24 25 0 (three defaults, the quiz off)");

        await settings.SetFeatureAsync(G, "quiz", true);
        await settings.SetFeatureAsync(G, "quiz", false);
        await settings.SetLevelRoleAsync(G, 5, 100);
        await settings.SetLevelRoleAsync(G, 10, 200);
        await settings.SetLevelRoleAsync(G, 5, 101);
        read = await settings.GetAsync(G);
        Expect(read.Features.Count == 1 && read.Features["quiz"] == false, "a feature switched on then off");
        Expect(string.Join(" ", read.LevelRoles.Select(r => $"{r.Level}:{r.RoleId}").Order()) == "10:200 5:101", "a tier given twice keeps its last role");
        Expect(await settings.RemoveLevelRoleAsync(G, 5) && !await settings.RemoveLevelRoleAsync(G, 5), "a tier removed is removed once");

        foreach (var (what, add, remove, held) in new (string, Func<Task<bool>>, Func<Task<bool>>, Func<GuildConfig, IReadOnlySet<ulong>>)[]
                 {
                     ("an excluded channel", () => settings.AddExcludedChannelAsync(G, 7), () => settings.RemoveExcludedChannelAsync(G, 7), c => c.ExcludedChannels),
                     ("an idle channel", () => settings.AddIdleChannelAsync(G, 7), () => settings.RemoveIdleChannelAsync(G, 7), c => c.IdleChannels),
                     ("a shame voter", () => settings.AddShameVoterAsync(G, 7), () => settings.RemoveShameVoterAsync(G, 7), c => c.ShameVoters),
                 })
        {
            Expect(!await remove(), $"{what} nobody added is removed");
            Expect(await add() && !await add(), $"{what} is added once");
            Expect(held(await settings.GetAsync(G)).SetEquals([7ul]), $"{what} added isn't read back");
            Expect(await remove() && held(await settings.GetAsync(G)).Count == 0, $"{what} removed is still there");
        }

        var other = await settings.GetAsync(Elsewhere);
        Expect(other.MainChannelId == 0 && other.Features.Count == 0 && other.LevelRoles.Count == 0, "one server's settings show on another");
        await using var c = db.New();
        Expect(await c.GuildSettings.CountAsync() == 1, "two settings rows for one server");
    }

    private static string Channels(GuildConfig c) => string.Join(' ', c.GameChannelId, c.BotsChannelId, c.LevelUpChannelId, c.QuizChannelId,
        c.ConfessChannelId, c.FreeGamesChannelId, c.MainChannelId);
}
