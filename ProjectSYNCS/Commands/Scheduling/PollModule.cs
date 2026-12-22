using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Interactions.Autocomplete;
using ProjectSYNCS.Interactions.Modals;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;
using System.Globalization;
using System.Text;
using Poll = ProjectSYNCS.Models.Poll;

namespace ProjectSYNCS.Commands;

[Group("when", "Sondages pour choisir un créneau")]
// Guild-only: this module reads Context.Guild, which is null in a DM, and
// config.yaml ships register_globally: true (a global command is DM-enabled by
// default). Without this it is reachable somewhere it can only throw.
[CommandContextType(InteractionContextType.Guild)]
public class PollModule : PollModuleBase
{
    private readonly EventService _events;

    // The slots a user is assembling before publishing. The wizard adds them one
    // at a time, so the in-progress poll lives here (keyed by user) rather than
    // being carried through component custom ids. Thirty minutes untouched and it's gone.
    private static readonly DraftBox<PollDraft> _drafts = new(TimeSpan.FromMinutes(30));

    // When converting a closed poll into a session, holds the poll title so the
    // schedule modal can be pre-filled with it (the title is too free-form to
    // carry safely through a component custom id).
    private static readonly DraftBox<string> _toSessionTitles = new(TimeSpan.FromMinutes(30));

    private sealed class PollDraft
    {
        public string Title { get; set; } = string.Empty;
        public List<DateTimeOffset> Slots { get; } = new();
        public PollSettings Settings { get; init; } = PollSettings.Default;
        // The slots came typed with the command: the title modal publishes straight away.
        public bool PublishOnTitle { get; init; }
        // Of those, what wasn't understood: said once it's published.
        public IReadOnlyList<string> Rejected { get; init; } = Array.Empty<string>();
    }

    public PollModule(PollService polls, EventService events, PostedCards cards) : base(PollKind.DateSlots, polls, cards)
    {
        _events = events;
    }

    // ---- Entry: typed slots publish at once, the wizard otherwise --------

    [NoPremiumPrank]
    [SlashCommand("create", "Proposer plusieurs créneaux et laisser voter")]
    public async Task PollCreateAsync(
        [Summary("title", "Le titre du sondage"), MaxLength(InputCaps.Title)] string title = "",
        [Summary("slots", "Les créneaux, séparés par des virgules : « ven 21h, sam 21h, dim 18h »"),
         MaxLength(InputCaps.PollSlots)] string slots = "",
        [Summary("ends", "Quand le sondage se termine (2 jours si rien)"),
         Choice("dans 1 h", 1), Choice("dans 3 h", 3), Choice("dans 6 h", 6), Choice("dans 12 h", 12),
         Choice("dans 1 jour", 24), Choice("dans 2 jours", 48), Choice("dans 3 jours", 72), Choice("dans 1 semaine", 168)] int ends = 48,
        [Summary("single", "Un seul créneau par personne")] bool single = false,
        [Summary("anonymous", "Montrer les comptes, jamais les noms")] bool anonymous = false)
    {
        var settings = new PollSettings(TimeSpan.FromHours(ends), single, anonymous);

        if (slots.Trim().Length > 0)
        {
            var (parsed, rejected) = SessionTime.ParseList(slots, DateTimeOffset.UtcNow);
            if (parsed.Count == 0)
            {
                await RespondAsync($"Aucun créneau compris dans « {Format.Sanitize(slots.Trim())} ». "
                    + "Exemple : « ven 21h, sam 21h, dim 18h » (dans les 90 jours).", ephemeral: true);
                return;
            }

            var typed = new PollDraft { Title = title.Trim(), Settings = settings, PublishOnTitle = true, Rejected = rejected };
            typed.Slots.AddRange(parsed);
            if (typed.Title.Length > 0)
            {
                await PublishTypedAsync(typed);
                return;
            }
            _drafts.Set(Context.User.Id, typed);
            await RespondWithModalAsync<PollModal>("poll:start");
            return;
        }

        _drafts.Set(Context.User.Id, new PollDraft { Title = title.Trim(), Settings = settings });
        if (title.Trim().Length > 0) await AskDayAsync();
        else await RespondWithModalAsync<PollModal>("poll:start");
    }

