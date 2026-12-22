using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Interactions.Autocomplete;
using ProjectSYNCS.Interactions.Modals;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;
using System.Text;
using Poll = ProjectSYNCS.Models.Poll;

namespace ProjectSYNCS.Commands;

[Group("vote", "Votes à choix multiples (jeux, films, etc.)")]
// Guild-only: this module reads Context.Guild, which is null in a DM, and
// config.yaml ships register_globally: true (a global command is DM-enabled by
// default). Without this it is reachable somewhere it can only throw.
[CommandContextType(InteractionContextType.Guild)]
public class VoteModule : PollModuleBase
{
    private readonly ChatOffers _offers;

    // Options being assembled before publishing, keyed by user (same approach as
    // the date-based PollModule wizard). Thirty minutes untouched and it's gone.
    private static readonly DraftBox<VoteDraft> _drafts = new(TimeSpan.FromMinutes(30));

    private sealed class VoteDraft
    {
        public string Title { get; set; } = string.Empty;
        public List<string> Options { get; } = new();
        public PollSettings Settings { get; init; } = PollSettings.Default;
    }

    public VoteModule(PollService polls, PostedCards cards, ChatOffers offers) : base(PollKind.Text, polls, cards)
    {
        _offers = offers;
    }

    // ---- Entry: the slash command owns the wizard message ----------------
    // The wizard message is created here (by the slash command) and only ever
    // *updated* afterwards. Creating it from a modal response instead caused the
    // first option-add update to be dropped.

    [NoPremiumPrank]
    [SlashCommand("create", "Proposer plusieurs options (texte) et laisser voter")]
    public async Task VoteCreateAsync(
        [Summary("title", "Le titre du vote"), MaxLength(InputCaps.Title)] string title = "",
        [Summary("options", "Les options, séparées par des virgules : « Valorant, Lethal Company, Among Us »"),
         MaxLength(InputCaps.VoteOptions)] string options = "",
        [Summary("ends", "Quand le vote se termine (2 jours si rien)"),
         Choice("dans 1 h", 1), Choice("dans 3 h", 3), Choice("dans 6 h", 6), Choice("dans 12 h", 12),
         Choice("dans 1 jour", 24), Choice("dans 2 jours", 48), Choice("dans 3 jours", 72), Choice("dans 1 semaine", 168)] int ends = 48,
        [Summary("single", "Une seule option par personne")] bool single = false,
        [Summary("anonymous", "Montrer les comptes, jamais les noms")] bool anonymous = false)
    {
        var settings = new PollSettings(TimeSpan.FromHours(ends), single, anonymous);

        // Options typed on the command: published at once, after a title-only modal if none was given.
        if (options.Trim().Length > 0)
        {
            var parsed = PollRules.ParseInlineOptions(options);
            if (parsed.Count < 2)
            {
                await RespondAsync("Il faut au moins deux options, séparées par des virgules : "
                    + "« Valorant, Lethal Company, Among Us ».", ephemeral: true);
                return;
            }

            var typed = new VoteDraft { Title = title.Trim(), Settings = settings };
            typed.Options.AddRange(parsed);
            if (typed.Title.Length > 0)
            {
                await PublishTypedAsync(typed);
                return;
            }
            _drafts.Set(Context.User.Id, typed);
            await RespondWithModalAsync<VoteTitleModal>("vote:titled");
            return;
        }

        _drafts.Set(Context.User.Id, new VoteDraft { Title = title.Trim(), Settings = settings });
        await OpenWizardAsync();
    }

    // Everything came typed with the command: it goes out at once, and a private line says so.
    private async Task PublishTypedAsync(VoteDraft draft)
    {
        await DeferAsync(ephemeral: true);
        if (await PublishAsync(draft) is { } vote) await FollowupAsync(Published(vote), ephemeral: true);
    }

