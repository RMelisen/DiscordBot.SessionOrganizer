using System.Text.RegularExpressions;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Helpers;

// A face tag read off the start of a line: [sad] (Both), or [A:sad B:happy] for the first Plynling and
// the second separately. See PlynlingTemplate.Untag.
public sealed record FaceTag(PlynlingMood? Both, PlynlingMood? A, PlynlingMood? B);

/// <summary>
/// The lines a visit or a story is written in. {A} and {B} are the two Plynlings (bold; the visitor and the host),
/// {ils} / {Ils} the pair (« elles » only when both are girls), and {a:m|f}, {b:m|f}, {p:m|f} a word agreeing with
/// the first, the second or the pair. A face tag may open one.
/// </summary>
public static partial class PlynlingTemplate
{
    [GeneratedRegex(@"^\[(?:(happy|content|sad|angry)|(?:A:(happy|content|sad|angry))?\s*(?:B:(happy|content|sad|angry))?)\]\s*")]
    private static partial Regex TagRx();

    /// <summary>
    /// Reads a face tag off the start of a line — [sad], or [A:sad B:happy] — and returns the line
    /// without it. A line with no tag comes back unchanged with a null tag.
    /// </summary>
    public static (string Text, FaceTag? Tag) Untag(string line)
    {
        var m = TagRx().Match(line);
        if (!m.Success || m.Length <= 2) return (line, null);
        static PlynlingMood? Face(Group g) => g.Success ? Enum.Parse<PlynlingMood>(g.Value, ignoreCase: true) : null;
        return (line[m.Length..], new FaceTag(Face(m.Groups[1]), Face(m.Groups[2]), Face(m.Groups[3])));
    }

    [GeneratedRegex(@"\{([abp]):([^|}]*)\|([^}]*)\}")]
    private static partial Regex Choice();

    /// <summary>Fills a template's names, pronouns and agreements.</summary>
    public static string Expand(string template, string a, PlynlingGender ga, string b, PlynlingGender gb)
    {
        var girls = ga == PlynlingGender.Female && gb == PlynlingGender.Female;
        var text = Choice().Replace(template, m =>
        {
            var female = m.Groups[1].Value switch
            {
                "a" => ga == PlynlingGender.Female,
                "b" => gb == PlynlingGender.Female,
                _ => girls,
            };
            return female ? m.Groups[3].Value : m.Groups[2].Value;
        });
        return text
            .Replace("{A}", $"**{a}**").Replace("{B}", $"**{b}**")
            .Replace("{ils}", girls ? "elles" : "ils").Replace("{Ils}", girls ? "Elles" : "Ils");
    }
}
