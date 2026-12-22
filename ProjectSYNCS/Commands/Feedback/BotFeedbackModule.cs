using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>
/// The « good bot » board. It opens on all-time, unlike /emotestats: verdicts are far rarer than emotes, so
/// a rolling window is often empty, and the tally reads as a hall of fame rather than as recent activity.
/// </summary>
[CommandContextType(InteractionContextType.Guild)]
public class BotFeedbackModule(BotFeedbackService feedback) : RankingModule("goodbot", StatsPeriod.AllTime)
{
    [SlashCommand("goodbot", "Qui dit du bien (ou du mal) de SYNCS")]
    public async Task GoodBotAsync()
    {
        await DeferAsync();

        // "Nobody ever has" is a different answer from "nobody did this week", and
        // only the first one deserves the sulking. The second gets the board, so the
        // filters are there to go looking elsewhere.
        if (!await feedback.HasAnyAsync(Context.Guild.Id))
        {
            await FollowupAsync("Personne ne m'a encore dit *good bot*. Je ne suis pas vexée. Pas du tout. (ᵕ • ᴗ •)");
            return;
        }
        await PostAsync();
    }

    [ComponentInteraction("goodbot:view:*:*", ignoreGroupNames: true)]
    public Task OnPageAsync(string periodStr, string pageStr) => ShowAsync(periodStr, pageStr);

    [ComponentInteraction("goodbot:win:*:*", ignoreGroupNames: true)]
    public Task OnPeriodAsync(string periodStr, string pageStr) => ShowAsync(periodStr, pageStr);

    protected override async Task<Ranking> LoadAsync(StatsPeriod period)
    {
        var ranking = await feedback.GetRankingAsync(Context.Guild.Id, period);
        return new Ranking("Good bot / bad bot", Color.Teal,
            ranking.Select(f => $"<@{f.UserId}> — 👍 **{f.Good}** · 👎 **{f.Bad}**").ToList(),
            // The windows only see what was recorded since daily buckets exist: empty is normal at first.
            period == StatsPeriod.AllTime
                ? "Personne ne m'a encore rien dit. Je ne suis pas vexée. Pas du tout. (ᵕ • ᴗ •)"
                : "Personne n'a rien dit sur cette période. Le silence, ça aussi c'est un avis. (˶ᵕ ᵕ˶)",
            $"{ranking.Sum(f => f.Good)} good bot, {ranking.Sum(f => f.Bad)} bad bot sur la période");
    }
}
