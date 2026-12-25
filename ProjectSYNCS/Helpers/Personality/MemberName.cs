namespace ProjectSYNCS.Helpers;

/// <summary>
/// A member named as typed in chat (« rappelle à Luca de… »), pure: matched against each member's
/// names (server nickname, display name, username, family nickname), accents, case and separators
/// aside (<see cref="TypedText.Normalize"/>: « luca_gg » is « luca gg »). The first tier that finds
/// anyone wins, so an exact name is never lost to a longer one that starts the same:
/// <list type="number">
/// <item>a whole name, spaces ignored (« luca » for « Luca », « maxpower » for « Max Power »);</item>
/// <item>a whole word of a name (« luca » for « Luca 🎮 », « power » for « Max Power »);</item>
/// <item>a name or one of its words cut short, three letters at least (« rodh » for
/// « Rodhengard », « kiw » for « xX_Kiwi_Xx »).</item>
/// </list>
/// The caller decides what none or several mean; it never guesses between two. Where the word may be no name at
/// all (« et LoL ? »), it leaves the third tier out (<c>cut: false</c>): « lol » is not Lolita.
/// </summary>
public static class MemberName
{
    // A cut-short name needs this much to go on: « lu » could be anyone.
    public const int MinPrefix = 3;

    public sealed record Candidate(ulong Id, IReadOnlyList<string?> Names);

    public static IReadOnlyList<ulong> Match(string typed, IEnumerable<Candidate> members, bool cut = true)
    {
        var key = TypedText.Normalize(typed);
        if (key.Length < 2) return Array.Empty<ulong>();
        var flatKey = key.Replace(" ", "");
        var named = members
            .Select(m => (m.Id, Names: m.Names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => TypedText.Normalize(n!))
                .Where(n => n.Length > 0).ToList()))
            .ToList();

        IReadOnlyList<ulong> Tier(Func<string, bool> fits) =>
            named.Where(m => m.Names.Any(fits)).Select(m => m.Id).Distinct().ToList();

        var whole = Tier(n => n == key || n.Replace(" ", "") == flatKey);
        if (whole.Count > 0) return whole;
        var word = Tier(n => n.Split(' ').Contains(key));
        if (word.Count > 0 || !cut || flatKey.Length < MinPrefix) return word;
        return Tier(n => n.Replace(" ", "").StartsWith(flatKey, StringComparison.Ordinal)
                         || n.Split(' ').Any(w => w.StartsWith(key, StringComparison.Ordinal)));
    }
}
