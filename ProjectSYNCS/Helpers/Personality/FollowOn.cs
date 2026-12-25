using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>What kind of answer a follow-up picks up from. In memory only: free to reorder.</summary>
public enum AnswerTopicKind
{
    /// <summary>Anything said to someone: « pourquoi ? » fits it, « et Luca ? » doesn't.</summary>
    Other,
    /// <summary>« tu m'aimes ? ».</summary>
    Love,
    Opinion,
    Prefer,
    Sides,
    Choice,
    YesNo,
    Ship,
    Blame,
    Stats,
    Session,
}

/// <summary>
/// What one of her answers was about: the subject of an opinion (<see cref="A"/>), the side she took and the one
/// she left (<see cref="A"/>, <see cref="B"/>), a shipped pair, who she blamed. Sides are as written, but « moi »
/// is the asker's tag (<see cref="Side"/>), so that someone else can ask « pourquoi ? » about it.
/// </summary>
public sealed record AnswerTopic(AnswerTopicKind Kind, string A = "", string B = "")
{
    /// <summary>For <see cref="AnswerTopicKind.Stats"/>: which number was asked.</summary>
    public MyStatsTopic Stats { get; init; }

    /// <summary>For <see cref="AnswerTopicKind.Session"/>: the session she spoke of, 0 for none.</summary>
    public int SessionId { get; init; }

    /// <summary>How many « pourquoi ? » she has already answered about it.</summary>
    public int Whys { get; init; }

    public static readonly AnswerTopic Other = new(AnswerTopicKind.Other);

    /// <summary>A side as a topic keeps it: « moi » is whoever said it.</summary>
    public static string Side(string side, ulong askerId) =>
        TypedText.Normalize(side) is "moi" or "moi meme" or "je" ? $"<@{askerId}>" : side;
}

public enum FollowOnKind
{
    /// <summary>« et Luca ? ».</summary>
    And,
    /// <summary>« pourquoi ? ».</summary>
    Why,
}

/// <param name="Subject">Who or what is named, as written; empty for a bare « pourquoi ? ».</param>
/// <param name="Asked">Whether it has its « ? ».</param>
/// <param name="Not">« pourquoi pas Luca ? ».</param>
/// <param name="When">The subject is a day or « la suivante », not a thing.</param>
/// <param name="Comes">« et Luca il vient ? »: only a session has an answer to that.</param>
public sealed record FollowOnAsk(FollowOnKind Kind, string Subject, bool Asked, bool Not = false, bool When = false, bool Comes = false)
{
    /// <summary>
    /// Whether everyone tagged is what is asked about (« et @Luca ? »). Otherwise the message is said to them
    /// (« et toi @Luca ? », « et samedi @Luca ? »), and without her name it isn't for her.
    /// </summary>
    public bool Names(IEnumerable<ulong> tagged) =>
        !When && tagged.All(id => Subject.Contains($"<@{id}>") || Subject.Contains($"<@!{id}>"));
}

/// <summary>What she answers a follow-up with.</summary>
public enum FollowOnAnswer
{
    Opinion,
    RateMe,
    Prefer,
    Sides,
    Choice,
    YesNo,
    Ship,
    BestMatch,
    BlameAlso,
    /// <summary><c>A</c>'s numbers, a person.</summary>
    Stats,
    /// <summary>Whether <c>A</c>, a person, comes; or the session <c>B</c>, a when.</summary>
    Session,
    Why,
    WhyAgain,
}

/// <summary>Where someone stands on a session's list, asked with « et Luca ? ». A no and a silence are the same: not listed.</summary>
public enum RollCall
{
    In,
    Maybe,
    NotListed,
}

public sealed record FollowOnPlan(FollowOnAnswer Answer, string A = "", string B = "")
{
    /// <summary>« et le Plynling de Luca ? »: another number than the one before.</summary>
    public MyStatsTopic? Stats { get; init; }
}

