using Discord;
using Discord.WebSocket;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>A draw of teams, for /teams, its « Remélanger » button and the ask in chat.</summary>
public static class TeamCards
{
    /// <summary>
    /// Who is in voice now, split, on a card. A refusal instead when there aren't enough people.
    /// </summary>
    public static async Task<((Embed Embed, MessageComponent Buttons) Card, string? Refusal)> DrawAsync(
        SocketVoiceChannel voice, int teams, TeamMode mode, XpService xp, ResponsePicker picker)
    {
        // Humans only: other bots, and her own seat in voice, don't play.
        var people = voice.ConnectedUsers.Where(u => !u.IsBot).ToList();
        if (people.Count < teams)
            return (default, $"Il faut au moins {teams} personnes dans <#{voice.Id}> pour faire {teams} équipes. " +
                             $"Là, il y en a {people.Count}.");

        var levels = mode == TeamMode.Balanced
            ? await xp.GetLevelsAsync(voice.Guild.Id, people.Select(p => p.Id).ToList())
            : new Dictionary<ulong, int>();
        var split = TeamDraw.Split(people, teams, mode, p => levels.GetValueOrDefault(p.Id), Random.Shared);

        var embed = new EmbedBuilder()
            .WithTitle($"Équipes — {voice.Name}")
            .WithDescription(picker.Pick(BotResponses.TeamsDrawLines))
            .WithColor(Color.Teal);
        foreach (var team in split)
        {
            var name = picker.Pick(BotResponses.TeamNames);
            var members = string.Join("\n", team.Select(p => mode == TeamMode.Balanced
                ? $"<@{p.Id}> · niv. {levels.GetValueOrDefault(p.Id)}"
                : $"<@{p.Id}>"));
            var total = mode == TeamMode.Balanced ? $" · {team.Sum(p => levels.GetValueOrDefault(p.Id))} niv." : "";
            embed.AddField($"{name}{total}", members, inline: true);
        }
        embed.WithFooter(mode == TeamMode.Balanced ? "Équilibré selon les niveaux" : "Au hasard");

        var buttons = new ComponentBuilder()
            .WithButton("Remélanger", $"teams:roll:{voice.Id}:{teams}:{(int)mode}", ButtonStyle.Secondary, new Emoji("🔀"))
            .Build();
        return ((embed.Build(), buttons), null);
    }
}