    private Task<Poll?> PublishAsync(VoteDraft draft) => PublishAsync(_drafts, draft, () =>
        Polls.CreateTextPollAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id, draft.Title, draft.Options, draft.Settings));

    private Task OpenWizardAsync() => RespondAsync(
        "**Nouveau vote**\nClique sur **Définir le vote** : un titre, puis les options, une par ligne.",
        components: new ComponentBuilder()
            .WithButton("Définir le vote", "vote:begin", ButtonStyle.Primary, new Emoji("📝"))
            .Build(),
        ephemeral: true);

    private Task ShowDraftAsync(VoteDraft draft) => RewriteAsync(BuildDraftSummary(draft), buttons: BuildReviewStep(draft));

    [ComponentInteraction("vote:begin", ignoreGroupNames: true)]
    public async Task OnBeginAsync()
    {
        _drafts.TryGet(Context.User.Id, out var draft);
        await RespondWithModalAsync(StartModal(draft?.Title, draft?.Options));
    }

    // VoteStartModal built by hand, so a title given on the command (or options read from a chat
    // request) are already filled in. Its ids, labels and caps must stay in step with the DTO (root
    // CLAUDE.md, modals).
    private static Modal StartModal(string? title, IReadOnlyList<string>? options = null)
    {
        var lines = options is { Count: > 0 } ? string.Join('\n', options) : null;
        if (lines is { Length: > InputCaps.VoteOptions }) lines = lines[..InputCaps.VoteOptions];
        return new ModalBuilder()
            .WithTitle("Nouveau vote")
            .WithCustomId("vote:start")
            .AddTextInput("Titre du vote", "title", placeholder: "ex. Quel jeu ce soir ?",
                maxLength: InputCaps.Title, value: string.IsNullOrEmpty(title) ? null : title)
            .AddTextInput("Options, une par ligne (2 à 10)", "options", TextInputStyle.Paragraph,
                placeholder: "Among Us\nGartic Phone\nLethal Company", maxLength: InputCaps.VoteOptions, value: lines)
            .Build();
    }

    // « Préparer le vote », under her answer to a chat request (ChatterService, ChatOffers): the vote's
    // wizard, as a new private message, with what she read from the message. Her answer is public, so
    // the wizard never starts on it: the modal opens from the private message (« Définir le vote »).
    // With a title and two options or more, it goes straight to the review step.
    [ComponentInteraction("chatreq:vote:*", ignoreGroupNames: true)]
    public async Task OnChatVoteAsync(string idText)
    {
        if (_offers.Open(idText, Context.User.Id, "`/vote create`", out var offer) is { } refusal)
        {
            await RespondAsync(refusal, ephemeral: true);
            return;
        }

        var draft = new VoteDraft { Title = offer.Title };
        draft.Options.AddRange(offer.Options);
        _drafts.Set(Context.User.Id, draft);
        if (draft.Title.Length > 0 && draft.Options.Count >= 2)
        {
            await RespondAsync(BuildDraftSummary(draft), components: BuildReviewStep(draft), ephemeral: true,
                allowedMentions: AllowedMentions.None);
            return;
        }
        await OpenWizardAsync();
    }

    // `/vote create options:…` without a title: the options wait in the draft for this one.
    [ModalInteraction("vote:titled", ignoreGroupNames: true)]
    public async Task OnVoteTitledAsync(VoteTitleModal modal)
    {
        if (!_drafts.TryTake(Context.User.Id, out var draft) || draft.Options.Count < 2)
        {
            await RespondAsync("Ce vote a expiré. Relance `/vote create`.", ephemeral: true);
            return;
        }
        draft.Title = modal.PollTitle.Trim();
        await PublishTypedAsync(draft);
    }

    [ModalInteraction("vote:start", ignoreGroupNames: true)]
    public async Task OnVoteStartAsync(VoteStartModal modal)
    {
        if (!_drafts.TryGet(Context.User.Id, out var draft))
            draft = new VoteDraft();
        draft.Title = modal.PollTitle.Trim();
        draft.Options.Clear();
        draft.Options.AddRange(PollRules.ParseOptions(modal.Options));
        _drafts.Set(Context.User.Id, draft);

        await ShowDraftAsync(draft);
    }

    [ComponentInteraction("vote:add", ignoreGroupNames: true)]
    public async Task OnAddOptionAsync()
    {
        await RespondWithModalAsync<VoteOptionModal>("vote:addoption");
    }

    [ModalInteraction("vote:addoption", ignoreGroupNames: true)]
    public async Task OnOptionSubmittedAsync(VoteOptionModal modal)
    {
        if (!_drafts.TryGet(Context.User.Id, out var draft))
        {
            await RespondAsync("Ce vote a expiré. Relance `/vote create`.", ephemeral: true);
            return;
        }

        var label = modal.OptionLabel.Trim();
        if (label.Length > PollRules.MaxLabelLength) label = label[..PollRules.MaxLabelLength];

        if (label.Length > 0
            && draft.Options.Count < PollRules.MaxOptions
            && !draft.Options.Contains(label, StringComparer.OrdinalIgnoreCase))
        {
            draft.Options.Add(label);
        }

        await ShowDraftAsync(draft);
    }

    [ComponentInteraction("vote:canceldraft", ignoreGroupNames: true)]
    public async Task OnCancelDraftAsync()
    {
        _drafts.Remove(Context.User.Id);
        await RewriteAsync("Vote annulé.");
    }

    [ComponentInteraction("vote:finish", ignoreGroupNames: true)]
    public Task OnFinishAsync() => FinishAsync(_drafts, d => d.Options.Count >= 2, "Ajoute au moins deux options avant de terminer.", PublishAsync);

    // ---- The open votes ----------------------------------------------------

    [SlashCommand("list", "Lister les votes actifs du serveur")]
    public Task VoteListAsync() => ListOpenAsync();

    [SlashCommand("delete", "Supprimer un vote que tu as créé")]
    public Task VoteDeleteAsync(
        [Summary("vote-id", "Le vote à supprimer"), Autocomplete(typeof(VoteIdAutocompleteHandler))] int voteId) =>
        DeletePollAsync(voteId);

    // ---- Wizard helpers --------------------------------------------------

    private static MessageComponent BuildReviewStep(VoteDraft draft)
    {
        var builder = new ComponentBuilder();
        if (draft.Options.Count < PollRules.MaxOptions)
            builder.WithButton("Ajouter une option", "vote:add", ButtonStyle.Secondary, new Emoji("➕"), row: 0);
        if (draft.Options.Count >= 2)
            builder.WithButton("Terminer", "vote:finish", ButtonStyle.Success, new Emoji("✅"), row: 0);
        builder.WithButton("Tout reprendre", "vote:begin", ButtonStyle.Secondary, new Emoji("📝"), row: 0);
        builder.WithButton("Annuler", "vote:canceldraft", ButtonStyle.Danger, row: 0);
        return builder.Build();
    }

    private static string BuildDraftSummary(VoteDraft draft)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"**Vote : {Format.Sanitize(draft.Title)}**");
        sb.AppendLine($"-# {SettingsLine(draft.Settings)}");
        sb.AppendLine($"Options proposées ({draft.Options.Count}/{PollRules.MaxOptions}) :");
        if (draft.Options.Count == 0)
            sb.AppendLine("_(aucune pour l'instant — ajoute-en au moins deux)_");
        else
            foreach (var o in draft.Options)
                sb.AppendLine($"• {Format.Sanitize(o)}");
        if (draft.Options.Count == 1)
            sb.AppendLine("_Il en faut au moins deux._");
        return sb.ToString();
    }
}
