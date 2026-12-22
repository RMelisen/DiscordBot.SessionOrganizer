using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;
using Poll = ProjectSYNCS.Models.Poll;
using PollKind = ProjectSYNCS.Models.PollKind;

namespace ProjectSYNCS.Commands;

/// <summary>
/// What /when and /vote do the same way once a poll is ready: its card published here, the open ones
/// listed, one deleted. How a poll is put together (slots, options) is each module's own, and so are the
/// slash attributes: Discord.Net reads them on the module's methods.
/// </summary>
public abstract class PollModuleBase : SyncsModuleBase
{
    private readonly PollKind _kind;
    private readonly PostedCards _cards;

    protected PollModuleBase(PollKind kind, PollService polls, PostedCards cards)
    {
        _kind = kind;
        Polls = polls;
        _cards = cards;
    }

    protected PollService Polls { get; }

    /// <summary>
    /// Turns a finished draft into a poll, its card posted here. Null when it couldn't be: the reason has
    /// been said, privately, and the draft is back in its box. Call it after a defer.
    /// </summary>
    protected async Task<Poll?> PublishAsync<TDraft>(DraftBox<TDraft> drafts, TDraft draft, Func<Task<Poll>> create)
    {
        Poll? published = null;
        try
        {
            var poll = await create();
            if (await _cards.PublishAsync(Context.Guild, Context.Channel, poll) is { } refusal)
                await FollowupAsync(refusal, ephemeral: true);
            else
                published = poll;
            return published;
        }
        finally
        {
            if (published is null) drafts.Set(Context.User.Id, draft);
        }
    }

    /// <summary>
    /// « Terminer » at the end of a wizard: the draft goes out as its card, and the wizard closes. Claimed first, so
    /// of two clicks one publishes; not <paramref name="ready"/>, it goes back in its box and
    /// <paramref name="missing"/> says what it lacks.
    /// </summary>
    protected async Task FinishAsync<TDraft>(DraftBox<TDraft> drafts, Func<TDraft, bool> ready, string missing,
        Func<TDraft, Task<Poll?>> publish) where TDraft : class
    {
        if (!drafts.TryTake(Context.User.Id, out var draft) || !ready(draft))
        {
            if (draft is not null) drafts.Set(Context.User.Id, draft);
            await RespondAsync(missing, ephemeral: true);
            return;
        }

        // Two writes and a send before the wizard can close: defer first.
        await DeferAsync();
        if (await publish(draft) is not null) await DeleteOriginalResponseAsync();
    }

    /// <summary>« Vote **#12** publié, 3 options, fin dans 2 jours. »</summary>
    protected static string Published(Poll poll) =>
        $"{FrenchText.Capitalise(PollRules.Noun(poll.Kind))} **#{poll.Id}** publié, {PollRules.OptionCount(poll)}, "
        + $"fin <t:{poll.ClosesAt.ToUnixTimeSeconds()}:R>.";

    /// <summary>« Se termine 2 jours après la publication · plusieurs choix · noms visibles »</summary>
    protected static string SettingsLine(PollSettings settings)
    {
        var hours = (int)settings.Lifetime.TotalHours;
        var ends = hours % 24 == 0 ? FrenchText.Days(hours / 24) : $"{hours} h";
        return $"Se termine {ends} après la publication · "
            + (settings.SingleChoice ? "un seul choix" : "plusieurs choix") + " · "
            + (settings.Anonymous ? "anonyme" : "noms visibles");
    }

    protected async Task ListOpenAsync()
    {
        await DeferAsync(ephemeral: true);

        var noun = PollRules.Noun(_kind);
        var polls = await Polls.GetActivePollsAsync(Context.Guild.Id, _kind);
        if (polls.Count == 0)
        {
            await FollowupAsync($"Aucun {noun} actif pour le moment.", ephemeral: true);
            return;
        }

        var mark = _kind == PollKind.Text ? "🗳️" : "📊";
        var lines = polls.Take(RepublishMenu.MaxCards).Select(p =>
            $"**#{p.Id}** {mark} {Format.Sanitize(p.Title)} — {PollRules.OptionCount(p)} — "
            + $"{FrenchText.Count(PollRules.VoterCount(p), "votant", "votants")} — fin <t:{p.ClosesAt.ToUnixTimeSeconds()}:R>");
        var embed = new EmbedBuilder()
            .WithTitle($"{FrenchText.Capitalise(noun)}s actifs ({polls.Count})")
            .WithDescription(string.Join('\n', lines))
            .WithColor(Color.Purple)
            .Build();
        await FollowupAsync(embed: embed, ephemeral: true,
            components: RepublishMenu.Build(CardKind.Poll, $"un {noun}", polls.Select(p => (p.Id, p.Title))));
    }

    protected async Task DeletePollAsync(int pollId)
    {
        await DeferAsync(ephemeral: true);

        var noun = PollRules.Noun(_kind);
        var poll = await Polls.GetPollWithVotesAsync(pollId);
        if (poll is null || poll.GuildId != Context.Guild.Id || poll.Kind != _kind)
        {
            await FollowupAsync($"{FrenchText.Capitalise(noun)} introuvable.", ephemeral: true);
            return;
        }
        if (!SessionPermissions.CanManage(Context.User, poll))
        {
            await FollowupAsync($"Seul l'organisateur ou un administrateur peut supprimer ce {noun}.", ephemeral: true);
            return;
        }

        await _cards.RemoveAsync(Context.Guild, poll);
        await FollowupAsync($"{FrenchText.Capitalise(noun)} **#{pollId}** supprimé.", ephemeral: true);
    }
}