    [ModalInteraction("poll:start", ignoreGroupNames: true)]
    public async Task OnPollStartAsync(PollModal modal)
    {
        // Taken, not read: a form sent twice publishes once.
        if (!_drafts.TryTake(Context.User.Id, out var draft)) draft = new PollDraft();
        draft.Title = modal.PollTitle.Trim();
        if (draft.PublishOnTitle)
        {
            await PublishTypedAsync(draft);
            return;
        }

        _drafts.Set(Context.User.Id, draft);
        await AskDayAsync();
    }

    // Everything came typed with the command: it goes out at once, and a private line says so.
    private async Task PublishTypedAsync(PollDraft draft)
    {
        await DeferAsync(ephemeral: true);
        if (await PublishAsync(draft) is not { } poll) return;

        var line = Published(poll);
        if (draft.Rejected.Count > 0)
            line += $"\n⚠️ Pas compris, donc pas ajouté : {string.Join(", ", draft.Rejected.Select(r => $"« {Format.Sanitize(r)} »"))}.";
        await FollowupAsync(line, ephemeral: true);
    }

    private Task<Poll?> PublishAsync(PollDraft draft) => PublishAsync(_drafts, draft, () =>
        Polls.CreatePollAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id, draft.Title, draft.Slots, draft.Settings));

    // The wizard's own message, private: every step after this one rewrites it.
    private Task AskDayAsync() => RespondAsync(AddSlotText, components: BuildDayStep(), ephemeral: true);

    private const string AddSlotText = "Ajoute un créneau — **Quel jour ?**";

    // The draft a step works on, or an answer saying it's gone.
    private async Task<PollDraft?> DraftAsync()
    {
        if (_drafts.TryGet(Context.User.Id, out var draft)) return draft;
        await RespondAsync("Ce sondage a expiré. Relance `/when create`.", ephemeral: true);
        return null;
    }

    private Task ShowDraftAsync(PollDraft draft, string note = "") =>
        RewriteAsync(note + BuildDraftSummary(draft), buttons: BuildReviewStep(draft));

    // ---- Slot wizard: day -> hour -> minutes, or a typed date ------------

    [ComponentInteraction("poll:day", ignoreGroupNames: true)]
    public async Task OnDaySelectedAsync(string[] values)
    {
        var date = values[0];
        if (date == OtherDate)
        {
            await RespondWithModalAsync<PollSlotModal>("poll:typedslot");
            return;
        }

        await RewriteAsync("**À quelle heure ?**", buttons: BuildHourStep(date));
    }

    [ModalInteraction("poll:typedslot", ignoreGroupNames: true)]
    public async Task OnTypedSlotAsync(PollSlotModal modal)
    {
        if (await DraftAsync() is not { } draft) return;

        var slot = SessionTime.Parse(modal.When, DateTimeOffset.UtcNow);
        var note = slot is null
            ? $"⚠️ « {Format.Sanitize(modal.When.Trim())} » n'est pas une date à venir que je comprends (ex. {FrenchDate.Examples}).\n"
            : string.Empty;
        if (slot is { } s) AddSlot(draft, s);

        await ShowDraftAsync(draft, note);
    }

    [ComponentInteraction("poll:hour:*", ignoreGroupNames: true)]
    public async Task OnHourSelectedAsync(string date, string[] values)
    {
        await RewriteAsync("**À quelle heure ?**", buttons: BuildMinuteStep(date, values[0]));
    }

    [ComponentInteraction("poll:min:*:*:*", ignoreGroupNames: true)]
    public async Task OnMinuteSelectedAsync(string date, string hour, string minute)
    {
        if (await DraftAsync() is not { } draft) return;

        if (AppTime.TryParseWallClock($"{date}T{hour}:{minute}", "yyyy-MM-ddTHH:mm", out var slot)
            && slot > DateTimeOffset.UtcNow)
            AddSlot(draft, slot);

        await ShowDraftAsync(draft);
    }

    private static void AddSlot(PollDraft draft, DateTimeOffset slot)
    {
        if (!draft.Slots.Contains(slot) && draft.Slots.Count < SessionTime.MaxSlots)
            draft.Slots.Add(slot);
    }

    // ---- Review step: add another, remove one, finish, or cancel ---------

    [ComponentInteraction("poll:add", ignoreGroupNames: true)]
    public Task OnAddAnotherAsync() => RewriteAsync(AddSlotText, buttons: BuildDayStep());

    [ComponentInteraction("poll:rmslot", ignoreGroupNames: true)]
    public async Task OnRemoveSlotAsync(string[] values)
    {
        if (await DraftAsync() is not { } draft) return;
        if (long.TryParse(values[0], out var unix))
            draft.Slots.Remove(DateTimeOffset.FromUnixTimeSeconds(unix));

        await ShowDraftAsync(draft);
    }

    [ComponentInteraction("poll:canceldraft", ignoreGroupNames: true)]
    public async Task OnCancelDraftAsync()
    {
        _drafts.Remove(Context.User.Id);
        await RewriteAsync("Sondage annulé.");
    }

    [ComponentInteraction("poll:finish", ignoreGroupNames: true)]
    public Task OnFinishAsync() => FinishAsync(_drafts, d => d.Slots.Count > 0, "Ajoute au moins un créneau avant de terminer.", PublishAsync);

    // ---- The open polls ----------------------------------------------------

    [SlashCommand("list", "Lister les sondages actifs du serveur")]
    public Task PollListAsync() => ListOpenAsync();

    [SlashCommand("delete", "Supprimer un sondage que tu as créé")]
    public Task PollDeleteAsync(
        [Summary("poll-id", "Le sondage à supprimer"), Autocomplete(typeof(PollIdAutocompleteHandler))] int pollId) =>
        DeletePollAsync(pollId);

    // ---- Poll -> Session: turn the chosen slot into a real session -------

    // The same steps from the button on her auto-close reply (ReminderService). Its own verb: the
    // reply must not read as the card (CardRefs), and a message never carries an id twice.
    [ComponentInteraction("poll:plan:*", ignoreGroupNames: true)]
    public Task OnPlanFromResultAsync(string pollIdStr) => OnToSessionAsync(pollIdStr);

    [ComponentInteraction("poll:tosession:*", ignoreGroupNames: true)]
    public async Task OnToSessionAsync(string pollIdStr)
    {
        if (await IdsOrRefuseAsync("Sondage invalide.", pollIdStr) is not [var pollId]) return;

        // Reads (and, for her poll, the sessions) before the first step can show: defer first.
        await DeferAsync(ephemeral: true);
        var poll = await Polls.GetPollWithVotesAsync(pollId);
        if (poll is null || poll.GuildId != Context.Guild.Id)
        {
            await FollowupAsync("Sondage introuvable.", ephemeral: true);
            return;
        }

        // A session was already made from this poll: say where, rather than make a second.
        if (poll.SessionEventId is { } linkedId
            && await _events.GetEventWithParticipantsAsync(linkedId) is { IsCancelled: false } linked)
        {
            await FollowupAsync($"La session de ce sondage existe déjà : {MessageFormat.Link(linked)}", ephemeral: true);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var futureSlots = poll.Options.Where(o => o.ScheduledAt > now).ToList();
        int max = futureSlots.Count == 0 ? 0 : futureSlots.Max(o => o.Votes.Count);
        var winners = max > 0
            ? futureSlots.Where(o => o.Votes.Count == max).OrderBy(o => o.ScheduledAt).ToList()
            : futureSlots.OrderBy(o => o.ScheduledAt).ToList();

        // Her own weekend poll (WeekendPollService) has no human organizer, so whoever voted for
        // a winning evening may plan it too, and becomes the session's organizer. Only her polls:
        // everyone else's stay with their organizer and staff.
        bool ownPoll = poll.OrganizerId == Context.Client.CurrentUser.Id;
        bool votedForWinner = ownPoll && max > 0
            && winners.Any(o => o.Votes.Any(v => v.UserId == Context.User.Id));
        if (!SessionPermissions.CanManage(Context.User, poll) && !votedForWinner)
        {
            await FollowupAsync(
                ownPoll
                    ? "Seul quelqu'un qui a voté pour le créneau retenu (ou un administrateur) peut créer cette session."
                    : "Seul l'organisateur ou un administrateur peut créer une session depuis ce sondage.",
                ephemeral: true);
            return;
        }

        if (futureSlots.Count == 0)
        {
            await FollowupAsync("Tous les créneaux de ce sondage sont déjà passés.", ephemeral: true);
            return;
        }

        // Several voters can click the same button on her poll: once one of them has planned a
        // winning evening, the others are told instead of creating a second session.
        if (ownPoll)
        {
            var planned = await _events.GetActiveEventsAsync(Context.Guild.Id);
            var taken = winners.FirstOrDefault(o => planned.Any(e => e.ScheduledAt == o.ScheduledAt));
            if (taken is not null)
            {
                await FollowupAsync(
                    $"Une session est déjà prévue à ce créneau (<t:{taken.ScheduledAt.ToUnixTimeSeconds()}:F>).",
                    ephemeral: true);
                return;
            }
        }

        // Pre-fill the future modal's title with the poll's title — not hers, which is a
        // question (« Qui est dispo ce weekend ? »), not the name of what they'll play.
        if (ownPoll)
            _toSessionTitles.Remove(Context.User.Id);
        else
            _toSessionTitles.Set(Context.User.Id, poll.Title);

        // A single clear winner skips straight to category selection.
        if (max > 0 && winners.Count == 1)
        {
            await FollowupAsync(
                $"Créneau retenu : <t:{winners[0].ScheduledAt.ToUnixTimeSeconds()}:F>\n**Quel type de session ?**",
                components: BuildSessionCategoryStep(poll.Id, winners[0].ScheduledAt), ephemeral: true);
            return;
        }

        // Tie (or no votes at all): let the organizer pick which slot to schedule.
        await FollowupAsync(
            max > 0
                ? "Égalité entre plusieurs créneaux — **choisis celui à planifier** :"
                : "Aucun vote — **choisis le créneau à planifier** :",
            components: BuildSlotPickStep(poll.Id, winners), ephemeral: true);
    }

    [ComponentInteraction("poll:slotpick:*", ignoreGroupNames: true)]
    public async Task OnSlotPickAsync(string pollIdStr, string[] values)
    {
        if (!int.TryParse(pollIdStr, out var pollId) || !long.TryParse(values[0], out var unix))
        {
            await RespondAsync("Créneau invalide.", ephemeral: true);
            return;
        }
        await RewriteAsync("**Quel type de session ?**",
            buttons: BuildSessionCategoryStep(pollId, DateTimeOffset.FromUnixTimeSeconds(unix)));
    }

    [ComponentInteraction("poll:catpick:*:*", ignoreGroupNames: true)]
    public async Task OnCategoryPickedAsync(string pollIdStr, string unix, string[] values)
    {
        var category = values[0];
        _toSessionTitles.TryTake(Context.User.Id, out var title);

        // ScheduleModule's « schedule:frompoll » handler creates the session, publishes the card in
        // this channel, and links the poll to it.
        await RespondWithModalAsync(ScheduleModule.DetailsModal($"schedule:frompoll:{pollIdStr}:{category}:{unix}", title));
    }

    private static MessageComponent BuildSlotPickStep(int pollId, List<PollOption> slots)
    {
        var menu = new SelectMenuBuilder()
            .WithCustomId($"poll:slotpick:{pollId}")
            .WithPlaceholder("Choisis le créneau");
        // 25 is the hard cap on options in a Discord select menu.
        foreach (var o in slots.Take(25))
        {
            string label = PollCards.ShortLabel(o.ScheduledAt);
            if (o.Votes.Count > 0) label += $" — {FrenchText.Count(o.Votes.Count, "vote", "votes")}";
            menu.AddOption(label, o.ScheduledAt.ToUnixTimeSeconds().ToString());
        }
        return new ComponentBuilder().WithSelectMenu(menu).Build();
    }

    private static MessageComponent BuildSessionCategoryStep(int pollId, DateTimeOffset slot) =>
        new ComponentBuilder()
            .WithSelectMenu(SessionCategories.Select($"poll:catpick:{pollId}:{slot.ToUnixTimeSeconds()}"))
            .Build();

    // ---- Wizard step builders --------------------------------------------

    // The day select's last option: the slot typed, past the 24 days the select holds.
    private const string OtherDate = "other";

    private static MessageComponent BuildDayStep() =>
        new ComponentBuilder().WithSelectMenu(BuildDaySelect()).Build();

    private static MessageComponent BuildHourStep(string date) =>
        new ComponentBuilder().WithSelectMenu(BuildHourSelect(date)).Build();

    private static MessageComponent BuildMinuteStep(string date, string hour)
    {
        var builder = new ComponentBuilder();
        foreach (var m in new[] { "00", "15", "30", "45" })
            builder.WithButton($"{hour}:{m}", $"poll:min:{date}:{hour}:{m}", ButtonStyle.Primary, row: 0);
        return builder.Build();
    }

    private static MessageComponent BuildReviewStep(PollDraft draft)
    {
        var builder = new ComponentBuilder();
        if (draft.Slots.Count < SessionTime.MaxSlots)
            builder.WithButton("Ajouter un créneau", "poll:add", ButtonStyle.Secondary, new Emoji("➕"), row: 0);
        if (draft.Slots.Count > 0)
            builder.WithButton("Terminer", "poll:finish", ButtonStyle.Success, new Emoji("✅"), row: 0);
        builder.WithButton("Annuler", "poll:canceldraft", ButtonStyle.Danger, row: 0);

        if (draft.Slots.Count > 0)
        {
            var menu = new SelectMenuBuilder()
                .WithCustomId("poll:rmslot")
                .WithPlaceholder("Retirer un créneau");
            foreach (var s in draft.Slots.OrderBy(s => s))
                menu.AddOption(PollCards.ShortLabel(s), s.ToUnixTimeSeconds().ToString(), emote: new Emoji("➖"));
            builder.WithSelectMenu(menu, row: 1);
        }
        return builder.Build();
    }

    private static SelectMenuBuilder BuildDaySelect()
    {
        var fr = AppCulture.Fr;
        var menu = new SelectMenuBuilder()
            .WithCustomId("poll:day")
            .WithPlaceholder("Choisis le jour");

        var today = AppTime.Now.Date;
        // 25 is the hard cap on options in a Discord select menu: 24 days, then « Autre date… ».
        for (int i = 0; i < 24; i++)
        {
            var date = today.AddDays(i);
            string label = i switch
            {
                0 => "Aujourd'hui",
                1 => "Demain",
                _ => fr.TextInfo.ToTitleCase(date.ToString("dddd dd/MM", fr))
            };
            menu.AddOption(label, date.ToString("yyyy-MM-dd"));
        }
        menu.AddOption("Autre date…", OtherDate, "Tape le créneau toi-même (jusqu'à 90 jours)", new Emoji("⌨️"));
        return menu;
    }

    private static SelectMenuBuilder BuildHourSelect(string date)
    {
        var menu = new SelectMenuBuilder()
            .WithCustomId($"poll:hour:{date}")
            .WithPlaceholder("Choisis l'heure");

        // For today, hide hours already elapsed (past minutes are still guarded
        // when the slot is finalized).
        var now = AppTime.Now;
        int startHour = 0;
        if (DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed) && parsed.Date == now.Date)
            startHour = now.Hour;

        for (int h = startHour; h < 24; h++)
            menu.AddOption($"{h:D2}h", $"{h:D2}");

        return menu;
    }

    private static string BuildDraftSummary(PollDraft draft)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"**Sondage : {Format.Sanitize(draft.Title)}**");
        sb.AppendLine($"-# {SettingsLine(draft.Settings)}");
        sb.AppendLine($"Créneaux proposés ({draft.Slots.Count}/{SessionTime.MaxSlots}) :");
        if (draft.Slots.Count == 0)
            sb.AppendLine("_(aucun pour l'instant)_");
        else
            foreach (var s in draft.Slots.OrderBy(s => s))
                sb.AppendLine($"• <t:{s.ToUnixTimeSeconds()}:F>");
        return sb.ToString();
    }
}
