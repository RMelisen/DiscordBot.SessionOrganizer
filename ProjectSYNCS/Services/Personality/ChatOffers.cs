using Discord;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

/// <summary>
/// What she offered to set up in chat, waiting for its asker's click: a session, a `/tonight` call or
/// a vote, read from their message (ChatRequest). <see cref="Options"/> is the vote's, empty otherwise;
/// <see cref="Session"/> is the whole session read (places, length, weekly, kind), null otherwise.
/// A session move carries <see cref="SessionId"/> and its new time in <see cref="At"/>; a giveaway its
/// prize in <see cref="Title"/>, its length in <see cref="Minutes"/> and <see cref="Winners"/>. A /when
/// carries its title and <see cref="Slots"/>; a payment who gets it (<see cref="TargetId"/>) and
/// <see cref="Amount"/>; an /arcade game its kind (<see cref="Game"/>), the opponent (0: her) and the stake.
/// </summary>
public sealed record ChatOffer(ulong AskerId, string Title, DateTimeOffset? At, IReadOnlyList<string> Options,
    SessionAsk? Session = null, int SessionId = 0, int Minutes = 0, int Winners = 0,
    IReadOnlyList<DateTimeOffset>? Slots = null, ulong TargetId = 0, long Amount = 0, ChallengeGame Game = ChallengeGame.Duel)
{
    /// <summary>Set by <see cref="ChatOffers.Add"/>.</summary>
    public int Id { get; init; }
}

/// <summary>
/// Her open offers, by id: the id rides in the button's custom-id (`chatreq:session:{id}`…), the
/// offer stays here. In memory, an hour without a click and it's gone, and a restart forgets them
/// all (by design, like every draft): the button then says so and names the command. Singleton.
/// </summary>
/// <remarks>
/// A click that only opens a form reads the offer (<see cref="Open"/>); one that does the thing takes it
/// (<see cref="Take"/>), so of two clicks one does it, and puts it back when it couldn't be done.
/// Both give null, or why not.
/// </remarks>
public sealed class ChatOffers
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private sealed class Entry(ChatOffer offer)
    {
        public ChatOffer Offer { get; } = offer;
        public int Taken;
    }

    private readonly DraftBox<Entry> _offers = new(Lifetime);
    private readonly ResponsePicker _picker;
    private long _next;

    public ChatOffers(ResponsePicker picker) => _picker = picker;

    public int Add(ChatOffer offer)
    {
        var id = (int)(Interlocked.Increment(ref _next) % int.MaxValue);
        _offers.Set((ulong)id, new Entry(offer with { Id = id }));
        return id;
    }

    /// <summary>The offer behind a button, for its asker. <paramref name="command"/> does the same once it's gone.</summary>
    public string? Open(string idText, ulong clickerId, string command, out ChatOffer offer)
    {
        var refusal = Find(idText, clickerId, command, out var entry);
        offer = entry?.Offer!;
        return refusal;
    }

    /// <summary>The same, once: a second click hears that it's done.</summary>
    public string? Take(string idText, ulong clickerId, string command, out ChatOffer offer)
    {
        var refusal = Find(idText, clickerId, command, out var entry);
        offer = entry?.Offer!;
        if (refusal is not null) return refusal;
        return Interlocked.Exchange(ref entry!.Taken, 1) == 1 ? "C'est déjà fait." : null;
    }

    /// <summary>Her button once it's done: grey, with what happened.</summary>
    public static MessageComponent Done(string label) =>
        new ComponentBuilder().WithButton(label, "chatreq:done", ButtonStyle.Secondary, disabled: true).Build();

    /// <summary>What it was taken for couldn't be done: the button works again.</summary>
    public void PutBack(ChatOffer offer)
    {
        if (_offers.TryGet((ulong)offer.Id, out var entry)) Interlocked.Exchange(ref entry.Taken, 0);
    }

    private string? Find(string idText, ulong clickerId, string command, out Entry? entry)
    {
        entry = null;
        if (!ulong.TryParse(idText, out var id) || !_offers.TryGet(id, out var found))
            return $"Cette proposition a expiré : je les garde une heure. Passe par {command}, ou redemande-moi.";
        if (found.Offer.AskerId != clickerId) return _picker.Pick(BotResponses.RequestNotYoursLines);
        entry = found;
        return null;
    }
}
