using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /teams: splits a voice channel into teams. Stateless — the « Remélanger » button carries the
// channel, the count and the mode, and re-reads who is in voice on every click
// (TeamsComponentHandler), so a restart breaks nothing.
[CommandContextType(InteractionContextType.Guild)]
public class TeamsModule : SyncsModuleBase
{
    private readonly XpService _xp;
    private readonly ResponsePicker _picker;

    public TeamsModule(XpService xp, ResponsePicker picker)
    {
        _xp = xp;
        _picker = picker;
    }

    [SlashCommand("teams", "Répartir les gens d'un salon vocal en équipes")]
    public async Task TeamsAsync(
        [Summary("teams", "Combien d'équipes (2 par défaut)")]
        [MinValue(TeamDraw.MinTeams)] [MaxValue(TeamDraw.MaxTeams)] int teams = TeamDraw.MinTeams,
        [Summary("channel", "Le salon vocal à répartir (par défaut, le tien)")]
        [ChannelTypes(ChannelType.Voice, ChannelType.Stage)] IGuildChannel? channel = null,
        [Summary("mode", "Au hasard, ou équilibré selon les niveaux")]
        [Choice("Au hasard", (int)TeamMode.Random)]
        [Choice("Équilibré (niveaux)", (int)TeamMode.Balanced)] int mode = (int)TeamMode.Random)
    {
        var voice = channel as SocketVoiceChannel ?? (Context.User as SocketGuildUser)?.VoiceChannel;
        if (voice is null)
        {
            await RespondAsync("Tu n'es dans aucun salon vocal. Rejoins-en un, ou choisis le salon (option `channel`).", ephemeral: true);
            return;
        }

        var (card, refusal) = await TeamCards.DrawAsync(voice, teams, (TeamMode)mode, _xp, _picker);
        await (refusal is null ? SendCardAsync(card) : RespondAsync(refusal, ephemeral: true));
    }
}
