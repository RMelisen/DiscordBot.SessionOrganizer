using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>
/// The one message a visit lives in (docs/agents/plynling/visits.md): the visitor's options, then the
/// knock with the host's reactions, then the ending — each an edit of the same message. Static and
/// Context-free, like every card, so the checks measure them. Components V2: the caller re-asserts the
/// flag and passes AllowedMentions (the first send pings the invited owner only; every edit, none).
/// Names go through <see cref="PlynlingCardUi.SafeName"/>; buttons carry them raw (a label renders no
/// markdown and no mention). Nothing on a button says the odds.
/// </summary>
public static class PlynlingVisitCards
{
    // Each step its own verb, so no two rows ever share an id; every id carries what its handler needs
    // and nothing secret: the visitor's Plynling, the invited owner, the expiry, the scene, the choices.
    public static string ChoiceId(int visitorId, ulong hostOwnerId, long expiresUnix, string scene, string option) =>
        $"pvc:{visitorId}:{hostOwnerId}:{expiresUnix}:{scene}:{option}";

    public static string ConfessId(int visitorId, ulong hostOwnerId, long expiresUnix, string scene) =>
        $"pvx:{visitorId}:{hostOwnerId}:{expiresUnix}:{scene}";

    public static string ReactionId(int visitorId, ulong hostOwnerId, long expiresUnix, string scene, string option, string reaction) =>
        $"pvr:{visitorId}:{hostOwnerId}:{expiresUnix}:{scene}:{option}:{reaction}";

    public const string ConfessLabel = "💌 Lui avouer ses sentiments";

    // Blurple, as every "pick one" is (CLAUDE.md, Button colours): grey options read as decoration and
    // the invited owner missed the knock. Both steps share it. « 💌 » is green, the theme's one
    // exception: the special move must stand apart from the scene's options.
    private const ButtonStyle ChoiceStyle = ButtonStyle.Primary;
    private const ButtonStyle ConfessStyle = ButtonStyle.Success;

    // A scene's text with both names, bold (TextDisplay).
    private static string Say(string template, Plynling visitor, Plynling host) =>
        PlynlingTemplate.Expand(PlynlingTemplate.Untag(template).Text, PlynlingCardUi.SafeName(visitor.Name), visitor.Gender,
            PlynlingCardUi.SafeName(host.Name), host.Gender);

    // A button's label: the names raw and plain. Filled after the template, through markers, so a name
    // is never read as a template.
    private static string Label(string template, Plynling visitor, Plynling host) =>
        PlynlingTemplate.Expand(template, "\u0001", visitor.Gender, "\u0002", host.Gender)
            .Replace("**\u0001**", visitor.Name).Replace("**\u0002**", host.Name);

    private static string Expiry(ulong ownerId, DateTimeOffset expires) =>
        $"-# Réservé à <@{ownerId}> · expire <t:{expires.ToUnixTimeSeconds()}:R>.";

    private static ContainerBuilder Frame(Plynling accentOf, VisitScene scene, Plynling visitor, Plynling host) =>
        new ContainerBuilder()
            .WithAccentColor(new Color(PlynlingCatalog.Info(accentOf.Species).Accent))
            .AddComponent(new TextDisplayBuilder($"## {Say(scene.Place, visitor, host)}"));

    private static SectionBuilder WithVisitor(Plynling visitor, DateTimeOffset now, string text) =>
        new SectionBuilder()
            .WithAccessory(new ThumbnailBuilder().WithMedia(new UnfurledMediaItemProperties(PlynlingArt.SpriteOf(visitor, now)))
                .WithDescription(PlynlingCatalog.Info(visitor.Species).Name))
            .AddComponent(new TextDisplayBuilder(text));

