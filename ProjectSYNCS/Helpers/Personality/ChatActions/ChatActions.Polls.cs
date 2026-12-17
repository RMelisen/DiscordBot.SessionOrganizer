using System.Globalization;
using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// « trouve un créneau pour un valo ce week-end » read (<see cref="ChatActions.ReadSlots"/>): the poll's
/// title (« Valo », or a default) and its slots, at least two when she could read them.
/// </summary>
public sealed record SlotsAsk(string Title, IReadOnlyList<DateTimeOffset> Slots);

// Polls asked in chat: a vote on an open one (« je vote pizza »), done at once once it matches an
// option (PollPick); a /when poll (« trouve un créneau… »), offered behind a button.
public static partial class ChatActions
{
    // ---- A vote ----------------------------------------------------------------------------------

    // « je vote pizza », « je vote pour samedi », « mon vote : Valo », « vote LoL pour moi ». The
    // imperative needs « pour moi »: « vote X » alone could be an opinion on X.
    [GeneratedRegex(@"^(?:(?:moi|bon|ok|alors|perso|personnellement|et)\s+)*(?:(?<say>je\s+vote|j\s+vote|je\s+voterais|je\s+vote\s+pour|mon\s+vote\s+(?:c est|ce sera|va a|va pour|pour|est|sera)|mon\s+vote|mets\s+mon\s+vote\s+(?:sur|pour|a))|(?<ask>vote|votes|voter))\s+(?:pour\s+|sur\s+)?(?<x>.+?)(?<me>\s+pour\s+moi)?(?:\s+(?:au|pour le|dans le|sur le|a ce|a ton)\s+(?:sondage|vote))?(?:\s+(?:stp|svp|merci|syncs?|bien sur|evidemment|direct|obviously|of course))*$",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex VoteRegex();

    // What a vote is never for: a person, a question, a refusal.
    private static readonly HashSet<string> NotVoteFirst = new()
    {
        "toi", "moi", "lui", "elle", "eux", "nous", "vous", "pas", "jamais", "quoi", "qui", "quand", "comment", "ou",
        "pourquoi", "combien", "quel", "quelle", "comme", "pareil", "blanc", "nul", "contre", "rien", "personne", "ca",
        "tout", "les", "des", "ce", "cette", "toujours", "souvent", "encore", "c", "trop", "le", "la", "un", "une", "mon", "ma",
        "mes", "ton", "ta", "tes", "son", "sa", "ses", "note", "mort", "mourir", "vote", "voter", "plus",
    };

    /// <summary>« je vote pizza »: what they vote for, folded (« pizza », « samedi et dimanche »), or null.
    /// The caller votes only if it matches an open poll's option (PollPick). Said in passing, a vote
    /// is news (« je vote non » to the room): the statement needs her name, the imperative « pour
    /// moi ». Under a poll's card, <see cref="ReadCardVote"/> reads it without.</summary>
    public static string? ReadVote(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            var text = Fold(content);
            if (VoteRegex().Match(text) is not { Success: true } m) return null;
            if (m.Groups["ask"].Success && !m.Groups["me"].Success) return null;
            if (m.Groups["say"].Success && !NamedRegex().IsMatch(Rating.Normalize(content))) return null;
            var said = m.Groups["x"].Value.Trim();
            if (said.Length == 0 || said.Length > 80 || NotVoteFirst.Contains(said.Split(' ')[0])) return null;
            return said;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    // A vote said under a poll's card: « je vote pizza », « samedi pour moi », « moi c'est Valo »,
    // « plutôt dimanche », « je prends LoL ». Not the option alone: « pizza » under a card may be anything.
    [GeneratedRegex(@"^(?:(?:moi|bon|ok|alors|perso|et)\s+)*(?:je\s+vote|j\s+vote|je\s+voterais|mon\s+vote\s+(?:c est|ce sera|va a|va pour|pour|est)|mon\s+vote|moi\s+c est|moi\s+ce sera|pour\s+moi\s+(?:c est|ce sera)|moi\s+je\s+dis|plutot|je\s+prends|je\s+prend|je\s+choisis|team|ok\s+pour|moi)\s+(?:pour\s+)?(?<x>.+?)(?:\s+(?:stp|svp|merci|syncs?))*$|^(?:vote\s+(?:pour\s+)?)?(?<x>.+?)\s+pour\s+moi(?:\s+(?:stp|svp|merci|syncs?))*$",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex CardVoteRegex();

    private const int MaxCardVoteWords = 5;

    /// <summary>Under a poll's card: what a reply votes for, folded, or null. The caller votes only if
    /// it names that poll's options; otherwise the reply is read as any card reply.</summary>
    public static string? ReadCardVote(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            if (CardVoteRegex().Match(Fold(content)) is not { Success: true } m) return null;
            var said = m.Groups["x"].Value.Trim();
            var words = said.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length is 0 or > MaxCardVoteWords || NotVoteFirst.Contains(words[0])) return null;
            return said;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    // « retire mon vote », « annule mon vote pour pizza », « je vote plus pour samedi ».
    [GeneratedRegex(@"^(?:(?:non|bon|en fait|finalement|attends|oups)\s+)*(?:(?:tu\s+peux|peux\s+tu|tu\s+pourrais)\s+(?:me\s+)?)?(?:(?:annule|retire|enleve|supprime|efface|annuler|retirer|enlever|supprimer|effacer)\s+(?:moi\s+)?mon\s+vote|je\s+(?:retire|enleve|annule)\s+mon\s+vote|je\s+(?:ne\s+)?vote\s+plus)(?:\s+(?:pour|sur|de|du|a|au)\s+(?<x>.+?))?(?:\s+(?:stp|svp|merci|syncs?))*$",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex UnvoteRegex();

    /// <summary>« retire mon vote (pour pizza) »: what to take back, folded (« pizza »), empty for all their
    /// votes on the poll the caller picks, or null when not asked.</summary>
    public static string? ReadUnvote(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            return UnvoteRegex().Match(Fold(content)) is { Success: true } m ? m.Groups["x"].Value.Trim() : null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    // ---- A /when poll ----------------------------------------------------------------------------

    private const string SlotNoun = @"(?:creneau|creneaux|date|dates|soir|soiree|jour|moment|horaire|horaires|dispo|dispos)";

    // « trouve un créneau », « tu peux nous trouver une date ? », « cale une date pour le film »;
    // « lance un sondage de dates », « fais un sondage pour trouver une date ».
    [GeneratedRegex(AskHer + @"(?:trouve|trouver|cherche|chercher|propose|proposer|cale|caler|fixe|fixer|choisis|choisir)(?:\s+(?:nous|moi))?\s+(?:un|une|des|le|la|les)\s+(?:bon\s+|bonne\s+|petit\s+|autre\s+)?" + SlotNoun + @"\b|"
        + AskHer + @"(?:lance|lancer|fais|faire|cree|creer|organise|organiser|ouvre|ouvrir|monte|monter)\s+(?:nous\s+)?(?:un|une|le)\s+(?:petit\s+)?sondage\s+(?:de|des|d|pour les|pour la|pour une|pour un|pour trouver une|pour trouver un|pour choisir une|pour choisir un|pour caler une|pour fixer une|sur les)\s+(?:date|dates|creneau|creneaux|dispo|dispos|disponibilites|jour|soir|soirs|horaire|horaires)\b|"
        + AskHer + @"(?:lance|lancer|fais|faire|cree|creer|ouvre|ouvrir)\s+(?:nous\s+)?(?:un|une|le)\s+(?:petit\s+)?when\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex SlotAskRegex();

    private static bool IsSlotAsk(string text) => SlotAskRegex().IsMatch(text);

    /// <summary>Whether a message asks her for a /when poll (« trouve un créneau… »).</summary>
    public static bool AsksForSlots(string content) =>
        !string.IsNullOrWhiteSpace(content) && content.Length <= MaxLength && Read(content)?.Kind == ChatActionKind.FindSlot;

    // A day she can put in a poll: the weekdays (whole, or ven / sam / dim: « jeu », « mer », « mar »
    // are words), demain, ce soir, with a date after a weekday (« samedi 12 décembre »).
    [GeneratedRegex(@"\b(?<d>lundi|mardi|mercredi|jeudi|vendredi|samedi|dimanche|ven|sam|dim|apres demain|demain|ce soir|aujourd hui)(?:\s+(?<dn>\d{1,2})(?:\s+(?<m>janvier|fevrier|mars|avril|mai|juin|juillet|aout|septembre|octobre|novembre|decembre))?)?\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex SlotDayRegex();

    [GeneratedRegex(@"\b(?<h>[01]?\d|2[0-3])\s*h(?:\s*(?<mi>[0-5]\d))?\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex SlotHourRegex();

    [GeneratedRegex(@"\b(?:apres midi|aprem|aprems)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex AfternoonRegex();

    [GeneratedRegex(@"\bmatin\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex MorningRegex();

    [GeneratedRegex(@"\b(?:ce\s+(?:week\s*end|we|weekend)|le\s+(?:week\s*end|we|weekend)(?:\s+prochain)?|(?:week\s*end|we|weekend)\s+prochain)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex WeekendRegex();

    [GeneratedRegex(@"\b(?:la\s+semaine\s+prochaine|semaine\s+pro)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex NextWeekRegex();

    [GeneratedRegex(@"\b(?:cette\s+semaine|dans\s+la\s+semaine|d\s+ici\s+dimanche)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ThisWeekRegex();

    // The title on the raw text, accents and case kept: what follows « pour », up to a time word.
    // « pour jouer à Valo », « pour se faire un film »: the game or the thing, not the verb.
    [GeneratedRegex(@"\bpour\s+(?:(?:jouer|rejouer|se\s+faire|faire|regarder|voir)\s+(?:à|a|au|aux)?\s*)?(?:(?:un|une|le|la|les|l['’]|notre|nos|des|du)\s*)?(?<t>[\p{L}\p{N}][\p{L}\p{N}'’ -]{0,40}?)(?=\s+(?:ce|cette|ces|la\s+semaine|le\s+week|le\s+we|lundi|mardi|mercredi|jeudi|vendredi|samedi|dimanche|demain|entre|vers|à|a|le\s+soir|en\s+soirée|stp|svp|s'il|merci|syncs?)\b|\s*[,:;?!.(]|\s*$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex SlotTitleRegex();

    // A title that is a time, a person or the poll itself.
    private static readonly HashSet<string> NotSlotTitle = new()
    {
        "semaine", "week", "weekend", "we", "ce", "cette", "demain", "soir", "nous", "moi", "toi", "tout", "tous", "vous",
        "eux", "trouver", "choisir", "caler", "fixer", "savoir", "sondage", "date", "dates", "creneau", "jour", "quand",
        "jouer", "faire", "se", "qu", "que",
        "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche", "aujourd", "ajd", "apres", "ven", "sam", "dim",
        "lun", "mar", "mer", "jeu", "vers", "entre", "le", "la", "les", "un", "une",
    };

    public const string DefaultSlotTitle = "On se fait ça quand ?";
    public const int DefaultSlotMinute = 21 * 60;
    private const int MaxPeriodSlots = 7;

    /// <summary>
    /// The title and the slots of a /when asked in chat, at Paris wall-clock. Slots named (« samedi ou
    /// dimanche à 21h », « ven 20h, sam 21h »: each day at its own hour, else the message's last hour,
    /// else 21h) when two or more are; otherwise a period's evenings: this weekend's Friday to Sunday,
    /// the rest of this week, next week, or the next seven days. Only future ones, at most
    /// <see cref="SessionTime.MaxSlots"/>.
    /// </summary>
    public static SlotsAsk ReadSlots(string content, DateTimeOffset nowUtc)
    {
        var title = DefaultSlotTitle;
        var slots = new SortedSet<DateTimeOffset>();
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return new SlotsAsk(title, Array.Empty<DateTimeOffset>());
        try
        {
            var plain = MarkupRegex().Replace(content, " ");
            // The first « pour » that names something: « un sondage pour trouver une date pour le
            // film » is « film ».
            for (var t = SlotTitleRegex().Match(plain); t.Success; t = SlotTitleRegex().Match(plain, t.Index + 4))
            {
                var said = t.Groups["t"].Value.Trim(' ', '-', '\'', '’');
                var folded = Rating.Normalize(said);
                if (folded.Length < 2 || NotSlotTitle.Contains(folded.Split(' ')[0]) || folded.Contains(" pour ")) continue;
                title = char.ToUpper(said[0], CultureInfo.InvariantCulture) + said[1..];
                break;
            }

            var text = Fold(content);
            // The minute of day: the last hour said, else the part of day said, else 21h.
            var hours = SlotHourRegex().Matches(text);
            int? lastHour = hours.Count > 0 ? MinuteOf(hours[^1]) : null;
            var minute = lastHour
                ?? (AfternoonRegex().IsMatch(text) ? 15 * 60 : MorningRegex().IsMatch(text) ? 10 * 60 : DefaultSlotMinute);

            // Named days, each at the hour after it (before the next day), or the shared minute.
            var days = SlotDayRegex().Matches(text);
            for (var i = 0; i < days.Count; i++)
            {
                var d = days[i];
                var end = i + 1 < days.Count ? days[i + 1].Index : text.Length;
                var own = SlotHourRegex().Match(text[(d.Index + d.Length)..end]);
                // « sam », « ven », « dim » are names too: a day only with its hour.
                if (d.Groups["d"].Length == 3 && !own.Success) continue;
                var at = own.Success ? MinuteOf(own) : minute;
                var spoken = d.Groups["d"].Value + (d.Groups["dn"].Success ? " " + d.Groups["dn"].Value : "")
                             + (d.Groups["m"].Success ? " " + d.Groups["m"].Value : "");
                if (SessionTime.Parse($"{spoken} {at / 60}h{at % 60:D2}", nowUtc) is { } slot) slots.Add(slot);
            }
            if (slots.Count >= 2) return new SlotsAsk(title, slots.Take(SessionTime.MaxSlots).ToList());

            slots.Clear();
            var today = AppTime.ToZoned(nowUtc).Date;
            DateTimeOffset At(DateTime day) => AppTime.AtWallClock(day.AddMinutes(minute)).ToUniversalTime();
            IEnumerable<DateTime> period;
            if (WeekendRegex().IsMatch(text))
            {
                // This coming Friday to Sunday; on a Sunday evening already past, the next ones.
                var friday = today.AddDays(((int)DayOfWeek.Friday - (int)today.DayOfWeek + 7) % 7);
                if (today.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) friday = friday.AddDays(-7);
                period = Enumerable.Range(0, 3).Select(i => friday.AddDays(i));
                if (period.Count(d => At(d) > nowUtc) < 2) period = period.Select(d => d.AddDays(7));
            }
            else if (NextWeekRegex().IsMatch(text))
            {
                var monday = today.AddDays(((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7);
                if (monday == today) monday = monday.AddDays(7);
                period = Enumerable.Range(0, 7).Select(i => monday.AddDays(i));
            }
            else if (ThisWeekRegex().IsMatch(text))
            {
                var toSunday = ((int)DayOfWeek.Sunday - (int)today.DayOfWeek + 7) % 7;
                period = Enumerable.Range(0, toSunday + 1).Select(i => today.AddDays(i));
            }
            else period = Enumerable.Range(0, MaxPeriodSlots + 1).Select(i => today.AddDays(i));

            foreach (var day in period)
                if (At(day) is var at && at > nowUtc && at - nowUtc <= SessionTime.Horizon) slots.Add(at);
            return new SlotsAsk(title, slots.Take(MaxPeriodSlots).ToList());
        }
        catch (RegexMatchTimeoutException)
        {
            return new SlotsAsk(title, Array.Empty<DateTimeOffset>());
        }
    }

    private static int MinuteOf(Match hour) =>
        int.Parse(hour.Groups["h"].Value, CultureInfo.InvariantCulture) * 60
        + (hour.Groups["mi"].Success ? int.Parse(hour.Groups["mi"].Value, CultureInfo.InvariantCulture) : 0);
}