/// <summary>
/// « et Luca ? », « pourquoi ? »: messages that mean nothing alone, read against what she had just answered. Pure:
/// <see cref="Read"/> says whether a message is one, <see cref="Plan"/> what it becomes after a given
/// <see cref="AnswerTopic"/>. ChatterService keeps the topics and words the answer.
/// </summary>
public static partial class FollowOn
{
    // A follow-up is short: past this it is a sentence of its own.
    private const int MaxLength = 120;
    private const int MaxSubjectWords = 5;
    // A shipped side, as ShipAsk reads it.
    private const int MaxSideWords = ShipAsk.MaxSideWords;

    /// <summary>The « pourquoi ? » about one answer she takes seriously; the next one gets a complaint.</summary>
    public const int PatientWhys = 2;

    // « syncs, et Luca ? », « dis syncs, pourquoi ? ».
    [GeneratedRegex(@"^(?:(?:dis|hey|eh|oh|yo)[\s,]+)?syncs?(?=[\s,:!])[\s,:!]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, Opinion.MatchTimeoutMs)]
    private static partial Regex LeadingNameRegex();

    [GeneratedRegex(@"^(?:mdr+|lo+l|ptdr+|xd+|(?:ha){2,}h?|(?:hi){2,}|h+m+|m+h+)$", RegexOptions.CultureInvariant, Opinion.MatchTimeoutMs)]
    private static partial Regex LaughLeadRegex();

    [GeneratedRegex(@"^<@!?(\d+)>$", RegexOptions.CultureInvariant)]
    private static partial Regex MentionRegex();

    // « pourquoi 8/10 ? », « pourquoi pas 10 ? », « comment ça 12 % ? »: the figure she gave.
    [GeneratedRegex(@"^(?:pourquoi|comment ca) (?:pas |que |seulement )?\d+(?: sur)?(?: \d+)?$", RegexOptions.CultureInvariant, Opinion.MatchTimeoutMs)]
    private static partial Regex WhyFigureRegex();

    // « et Luca, il vient ? », « et moi je suis inscrit ? »: what follows the name.
    [GeneratedRegex(@"^(?:(?:il|elle|je) )?(?:vient|viens|joue|participe|(?:est|sera|serai|suis) (?:la|inscrite?|dedans|partante?|chaude?|present|presente))$", RegexOptions.CultureInvariant, Opinion.MatchTimeoutMs)]
    private static partial Regex ComesRegex();

    // « le niveau de Luca », « celui d'Alex »: whose, and which number.
    [GeneratedRegex(@"^(?<what>celui|celle|ceux|celles|niveau|level|lvl|rang|place|classement|xp|solde|cailloux|argent|fortune|stats|plynling)\s+(?:de\s+|d['’]\s*)(?<who>.+)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, Opinion.MatchTimeoutMs)]
    private static partial Regex WhoseRegex();

    [GeneratedRegex(@"(.)\1+", RegexOptions.CultureInvariant)]
    private static partial Regex RunRegex();

    // What may open the message without being part of the question.
    private static readonly HashSet<string> _leads = new()
    {
        "mais", "ok", "okay", "ah", "oh", "eh", "euh", "bon", "bah", "ben", "alors", "hum", "nan", "non", "oui", "ouais", "wow", "super", "genre", "attends", "d accord",
    };
    // What may stand between « et » and its subject: « et avec Luca ? », « et du coup Luca ? ».
    // The accent tells « à » from « a »: « et a dit quoi ? » is a verb.
    private static readonly HashSet<string> _joints = new() { "niveau", "question", "côté", "coté", "face", "sur", "pour", "avec", "contre", "chez", "sinon", "alors", "donc", "genre", "entre", "à", "au", "aux" };
    private static readonly HashSet<string> _tails = new() { "alors", "donc", "aussi", "sinon", "stp", "svp", "hein" };

    // « et la suivante ? », besides what FrenchDate reads as a day.
    private static readonly HashSet<string> _next = new()
    {
        "la suivante", "le suivant", "suivante", "la prochaine", "le prochain", "celle d apres", "celui d apres", "l autre d apres", "apres", "apres ca", "ensuite", "plus tard",
        "la session suivante", "la session d apres", "la prochaine session", "la d apres", "la fois d apres", "la prochaine fois", "la fois prochaine",
    };
    private static readonly HashSet<string> _nextWeek = new() { "la semaine prochaine", "semaine prochaine", "la semaine d apres" };

    // Openings that make it another sentence: « et voilà », « et si on jouait ? », « et ta sœur ? », « et bonne nuit ».
    private static readonly HashSet<string> _notFirst = new()
    {
        "si", "puis", "voila", "encore", "en", "ne", "n", "hop", "bam", "paf", "boum", "toc", "re", "rebelote", "rien", "tout", "toute", "tous", "toutes", "meme", "surtout",
        "pas", "plus", "oui", "non", "merci", "bref", "bon", "bonne", "bonnes", "bons", "joyeux", "joyeuse", "vive", "bravo", "bisous", "merde", "zut", "parce", "autres", "autre",
        "lui", "eux", "leur", "leurs", "ta", "ton", "tes", "votre", "vos", "faire", "apres", "maintenant", "jamais", "toujours", "peut", "sans", "ainsi", "etc", "cetera",
        "bien", "tant", "pan", "vlan", "crac", "dire", "pourtant", "pendant", "deux", "trois",
        "bah", "ben", "beh", "ouais", "ouai", "ouaip", "ouep", "nan", "nope", "yes",
    };
    // Words of a sentence, wherever they are: « et Luca il fait quoi ? », « et Luca est là ? ».
    private static readonly HashSet<string> _sentence = new()
    {
        "je", "j", "tu", "t", "il", "elle", "on", "nous", "vous", "ils", "elles", "c", "ca", "y", "est", "es", "sont", "suis", "etait", "ai", "as", "va", "vas", "vient",
        "que", "qu", "qui", "quoi", "quand", "comment", "pourquoi", "combien", "quel", "quelle", "quels", "quelles", "pas", "autres",
    };
    private static readonly HashSet<string> _notAlone = new() { "la", "le", "les", "un", "une", "ce", "ici", "ces", "cette", "cet" };

    // The whole message, written like every cue (lowercase, no accents, the apostrophe a space), « et » and
    // the leads dropped.
    private static readonly HashSet<string> _whys = new()
    {
        "pourquoi", "pourquoi ca", "pourquoi donc", "pour quoi", "pour quelle raison", "pour quelles raisons", "en quel honneur",
        "c est quoi la raison", "c est quoi tes raisons", "pourquoi tu dis ca", "pourquoi tu penses ca", "pourquoi dis tu ca", "pourquoi tu as dit ca", "pourquoi t as dit ca",
        "qu est ce qui te fait dire ca", "qu est ce qui te fait penser ca", "comment ca", "justifie", "justifie toi", "argumente", "developpe", "explique", "explique toi",
        "explique moi", "tu peux expliquer", "tu peux m expliquer", "tu peux developper", "tu peux justifier", "tu peux argumenter", "t as des arguments", "tu as des arguments",
        "pourquoi cette note", "pourquoi ce score", "pourquoi ce choix", "pourquoi si peu", "pourquoi si bas", "pourquoi si haut", "pourquoi autant", "pourquoi non", "pourquoi oui",
        "pourquoi cette note la", "pourquoi une note pareille", "pourquoi une telle note", "pourquoi pas plus", "pourquoi pas moins", "pourquoi tant", "pourquoi tant de haine",
        "pourquoi pas lui", "pourquoi pas elle", "pourquoi pas eux", "pourquoi celui la", "pourquoi celle la", "pourquoi tu l aimes", "pourquoi tu l aimes pas",
        "pourquoi tu les aimes pas", "pourquoi t aimes pas", "pourquoi tu aimes pas", "donne tes raisons", "donne moi tes raisons", "donne une raison", "donne moi une raison",
        "t as une raison", "tu as une raison", "developpe un peu", "precise", "precise un peu", "tu peux preciser", "sur quelle base", "base sur quoi", "selon quels criteres",
    };
    // Only asked: said, they are something else.
    private static readonly HashSet<string> _whysAsked = new() { "why", "en quoi", "parce que", "des arguments", "tes arguments", "la raison", "tes raisons", "une raison", "mais encore", "c est a dire", "quels criteres" };
    // As it is typed, its runs squeezed (« pourquoiiii »).
    private static readonly HashSet<string> _whyWords = new()
    {
        "pourquoi", "porquoi", "pourqoui", "pouquoi", "purquoi", "pourqoi", "pourquio", "pourqui", "pourkoi", "pourquoa", "pk", "pq", "pkoi",
    };
    // Between « pourquoi » and who it is about: « pourquoi toujours Luca ? », « pourquoi t'aimes pas Luca ? ».
    private static readonly HashSet<string> _whyJoints = new() { "toujours", "encore", "forcement", "justement", "c est", "t aimes", "t adores", "t as mis", "t as choisi" };
    private static readonly HashSet<string> _whyVerbs = new() { "aimes", "adores", "kiffes", "detestes", "hais", "preferes", "choisis", "prends" };
    private static readonly HashSet<string> _them = new() { "lui", "elle", "eux", "elles" };

    /// <summary>The follow-up a message is, or null. Its own meaning, if it has one, is the caller's to check first
    /// (MessageCues.ReadFollowOn).</summary>
    public static FollowOnAsk? Read(string content, ulong selfId, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        try
        {
            var text = FrenchText.OneLine(content);
            if (text.Length > MaxLength) return null;
            text = WithoutHerTag(text, selfId);
            // « et syncs ? » is about her: read before her closing name goes.
            if (TypedText.Normalize(text) is "et syncs" or "et sync") return new FollowOnAsk(FollowOnKind.And, "toi", text.Contains('?'));
            text = LeadingNameRegex().Replace(Opinion.TrimTail(text), "").Trim();

            var asked = text.Contains('?');
            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            while (words.Count > 1 && (_leads.Contains(Plain(words[0])) || LaughLeadRegex().IsMatch(Plain(words[0])))) words.RemoveAt(0);

            return ReadWhy(words, asked) ?? ReadAnd(words, asked, now);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    private static FollowOnAsk? ReadWhy(List<string> words, bool asked)
    {
        var from = words.Count > 1 && Plain(words[0]) == "et" ? 1 : 0;
        var rest = WithoutTails(words.Skip(from).ToList());
        // « dis pourquoi », « dis-moi pourquoi ».
        var told = rest.FindIndex(IsWhyWord);
        if (told is 1 or 2 && Plain(string.Join(' ', rest.Take(told))) is "dis" or "dis moi") rest.RemoveRange(0, told);
        if (rest.Count == 0) return null;
        if (IsWhyWord(rest[0])) rest[0] = "pourquoi";

        var bare = new FollowOnAsk(FollowOnKind.Why, "", asked);
        var said = TypedText.Normalize(string.Join(' ', rest));
        // A tag is digits too, once flattened: « pourquoi @Luca ? » is no figure.
        var figure = WhyFigureRegex().IsMatch(said) && !rest.Exists(w => w.StartsWith("<@", StringComparison.Ordinal));
        if (_whys.Contains(said) || asked && _whysAsked.Contains(said) || figure) return bare;
        if (rest[0] != "pourquoi") return null;

        rest.RemoveAt(0);
        var not = rest.Count > 1 && Plain(rest[0]) == "pas";
        if (not) rest.RemoveAt(0);
        while (rest.Count > 1)
        {
            var taken = _whyJoints.Contains(Plain(rest[0])) ? 1
                : _whyJoints.Contains($"{Plain(rest[0])} {Plain(rest[1])}") || Plain(rest[0]) == "tu" && _whyVerbs.Contains(Plain(rest[1])) ? 2
                : 0;
            if (taken == 0) break;
            rest.RemoveRange(0, taken);
            if (rest.Count > 1 && Plain(rest[0]) == "pas") rest.RemoveAt(0);
        }
        if (rest.Count == 1 && _them.Contains(Plain(rest[0]))) return bare;
        return Subject(rest) is { } subject ? new FollowOnAsk(FollowOnKind.Why, subject, asked, not) : null;
    }

    private static bool IsWhyWord(string word) => _whyWords.Contains(RunRegex().Replace(Plain(word), "$1"));

    private static FollowOnAsk? ReadAnd(List<string> words, bool asked, DateTimeOffset now)
    {
        if (words.Count < 2 || Plain(words[0]) != "et") return null;
        var rest = words.Skip(1).ToList();
        while (rest.Count > 0)
        {
            if (rest.Count > 1 && Plain(rest[0]) == "du" && Plain(rest[1]) == "coup") rest.RemoveRange(0, 2);
            else if (IsWhen(rest, now)) break;   // « et alors demain ? »
            else if (_joints.Contains(rest[0].Trim(',').ToLowerInvariant())) rest.RemoveAt(0);
            else break;
        }
        rest = WithoutTails(rest);
        if (rest.Count == 0) return null;
        if (IsWhen(rest, now)) return new FollowOnAsk(FollowOnKind.And, Bare(rest), asked, When: true);
        for (var at = 1; at < rest.Count; at++)
            if (ComesRegex().IsMatch(TypedText.Normalize(string.Join(' ', rest.Skip(at)))))
                return Subject(rest.Take(at).ToList()) is { } who ? new FollowOnAsk(FollowOnKind.And, who, asked, Comes: true) : null;
        return Subject(rest) is { } subject ? new FollowOnAsk(FollowOnKind.And, subject, asked) : null;
    }

    // A name or a thing, as /rate would be typed; null when the words are a sentence, or two of them.
    private static string? Subject(List<string> words)
    {
        if (words.Count == 0 || words.SkipLast(1).Any(w => w[^1] is ',' or ';' or ':' or '!' or '?')) return null;
        // « et Luca a dit quoi ? »: « a » unaccented is the verb.
        if (words.Skip(1).Any(w => w is "a" or "A")) return null;
        if (Opinion.Clean(Bare(words)) is not { } subject) return null;

        var said = words.Select(w => MentionRegex().IsMatch(w.TrimEnd('?', '!', '.', '…')) ? "@" : w).SelectMany(w => w == "@" ? [w] : TypedText.Words(w)).ToList();
        while (said.Count > 1 && said[0] is "le" or "la" or "les" or "l" or "de" or "du" or "des" or "un" or "une" or "d") said.RemoveAt(0);
        if (said.Count is 0 or > MaxSubjectWords || _notFirst.Contains(said[0]) || said.Any(_sentence.Contains)) return null;
        if (said.Count == 1 && _notAlone.Contains(said[0])) return null;
        // « et Papa et Tata ? » is a pair; more is a list or a chant.
        if (said.Count(w => w == "et") > 1) return null;
        return subject;
    }

    private static bool IsWhen(List<string> words, DateTimeOffset now)
    {
        var said = Bare(words);
        var plain = TypedText.Normalize(said);
        return _next.Contains(plain) || _nextWeek.Contains(plain) || FrenchDate.Parse(said, now, 21, 21) is not null;
    }

    private static string Bare(List<string> words) => string.Join(' ', words).TrimEnd('?', '!', '.', '…', ' ', ',');

    private static List<string> WithoutTails(List<string> words)
    {
        while (words.Count > 0)
        {
            if (words.Count > 1 && Plain(words[^2]) == "du" && Plain(words[^1]) == "coup") words.RemoveRange(words.Count - 2, 2);
            else if (words[^1].All(char.IsPunctuation) || _tails.Contains(Plain(words[^1]))) words.RemoveAt(words.Count - 1);
            // « pourquoi lol » laughs, « et LoL ? » and « pourquoi pas LoL ? » name the game.
            else if (words.Count > 1 && Plain(words[^2]) != "pas" && LaughLeadRegex().IsMatch(Plain(words[^1]))) words.RemoveAt(words.Count - 1);
            else break;
        }
        return words;
    }

    private static string Plain(string word) => TypedText.Normalize(word);

    // Her tag at either end calls her; right after « et » it is her: « et @SYNCS ? » is « et toi ? ».
    private static string WithoutHerTag(string text, ulong selfId)
    {
        var tag = $"<@{selfId}>";
        text = text.Replace($"<@!{selfId}>", tag);
        while (text.StartsWith(tag, StringComparison.Ordinal)) text = text[tag.Length..].TrimStart(' ', ',', ':');
        var said = text.TrimEnd('?', '!', '.', '…', ' ');
        // « et @SYNCS et Luca ? »: in the middle, she is one of them.
        if (!said.EndsWith(tag, StringComparison.Ordinal)) return text.Replace(tag, "toi");
        var before = said[..^tag.Length].TrimEnd(' ', ',');
        return (Plain(before.Split(' ')[^1]) is "et" or "avec" or "contre" or "pour" or "pourquoi" or "pas" && Plain(before) != "pourquoi" ? before + " toi" : before)
               + text[said.Length..];
    }

    // ---- What it becomes ------------------------------------------------------------------------

    /// <summary>
    /// What a follow-up asks for after an answer about <paramref name="topic"/>, or null when it doesn't pick it up.
    /// <paramref name="member"/> is the member a tag or a typed name means, null for none or several.
    /// </summary>
    public static FollowOnPlan? Plan(FollowOnAsk ask, AnswerTopic topic, ulong askerId, Func<string, ulong?> member)
    {
        var why = new FollowOnPlan(topic.Whys >= PatientWhys ? FollowOnAnswer.WhyAgain : FollowOnAnswer.Why);
        ulong? Who(string side) =>
            AnswerTopic.Side(side, askerId) is var s && MentionRegex().Match(s) is { Success: true } m && ulong.TryParse(m.Groups[1].Value, out var id) ? id : member(s);
        bool Same(string a, string b) =>
            b.Length > 0 && (Who(a) is { } x && Who(b) is { } y ? x == y : TypedText.Normalize(a) == TypedText.Normalize(b));

        if (ask.Kind == FollowOnKind.Why)
        {
            if (ask.Subject.Length == 0) return why;
            var about = ask.Not
                ? topic.Kind is AnswerTopicKind.Prefer or AnswerTopicKind.Sides or AnswerTopicKind.Choice && Same(ask.Subject, topic.B)
                : Same(ask.Subject, topic.A) || topic.Kind == AnswerTopicKind.Ship && Same(ask.Subject, topic.B);
            return about ? why : null;
        }

        var subject = AnswerTopic.Side(ask.Subject, askerId);
        var me = Who(ask.Subject) == askerId;
        var her = TypedText.Normalize(subject) is "toi" or "toi meme";
        // One she has already ruled on: she stands by it.
        var ruled = Same(ask.Subject, topic.A) || Same(ask.Subject, topic.B);
        var pair = PairOf(ask.Subject);

        if (ask.Comes && topic.Kind != AnswerTopicKind.Session) return null;
        // A day only fits a yes or no, or the schedule.
        if (topic.Kind == AnswerTopicKind.YesNo) return new FollowOnPlan(FollowOnAnswer.YesNo);
        if (ask.When) return topic.Kind == AnswerTopicKind.Session ? new FollowOnPlan(FollowOnAnswer.Session, B: ask.Subject) : null;
        // « et moi et Sandra ? »: the same question, with two new sides.
        if (pair is var (first, second) && topic.Kind is AnswerTopicKind.Ship or AnswerTopicKind.Prefer or AnswerTopicKind.Sides or AnswerTopicKind.Choice)
            return new FollowOnPlan(topic.Kind switch
            {
                AnswerTopicKind.Ship => FollowOnAnswer.Ship,
                AnswerTopicKind.Prefer => FollowOnAnswer.Prefer,
                AnswerTopicKind.Sides => FollowOnAnswer.Sides,
                _ => FollowOnAnswer.Choice,
            }, AnswerTopic.Side(first, askerId), AnswerTopic.Side(second, askerId));
        if (TypedText.Words(ask.Subject).Contains("et")) return null;

        return topic.Kind switch
        {
            AnswerTopicKind.Opinion => me ? new FollowOnPlan(FollowOnAnswer.RateMe) : new FollowOnPlan(FollowOnAnswer.Opinion, subject),
            AnswerTopicKind.Love => me ? null : new FollowOnPlan(FollowOnAnswer.Opinion, subject),
            AnswerTopicKind.Prefer => ruled ? why : new FollowOnPlan(FollowOnAnswer.Prefer, topic.A, subject),
            AnswerTopicKind.Sides => ruled ? why : new FollowOnPlan(FollowOnAnswer.Sides, topic.A, subject),
            AnswerTopicKind.Choice => ruled ? why : new FollowOnPlan(FollowOnAnswer.Choice, topic.A, subject),
            // « et moi ? » after someone else's ship, or their own: who for them, then.
            AnswerTopicKind.Ship when me => new FollowOnPlan(FollowOnAnswer.BestMatch),
            AnswerTopicKind.Ship when ruled => why,
            AnswerTopicKind.Ship when TypedText.Words(subject).Count <= MaxSideWords =>
                new FollowOnPlan(FollowOnAnswer.Ship, Who(topic.B) == askerId && Who(topic.A) != askerId ? topic.B : topic.A, subject),
            AnswerTopicKind.Blame => her ? null : ruled ? why : new FollowOnPlan(FollowOnAnswer.BlameAlso, subject),
            AnswerTopicKind.Stats when WhoseRegex().Match(subject) is { Success: true } whose =>
                new FollowOnPlan(FollowOnAnswer.Stats, AnswerTopic.Side(whose.Groups["who"].Value.Trim(), askerId)) { Stats = NumberOf(whose.Groups["what"].Value) },
            AnswerTopicKind.Stats => her ? null : new FollowOnPlan(FollowOnAnswer.Stats, subject),
            AnswerTopicKind.Session => her ? null : new FollowOnPlan(FollowOnAnswer.Session, subject),
            _ => null,
        };
    }

    // « celui de Luca » is the number already asked.
    private static MyStatsTopic? NumberOf(string what) => what.ToLowerInvariant() switch
    {
        "niveau" or "level" or "lvl" or "rang" or "place" or "classement" or "xp" => MyStatsTopic.Level,
        "solde" or "cailloux" or "argent" or "fortune" => MyStatsTopic.Balance,
        "plynling" => MyStatsTopic.Plynling,
        "stats" => MyStatsTopic.All,
        _ => null,
    };

    // « Papa et Tata »: two new sides.
    private static (string A, string B)? PairOf(string subject)
    {
        var words = subject.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        var at = words.FindIndex(w => Plain(w) is "et" or "avec" or "x");
        if (at <= 0 || at > MaxSideWords || words.Count - at - 1 is 0 or > MaxSideWords) return null;
        return Opinion.Clean(string.Join(' ', words.Take(at))) is { } a && Opinion.Clean(string.Join(' ', words.Skip(at + 1))) is { } b ? (a, b) : null;
    }

    /// <summary>
    /// Which session « et samedi ? » or « et la suivante ? » means, after she spoke of the one numbered
    /// <paramref name="from"/>: the first on that day, or the one after it. Null for none.
    /// </summary>
    /// <param name="sessions">What is coming, soonest first.</param>
    public static int? SessionAt(IReadOnlyList<(int Id, DateTimeOffset At)> sessions, int from, string when, DateTimeOffset now)
    {
        var said = TypedText.Normalize(when);
        if (_next.Contains(said))
        {
            var next = sessions.ToList().FindIndex(s => s.Id == from) + 1;
            return next < sessions.Count ? sessions[next].Id : null;
        }

        var today = AppTime.ToZoned(now).Date;
        var nextMonday = today.AddDays(7 - ((int)today.DayOfWeek + 6) % 7);
        bool Fits(DateTimeOffset at) =>
            _nextWeek.Contains(said) ? AppTime.ToZoned(at).Date is var date && date >= nextMonday && date < nextMonday.AddDays(7)
            : said.Replace(" ", "").Contains("weekend")
                ? AppTime.ToZoned(at).DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday && at - now < TimeSpan.FromDays(7)
                : FrenchDate.Parse(when, now, 21, 21) is { } day && AppTime.DayKey(day) == AppTime.DayKey(at);
        return sessions.Where(s => Fits(s.At)).Select(s => (int?)s.Id).FirstOrDefault();
    }
}