    /// <summary>
    /// Step 1, public: the place, the visitor, the intro, and the visitor's options for its owner —
    /// plus « 💌 » when the pair may confess. The mention of the invited owner is what the first send pings.
    /// </summary>
    public static MessageComponent BuildChoice(VisitScene scene, Plynling visitor, Plynling host, ulong hostOwnerId,
        DateTimeOffset expires, bool offerConfession, DateTimeOffset now)
    {
        var a = PlynlingCardUi.SafeName(visitor.Name);
        var at = expires.ToUnixTimeSeconds();
        var row = new ActionRowBuilder();
        foreach (var o in scene.Options)
            row.WithButton(Label(o.Label, visitor, host), ChoiceId(visitor.Id, hostOwnerId, at, scene.Key, o.Key), ChoiceStyle);
        if (offerConfession) row.WithButton(ConfessLabel, ConfessId(visitor.Id, hostOwnerId, at, scene.Key), ConfessStyle);
        return new ComponentBuilderV2()
            .AddComponent(Frame(visitor, scene, visitor, host)
                .AddComponent(WithVisitor(visitor, now, $"**{a}** part rendre visite à <@{hostOwnerId}>.\n\n{Say(scene.Intro, visitor, host)}"))
                .AddComponent(new TextDisplayBuilder($"Que fait **{a}** ?\n{Expiry(visitor.OwnerId, expires)}")))
            .AddComponent(row)
            .Build();
    }

    /// <summary>Step 2, the knock: what the visitor chose, and the host's reactions for the invited owner.</summary>
    public static MessageComponent BuildKnock(VisitScene scene, VisitChoice option, Plynling visitor, Plynling host, ulong hostOwnerId,
        DateTimeOffset expires, DateTimeOffset now)
    {
        var a = PlynlingCardUi.SafeName(visitor.Name);
        var b = PlynlingCardUi.SafeName(host.Name);
        var chose = Say(option.Label, visitor, host);
        if (chose.Length > 0 && char.IsLetter(chose[0])) chose = char.ToLower(chose[0], AppCulture.Fr) + chose[1..];
        var at = expires.ToUnixTimeSeconds();
        var row = new ActionRowBuilder();
        foreach (var r in scene.Reactions)
            row.WithButton(Label(r.Label, visitor, host), ReactionId(visitor.Id, hostOwnerId, at, scene.Key, option.Key, r.Key), ChoiceStyle);
        return new ComponentBuilderV2()
            .AddComponent(Frame(visitor, scene, visitor, host)
                .AddComponent(WithVisitor(visitor, now, $"{Say(scene.Intro, visitor, host)}\n\n**{a}** a choisi : {chose}."))
                .AddComponent(new TextDisplayBuilder($"<@{hostOwnerId}>, que fait **{b}** ?\n{Expiry(hostOwnerId, expires)}")))
            .AddComponent(row)
            .Build();
    }

    /// <summary>
    /// Step 3, the ending: both Plynlings (faces from the result), the visitor's half, the host's half,
    /// then what the visit changed. In the confession, the halves are the answer's (yes, no).
    /// </summary>
    public static MessageComponent BuildEnding(VisitScene scene, VisitChoice option, VisitChoice reaction, VisitOutcome outcome, DateTimeOffset now,
        string? lead = null)
    {
        var visitor = outcome.Visitor;
        var host = outcome.Host;
        var good = scene.Confession ? outcome.Confession == Confession.Accepted : outcome.GoodScene;
        var (visitorHalf, visitorTag) = PlynlingTemplate.Untag(good ? option.Halves.Good : option.Halves.Bad);
        var (hostHalf, hostTag) = PlynlingTemplate.Untag(good ? reaction.Halves.Good : reaction.Halves.Bad);
        var (visitorFace, hostFace) = Faces(outcome, good, visitorTag, hostTag);
        var text = $"{Say(visitorHalf, visitor, host)}\n{Say(hostHalf, visitor, host)}\n{OutcomeLines(outcome)}";
        if (lead is not null) text = $"{lead}\n\n{text}";   // her welcome, at her own home
        return new ComponentBuilderV2()
            .AddComponent(Frame(host, scene, visitor, host)
                .AddComponent(new MediaGalleryBuilder()
                    .AddItem(PlynlingArt.VisitSpriteOf(visitor, now, visitorFace), PlynlingCardUi.SafeName(visitor.Name), false)
                    .AddItem(PlynlingArt.VisitSpriteOf(host, now, hostFace), PlynlingCardUi.SafeName(host.Name), false))
                .AddComponent(new SeparatorBuilder())
                .AddComponent(new TextDisplayBuilder(text)))
            .Build();
    }

