using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>The emotes used most. It opens on the last 30 days: all-time barely moves once a server has been running a while.</summary>
[CommandContextType(InteractionContextType.Guild)]
public class EmoteStatsModule(EmoteStatsService stats) : RankingModule("emotestats", StatsPeriod.Month)
{
    [SlashCommand("emotestats", "Classement des emotes les plus utilisées du serveur")]
    public async Task EmoteStatsAsync()
    {
        await DeferAsync();
        await PostAsync();
    }

    [ComponentInteraction("emotestats:view:*:*", ignoreGroupNames: true)]
    public Task OnPageAsync(string periodStr, string pageStr) => ShowAsync(periodStr, pageStr);

    [ComponentInteraction("emotestats:win:*:*", ignoreGroupNames: true)]
    public Task OnPeriodAsync(string periodStr, string pageStr) => ShowAsync(periodStr, pageStr);

    protected override async Task<Ranking> LoadAsync(StatsPeriod period)
    {
        var ranking = await stats.GetRankingAsync(Context.Guild.Id, period);
        return new Ranking("Emotes les plus utilisées", Color.Gold,
            ranking.Select(t => $"{t.Markup} — **{t.Total}** ({t.Written} écrites, {t.Reacted} réactions)").ToList(),
            // The windows only see what was recorded since daily buckets exist: empty is normal at first.
            period == StatsPeriod.AllTime
                ? "Aucune emote comptabilisée pour le moment. (˶ᵔ ᵕ ᵔ˶)"
                : "Rien sur cette période. Utilisez des emotes, bande de fainéants ദ്ദി◝ ⩊ ◜.ᐟ",
            FrenchText.Count(ranking.Count, "emote", "emotes"));
    }
}
