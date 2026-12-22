using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// One of her slash commands written as a message (« /visit syncs », « ;visit syncs », « !work »):
/// Discord sends it as text when nothing was picked from the list. Pure: the caller passes the
/// registered paths (<see cref="CommandPath.Of"/>, « plynling visit »), so this checks without a gateway.
/// </summary>
/// <remarks>
/// Only a prefix opening the message, then a word that names one of her commands: « /s » or « !play »
/// (another bot's) are not hers and stay chatter. A real <c>;pl</c> shortcut belongs to
/// <c>PlynlingShortcutService</c> and is never read here. The owner's <c>/debug</c> is never named.
/// </remarks>
public static partial class TypedCommand
{
    [GeneratedRegex(@"^\s*[/;!]\s?(?<words>\p{L}+(?:\s+\p{L}+){0,2})", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 50)]
    private static partial Regex TypedRegex();

    /// <summary>The command the message tried to type, as its full path (« plynling visit »), or null.</summary>
    public static string? Read(string? content, IEnumerable<string> registered)
    {
        if (string.IsNullOrWhiteSpace(content) || PlynlingShortcut.Parse(content) is not null) return null;
        Match match;
        try { match = TypedRegex().Match(content); }
        catch (RegexMatchTimeoutException) { return null; }
        if (!match.Success) return null;

        var paths = registered.Where(p => !p.StartsWith("debug", StringComparison.Ordinal)).ToHashSet();
        var words = match.Groups["words"].Value.ToLowerInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (words[0] == "pl") words[0] = "plynling";

        // The whole path typed (« /plynling visit »), longest first.
        for (var n = words.Count; n >= 1; n--)
        {
            var typed = string.Join(' ', words.Take(n));
            if (paths.Contains(typed)) return typed;
        }

        // A subcommand alone (« /visit »): when it names exactly one, or a top-level command of that name.
        var leaf = paths.Where(p => p.EndsWith(" " + words[0], StringComparison.Ordinal)).ToList();
        if (leaf.Count == 1) return leaf[0];
        return paths.Any(p => p.StartsWith(words[0] + " ", StringComparison.Ordinal)) ? words[0] : null;
    }
}