    /// <summary>
    /// What a visit changed, closing its ending: the confession, the bond, badges, finds, and the
    /// happiness line.
    /// </summary>
    public static string OutcomeLines(VisitOutcome pair)
    {
        var a = PlynlingCardUi.SafeName(pair.Visitor.Name);
        var b = PlynlingCardUi.SafeName(pair.Host.Name);
        var lines = new List<string>();
        if (pair.Confession == Confession.Accepted) lines.Add(PlynlingText.ConfessionAccepted(a, b));
        else if (pair.Confession == Confession.Refused) lines.Add(PlynlingText.ConfessionRefused(a, b));
        if (pair.After != pair.Before && pair.Confession != Confession.Accepted
            && !(pair.Before == PlynlingBond.BestFriends && pair.After == PlynlingBond.Friends))   // a quiet drift
        {
            lines.Add(pair.Before == PlynlingBond.Lovers
                ? PlynlingText.BrokeUp(a, b)
                : PlynlingBonds.ChangeLine(pair.After, a, pair.Visitor.Gender, b, pair.Host.Gender));
        }
        foreach (var (who, badges) in new[] { (pair.Visitor, pair.VisitorBadges), (pair.Host, pair.HostBadges) })
            if (badges.Count > 0)
                lines.Add("**" + PlynlingCardUi.SafeName(who.Name) + "** · " + PlynlingBadges.NewBadgeLines(badges, who.Gender));
        foreach (var (who, find) in new[] { (pair.Visitor, pair.VisitorFind), (pair.Host, pair.HostFind) })
            if (find is not null)
                lines.Add(PlynlingText.FindLines(PlynlingText.VisitFind(PlynlingCardUi.SafeName(who.Name), who.OwnerId, find.Item), find, who.OwnerId));
        var happiness = (int)Math.Round(Math.Abs(pair.Happiness) * 100);
        var sign = pair.Happiness < 0 ? "−" : "+";
        lines.Add($"-# {sign}{happiness} % de bonheur pour **{a}** et **{b}**");
        return string.Join("\n", lines);
    }

    // What the visit broke or made decides first (a refusal or a break-up, a couple, enemies), then how it went
    // and how close they are. A face tag opening a half wins for its Plynling: [face] is the half's own
    // Plynling, [A:… B:…] names each.
    internal static (PlynlingMood Visitor, PlynlingMood Host) Faces(VisitOutcome o, bool good, FaceTag? visitorTag, FaceTag? hostTag)
    {
        static bool Close(PlynlingBond bond) => bond is PlynlingBond.Friends or PlynlingBond.BestFriends or PlynlingBond.Lovers;
        var face =
            o.Confession == Confession.Refused || (o.Before == PlynlingBond.Lovers && o.After != PlynlingBond.Lovers) ? PlynlingMood.Sad
            : o.Confession == Confession.Accepted ? PlynlingMood.Happy
            : o.After == PlynlingBond.Enemies ? PlynlingMood.Angry
            : good ? Close(o.After) ? PlynlingMood.Happy : PlynlingMood.Content
            : Close(o.Before) ? PlynlingMood.Sad : PlynlingMood.Angry;
        var (v, h) = (face, face);
        if (visitorTag is not null) { v = visitorTag.Both ?? visitorTag.A ?? v; h = visitorTag.B ?? h; }
        if (hostTag is not null) { h = hostTag.Both ?? hostTag.B ?? h; v = hostTag.A ?? v; }
        return (v, h);
    }

    /// <summary>A visit message closed without a visit: expired, too late, an old knock.</summary>
    public static MessageComponent BuildClosed(string text) =>
        new ComponentBuilderV2().AddComponent(new ContainerBuilder().AddComponent(new TextDisplayBuilder(text))).Build();
}
