namespace ProjectSYNCS.Helpers;

/// <summary>
/// Which open poll and options a vote said in chat means (« je vote pizza », « je vote samedi et
/// dimanche »), pure. What was said is split on « et » and commas; every piece must name exactly one
/// option of the same poll. A text option is named by its label (accents, case and punctuation aside):
/// whole, as whole words inside the piece or the piece inside it, or by the first four letters or more
/// of its first word. A date option by its day and hour (Paris), else by its day alone, else by its
/// hour alone, when only one fits. Nothing named, or a piece naming two options: no match.
/// </summary>
public static class PollPick
{
    public sealed record Option(int Id, string Label, DateTimeOffset? At);

    public sealed record Candidate(int PollId, bool Dates, IReadOnlyList<Option> Options);

    public sealed record Match(int PollId, IReadOnlyList<int> OptionIds);

    public static IReadOnlyList<Match> Find(string said, IReadOnlyList<Candidate> polls, DateTimeOffset nowUtc)
    {
        var pieces = TypedText.Normalize(said)
            .Split(new[] { " et ", " puis ", " ou bien " }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(p => p.Length > 0).ToList();
        if (pieces.Count == 0) return Array.Empty<Match>();

        var found = new List<Match>();
        foreach (var poll in polls)
        {
            var ids = new List<int>();
            foreach (var piece in pieces)
            {
                if ((poll.Dates ? ByDate(piece, poll.Options, nowUtc) : ByLabel(piece, poll.Options)) is not { } id) break;
                if (!ids.Contains(id)) ids.Add(id);
            }
            if (ids.Count > 0 && pieces.Count == ids.Count) found.Add(new Match(poll.PollId, ids));
        }
        return found;
    }

    // The best tier with one option in it.
    private static int? ByLabel(string piece, IReadOnlyList<Option> options)
    {
        var folded = options.Select(o => (o.Id, Label: TypedText.Normalize(o.Label))).Where(o => o.Label.Length > 0).ToList();
        var words = $" {piece} ";
        foreach (var tier in new Func<string, bool>[]
        {
            label => label == piece,
            label => words.Contains($" {label} ", StringComparison.Ordinal) || $" {label} ".Contains(words, StringComparison.Ordinal),
            // « valo » for « Valorant »: the piece's one word, four letters or more, opening the label.
            label => !piece.Contains(' ') && piece.Length >= 4 && label.StartsWith(piece, StringComparison.Ordinal),
        })
        {
            var hits = folded.Where(o => tier(o.Label)).Select(o => o.Id).Distinct().ToList();
            if (hits.Count == 1) return hits[0];
            if (hits.Count > 1) return null;
        }
        return null;
    }

    private static int? ByDate(string piece, IReadOnlyList<Option> options, DateTimeOffset nowUtc)
    {
        var dated = options.Where(o => o.At is not null).ToList();
        if (ChatRequest.ReadSessionWhen(piece, nowUtc) is not { } when) return null;
        var at = AppTime.ToZoned(when);
        var hasHour = piece.Any(char.IsDigit);
        foreach (var same in new Func<DateTimeOffset, bool>[]
        {
            d => hasHour && d.Date == at.Date && d.Hour == at.Hour && d.Minute == at.Minute,
            d => d.Date == at.Date,
            d => hasHour && d.Hour == at.Hour && d.Minute == at.Minute,
        })
        {
            var hits = dated.Where(o => same(AppTime.ToZoned(o.At!.Value))).Select(o => o.Id).ToList();
            if (hits.Count == 1) return hits[0];
            if (hits.Count > 1) return null;
        }
        return null;
    }
}
