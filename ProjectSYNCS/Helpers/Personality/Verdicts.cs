using System.Text.RegularExpressions;
using Discord;
using Discord.WebSocket;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Helpers;

/// <summary>How she feels about something she rated: what « pourquoi ? » is answered from.</summary>
public enum RateFeeling
{
    Liked,
    Meh,
    Disliked,
    Herself,
    /// <summary>A storm, a power cut, a restart: nothing she jokes about.</summary>
    Solemn,
}

/// <summary>
/// Her verdict in words, on a thing (<see cref="Rating"/>) or on a pair (<see cref="Shipping"/>). In one place, so
/// /rate, /ship, her answers in chat and in game say the same. They go out with mentions off: a rated or shipped
/// @someone keeps its pill, unpinged.
/// </summary>
public static partial class Verdicts
{
    /// <summary>
    /// Her line for a rating, from the pool its kind calls for.
    /// </summary>
    public static string Rate(RatingResult result, ResponsePicker picker)
    {
        var (pool, score) = result.Kind switch
        {
            RatingKind.Herself => (BotResponses.RateHerselfLines, ""),
            RatingKind.Owner => (result.AboutAsker ? BotResponses.RateOwnerSelfLines : BotResponses.RateOwnerLines, ""),
            RatingKind.Crush => (BotResponses.RateCrushLines, ""),
            RatingKind.Nemesis => (BotResponses.RateNemesisLines, $"{result.Score}/10"),
            RatingKind.Devil => (BotResponses.RateDevilLines, ""),
            RatingKind.God => (BotResponses.RateGodLines, ""),
            RatingKind.Tata => (result.AboutAsker ? BotResponses.RateTataSelfLines : BotResponses.RateTataLines, ""),
            RatingKind.Routier => (BotResponses.RateRoutierLines, ""),
            RatingKind.Mitraillette => (BotResponses.RateMitrailletteLines, ""),
            RatingKind.Special => (BotResponses.RateSpecialLines[result.Special!.Value], ""),
            _ => (BotResponses.RateBand(result.Score), $"{result.Score}/10"),
        };

        // {0} is the score; the fixed verdicts carry their own and ignore it.
        return picker.Format(pool, score);
    }

    /// <summary>The same for something named: /rate's verdict on it, whoever asks and wherever.</summary>
    public static string Rate(string subject, ulong askerId, ulong selfId, ResponsePicker picker) =>
        Rate(Score(subject, askerId, selfId), picker);

    /// <summary>
    /// Two sides, the one she prefers first: the one /rate scores higher (<see cref="Opinion.Prefers"/>), so Papa
    /// wins every argument and Quokka none.
    /// </summary>
    public static (string Chosen, string Rejected) Prefer(string a, string b, ulong askerId, ulong selfId) =>
        Opinion.Prefers(Score(a, askerId, selfId), Score(b, askerId, selfId), Rating.Key(a, askerId), Rating.Key(b, askerId)) ? (a, b) : (b, a);

    /// <summary>How she feels about something named, as /rate has it.</summary>
    public static RateFeeling Feeling(string subject, ulong askerId, ulong selfId)
    {
        var rated = Score(subject, askerId, selfId);
        return rated.Kind switch
        {
            RatingKind.Herself => RateFeeling.Herself,
            RatingKind.Nemesis or RatingKind.Devil or RatingKind.Mitraillette => RateFeeling.Disliked,
            RatingKind.Special when rated.Special is RateSpecial.Storm or RateSpecial.PowerCut or RateSpecial.Restart => RateFeeling.Solemn,
            RatingKind.Normal or RatingKind.Special => rated.Score switch
            {
                <= 4 => RateFeeling.Disliked,
                <= 6 => RateFeeling.Meh,
                _ => RateFeeling.Liked,
            },
            _ => RateFeeling.Liked,
        };
    }

    private static RatingResult Score(string subject, ulong askerId, ulong selfId) =>
        Rating.Rate(subject, askerId, selfId, AvailabilityService.OwnerId, BotResponses.TataId);

    /// <summary>
    /// /ship's whole answer for a pair: the quoted pair, the meter (computed scores only, with the
    /// couple's name) and the verdict. <paramref name="nameOf"/> turns a side into the name the
    /// couple's name is cut from (<see cref="NameOf"/>).
    /// </summary>
    public static string Ship(string a, string b, ulong askerId, ulong selfId, ResponsePicker picker,
        Func<string, string> nameOf)
    {
        var result = Shipping.Ship(a, b, askerId, selfId, AvailabilityService.OwnerId, BotResponses.TataId);

        var pool = result.Kind switch
        {
            ShipKind.Self => BotResponses.ShipSelfLines,
            ShipKind.HerselfPapa => BotResponses.ShipHerselfPapaLines,
            ShipKind.HerselfQuokka => BotResponses.ShipHerselfQuokkaLines,
            ShipKind.HerselfHeart => BotResponses.ShipHeartLines[result.Heart!.Value],
            ShipKind.HerselfOther => BotResponses.ShipHerselfOtherLines,
            ShipKind.WallEEve => BotResponses.ShipWallEEveLines,
            ShipKind.Papa => BotResponses.ShipPapaLines,
            ShipKind.Nemesis => BotResponses.ShipNemesisLines,
            ShipKind.EveElsewhere => BotResponses.ShipEveElsewhereLines,
            ShipKind.WallEJealous => BotResponses.ShipWallEJealousLines,
            ShipKind.Pair => BotResponses.ShipCoupleLines[result.Pair!.Value],
            ShipKind.Rivals => BotResponses.ShipRivalsLines,
            _ => BotResponses.ShipBand(result.Percent),
        };

        // {0} is the percent; the fixed verdicts carry their own score and ignore it.
        var verdict = picker.Format(pool, result.Percent);

        // The meter wherever the percent is a real one; the other fixed verdicts say theirs.
        var meter = result.Kind is ShipKind.Normal or ShipKind.Papa or ShipKind.Nemesis
            or ShipKind.EveElsewhere or ShipKind.WallEJealous or ShipKind.Pair or ShipKind.Rivals
            ? $"{Shipping.Bar(result.Percent)} **{result.Percent} %**"
            : null;
        if (meter is not null && result.Kind == ShipKind.Normal
            && Shipping.CoupleName(nameOf(a), nameOf(b)) is { } couple)
            meter += $" · nom de couple : **{Format.Sanitize(couple)}**";

        // Quoted like /rate's subject, so it never reads as her own words.
        var subject = MessageFormat.Quote($"{a.Trim()} × {b.Trim()}", 2 * InputCaps.Ship + 3);
        return meter is null ? $"{subject}\n{verdict}" : $"{subject}\n{meter}\n{verdict}";
    }

    // Marks a side that was drawn, in the quoted pair, so nobody thinks the asker chose it.
    private const string DrawnMark = "🎲 ";

    /// <summary>
    /// A side that asks for someone at random becomes a member drawn from <paramref name="members"/>: humans
    /// only, and never whoever the other side already names (« moi » or a mention), so a draw can't turn into
    /// a self-ship. False when a draw is asked and nobody is left, or there is no server to draw from (a DM).
    /// </summary>
    public static bool DrawSides(ref string a, ref string b, ulong askerId, IReadOnlyCollection<IGuildUser>? members) =>
        TryDraw(ref a, b, askerId, members) && TryDraw(ref b, a, askerId, members);

    private static bool TryDraw(ref string side, string other, ulong askerId, IReadOnlyCollection<IGuildUser>? members)
    {
        if (!Shipping.IsRandom(side)) return true;

        var taken = Rating.Key(other, askerId).Split(' ');
        var candidates = (members ?? Array.Empty<IGuildUser>())
            .Where(u => !u.IsBot && !taken.Contains(u.Id.ToString()))
            .ToList();
        if (candidates.Count == 0) return false;

        side = $"{DrawnMark}<@{candidates[Random.Shared.Next(candidates.Count)].Id}>";
        return true;
    }

    [GeneratedRegex(@"<@!?(\d+)>")]
    private static partial Regex MentionRegex();

    /// <summary>
    /// What the couple's name is cut from: a mention becomes the person's display name, everything
    /// else stays as typed (Shipping keeps only the letters).
    /// </summary>
    public static string NameOf(string side, SocketGuild? guild, DiscordSocketClient client) =>
        MentionRegex().Replace(side, m =>
        {
            if (!ulong.TryParse(m.Groups[1].Value, out var id)) return "";
            IUser? user = guild?.GetUser(id) ?? client.GetUser(id);
            return user is null ? "" : BotResponses.DisplayNameFor(user);
        });
}
