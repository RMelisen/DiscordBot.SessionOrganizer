using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>What a chat action asks (<see cref="ChatActions.Read"/>).</summary>
public enum ChatActionKind
{
    // A session answer, the asker's own: « inscris-moi samedi », « je viens pas ce soir ».
    Join,
    Maybe,
    Decline,
    // The asker's reminders: « mes rappels ? », « annule mon rappel », « décale mon rappel à 19h ».
    ListReminders,
    CancelReminder,
    MoveReminder,
    // A session the asker organises: « décale la session de samedi à 22h », « annule la session ».
    MoveSession,
    CancelSession,
    // « quiz ! », « pose-nous une question de quiz »: counted and answered under RequestTopic.Quiz.
    Quiz,
    // « annule ça », « reviens en arrière »: her last chat action for them, taken back (ChatActions.Undo).
    Undo,
    // « mon daily », « je récupère mes cailloux du jour »: /daily, claimed at once.
    Daily,
    // « je vote pizza », « mon vote : samedi »: a vote on an open poll (ReadVote).
    Vote,
    // « trouve un créneau pour un valo cette semaine »: a /when poll, offered (ReadSlots).
    FindSlot,
    // « donne 50 cailloux à @Luca »: /pay, offered (ReadPay).
    Pay,
    // « je défie @Luca au morpion », « lance un qui a dit ça »: an /arcade game, offered (ReadChallenge).
    Challenge,
}

/// <summary>
/// A chat action read: its kind, and for a reminder which one (<see cref="Last"/>: « mon dernier
/// rappel », the one set last; <see cref="All"/>: « tous mes rappels »). The rest (which session,
/// what time) is read from the whole message by the caller (SessionPick, ReminderTime).
/// <see cref="ByTitle"/>: the session is named only by the words after the verb (« ajoute-moi au
/// valo », « décale le valo à 22h »), so the caller acts only if they match a session's title.
/// </summary>
public sealed record ChatActionAsk(ChatActionKind Kind, bool Last = false, bool All = false, bool ByTitle = false);

/// <summary>
/// Things asked of her in chat that act on what already exists, pure: a session answer, the asker's
/// reminders, a session they organise; and, in the other files of this folder, taking back her last
/// action (Undo), the cailloux (Economy: /daily, /pay), polls (Polls: a vote, a /when) and games
/// (Games: an /arcade challenge, the leaderboard asked). Read on the folded text (<see cref="TypedText.Normalize"/>: no
/// accents, no case, « inscris-moi » is « inscris moi »), tags dropped. Statements need something
/// that names a session (a session word or a day): « je viens » alone, « je viens de manger » are
/// nothing. The caller checks it was said to her.
/// </summary>
public static partial class ChatActions
{
    public const int MaxLength = 300;


    [GeneratedRegex(@"<(?:@[!&]?|#|a?:\w+:)\d+>", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex MarkupRegex();

    // Her name as an address, at either end.
    [GeneratedRegex(@"^(?:(?:hey|eh|oh|yo|allez|bon|alors|ok|ah|dis)\s+)?syncs?\b\s*|\s*\bsyncs?$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex AddressRegex();

    // What names a session: its nouns, a day, « ce soir ».
    [GeneratedRegex(@"\b(?:session|sessions|soiree|partie|game|seance|sortie|event|evenement|rdv|film|ce soir|demain|apres demain|aujourd hui|ajd|ce week end|ce we|lundi|mardi|mercredi|jeudi|vendredi|samedi|dimanche|\d{1,2}h\d{0,2})\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex SessionMentionRegex();

    // « mets-moi en peut-être », « je viendrai peut-être samedi », « je sais pas si je viens ».
    [GeneratedRegex(@"\b(?:(?:mets|met|mettre|note|noter|inscris|inscrit|marque)\s+moi\s+(?:en|comme|dans les)\s+peut\s*etre|m\s+(?:mettre|noter)\s+(?:en|comme)\s+peut\s*etre|je\s+(?:viens|viendrai|serai la|participe|participerai)\s+peut\s*etre|peut\s*etre\s+que\s+je\s+(?:viens|viendrai|serai la)|je\s+sais\s+pas\s+(?:encore\s+)?si\s+je\s+(?:viens|viendrai|peux venir|pourrai venir|serai la))\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex MaybeRegex();

    // Asks by themselves: « désinscris-moi », « je me désinscris », « tu peux me désinscrire ».
    [GeneratedRegex(@"\b(?:(?:desinscris|desinscrit|desinscrire|desinscrivez)\s+moi|(?:je\s+)?me\s+desinscri(?:s|t|re)|m\s+enlever\s+(?=de|du|des)|(?:annule|annuler|retire|retirer|enleve|enlever|supprime)\s+mon\s+inscription|j\s+annule\s+mon\s+inscription)\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex DeclineExplicitRegex();

    // « retire-moi de la session », « je viens pas », « je pourrai pas venir », « je peux pas ce soir »,
    // « compte pas sur moi »: with a session named.
    [GeneratedRegex(@"\b(?:(?:retire|enleve|sors|vire|raye)\s+moi\s+(?=de|du|des)|me\s+(?:retirer|enlever|sortir)\s+(?=de|du|des)|je\s+(?:ne\s+|n\s+)?(?:viens|viendrai|serai|participe|participerai|pourrai venir|peux venir|vais venir|vais pas venir)\s+(?:pas|plus)\b|je\s+(?:ne\s+|n\s+)?(?:pourrai|peux|pourrais)\s+pas(?:\s+(?:venir|etre la|y aller|participer))?(?=\s+(?:venir|ce soir|demain|apres demain|aujourd hui|ajd|ce week end|ce we|lundi|mardi|mercredi|jeudi|vendredi|samedi|dimanche|a la|au|aux|pour|finalement|cette fois)\b|\s*$)|compte[sz]?\s+pas\s+sur\s+moi|je\s+(?:ne\s+|n\s+)?serai\s+pas\s+la|je\s+passe\s+mon\s+tour|je\s+(?:me\s+)?desiste)",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex DeclineRegex();

    // Asks by themselves: « inscris-moi », « tu peux m'inscrire », « je m'inscris ».
    [GeneratedRegex(@"\b(?:(?:inscris|inscrit|inscrire|inscrivez)\s+moi|m\s+inscrire|je\s+m\s+inscri[st])\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex JoinExplicitRegex();

    // « compte sur moi (samedi) »: with a day or a session's noun only (« pour le gâteau » is not one).
    [GeneratedRegex(@"\bcompte[sz]?\s+sur\s+moi\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex CountOnMeRegex();

    // « ajoute-moi au… », « mets-moi dans la soirée de samedi », « tu peux m'ajouter à… »:
    // asks, with a session named.
    [GeneratedRegex(@"\b(?:(?:ajoute|rajoute|mets|met|note|marque)\s+moi(?=\s+(?:a|au|aux|dans|pour)\b)|m\s+(?:ajouter|rajouter|mettre|noter)(?=\s+(?:a|au|aux|dans|pour)\b))\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex AddMeRegex();

    // « je viens », « je serai là », « j'en suis », « je serai de la partie »: statements, with a
    // session named and her name.
    [GeneratedRegex(@"\b(?:je\s+(?:viens|viendrai|serai la|suis la|participe|participerai|(?:suis|serai) (?:chaud|chaude|partant|partante|dispo|de la partie|in|present|presente))\b|j\s+en\s+(?:suis|serai)\b)(?!\s+(?:de|d|pas|plus|un|une|en|comme)\b)",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex JoinRegex();

    // What follows a verb that may name a session by its title: « au valo », « à la soirée Valo »,
    // « pour le lethal ». Not a person or a thing she can't hold (« pour toi », « sur steam »).
    [GeneratedRegex(@"^\s*(?:a\s+la|a\s+l|au|aux|a|pour\s+la|pour\s+le|pour\s+les|pour|de\s+la|du|des|de|dans\s+la|dans\s+le|dans)\s+(?:(?:la|le|les|l|ce|cette|notre)\s+)?(?<w>[a-z0-9]{3,})",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TargetRegex();

    private static readonly HashSet<string> NotTarget = new()
    {
        "toi", "moi", "vous", "nous", "lui", "eux", "elle", "elles", "rien", "tout", "tous", "personne", "liste",
        "groupe", "serveur", "steam", "discord", "fois", "suite", "coup", "moment", "temps",
    };

    // Her name, anywhere (the address is folded away from the text the cues read).
    [GeneratedRegex(@"\bsyncs?\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex NamedRegex();

    // « mes rappels ? », « montre mes rappels », « c'est quoi mes rappels », « j'ai quoi comme rappels »,
    // « t'as des rappels pour moi ? », « quels rappels j'ai ? ».
    [GeneratedRegex(@"^(?:et\s+)?mes\s+rappels$|\b(?:montre|montrer|liste|lister|affiche|afficher|donne|donner|envoie|envoyer|redonne|rappelle)\s+(?:moi\s+)?(?:la\s+liste\s+(?:de\s+)?)?mes\s+rappels\b|\b(?:c est quoi|quels sont|quel est|j ai quoi comme|t as quoi comme|tu as quoi comme|j ai combien de|combien j ai de|combien de|combien d|j ai des|est ce que j ai des|t as des|tu as des|il me reste des|j ai encore des)\s+(?:mes\s+|mon\s+)?rappels?\b|\bquels?\s+rappels?\s+(?:j ai|t as pour moi|tu as pour moi|il me reste)\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ListRemindersRegex();

    [GeneratedRegex(@"\b(?:annule|supprime|efface|retire|enleve|oublie|vire|degage|laisse tomber|plus besoin|" + AskHer + @"(?:annuler|supprimer|effacer|retirer|enlever|oublier|virer))\s+(?:moi\s+|de\s+|d\s+|du\s+)?(?<all>tous\s+mes|tout\s+mes|tous\s+les|mes|les)?(?:le|mon|ce|ton|ta|cette|la)?\s*(?:(?<last>dernier|derniere)\s+|prochain\s+)?rappels?\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex CancelReminderRegex();

    [GeneratedRegex(@"\b(?:decale|repousse|reporte|deplace|change|avance|recule|retarde|bouge|mets|met|change l heure de|" + AskHer + @"(?:decaler|repousser|reporter|deplacer|changer|avancer|reculer|retarder|bouger|mettre|changer l heure de))\s+(?:moi\s+)?(?:le|mon|ce|ton)\s+(?:(?<last>dernier)\s+|prochain\s+)?rappel\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex MoveReminderRegex();

    // An infinitive is hers only when asked of her (« tu peux décaler… »): « on peut décaler la
    // session », « je vais annuler mon rappel » are said to others, or news.
    // Straight after her name (« syncs, décaler la session… ») is hers too.
    private const string AskHer = @"(?:(?:tu\s+peux|peux\s+tu|tu\s+pourrais|pourrais\s+tu|tu\s+veux\s+bien|tu\s+voudrais\s+bien)\s+(?:me\s+|nous\s+)?|^)";

    private const string SessionNoun = @"(?:session|soiree|partie|game|seance|sortie|event|rdv)";
    private const string CancelVerb = @"(?:annule|anule|supprime|efface|" + AskHer + @"(?:annuler|supprimer|effacer))";
    private const string MoveVerb = @"(?:decale|repousse|reporte|deplace|avance|recule|retarde|bouge|change l heure de|change la date de|"
        + AskHer + @"(?:decaler|repousser|reporter|deplacer|avancer|reculer|retarder|bouger|changer l heure de|changer la date de))";

    [GeneratedRegex(@"\b" + CancelVerb + @"\s+(?:la|ma|cette|notre|le|mon|ce)\s+(?:petite\s+)?" + SessionNoun + @"\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex CancelSessionRegex();

    [GeneratedRegex(@"\b" + MoveVerb + @"\s+(?:la|ma|cette|notre|le|mon|ce)\s+(?:petite\s+)?" + SessionNoun + @"\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex MoveSessionRegex();

    // « annule le valo de ce soir », « décale le lethal à 22h »: a session by its title (ByTitle).
    [GeneratedRegex(@"\b" + CancelVerb + @"\s+(?:la|le|l|ma|mon|notre|nos|les)\s+(?<w>[a-z0-9]{3,})\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex CancelTitledRegex();

    [GeneratedRegex(@"\b" + MoveVerb + @"\s+(?:la|le|l|ma|mon|notre|nos|les)\s+(?<w>[a-z0-9]{3,})\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex MoveTitledRegex();

    // What « annule le X » is about when it isn't a session.
    private static readonly HashSet<string> NotSession = new()
    {
        "rappel", "rappels", "vote", "votes", "sondage", "sondages", "appel", "giveaway", "tirage", "quiz", "message",
        "messages", "commande", "reunion", "abonnement", "truc", "musique", "son", "video", "chanson", "mute", "ban",
        "timeout", "derniere", "dernier", "tout", "action", "pari", "mise", "achat", "dodo", "sieste",
    };

    // « quiz ! », « un quiz ? », « lance / pose-nous un quiz », « une question de quiz », « on peut avoir
    // un quiz ? », « c'est l'heure du quiz ».
    [GeneratedRegex(@"^(?:et\s+)?(?:un|une|le|petit|petite|\s)*(?:quiz|question de quiz|question quiz)(?:\s+(?:stp|svp|please|steuplait|maintenant|vite))*$|\b(?:lance|fais|pose|donne|balance|envoie|sors)(?:\s+(?:nous|moi))?\s+(?:un|une|le|ton|ta|nous un|nous une)\s+(?:petit\s+|petite\s+|nouveau\s+|nouvelle\s+|autre\s+)?(?:quiz|question de quiz|question quiz)\b|\b(?:on peut|je peux|on pourrait|tu peux|tu pourrais|t as pas)\s+(?:nous\s+|me\s+)?(?:avoir|faire|lancer|poser|donner|sortir)\s+(?:un|une)\s+(?:petit\s+|petite\s+|autre\s+)?(?:quiz|question de quiz)\b|\bc est l heure du quiz\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex QuizRegex();

    // ---- A giveaway asked for ---------------------------------------------------------------------

    // /giveaway create's lengths, in minutes: what was said is rounded to the nearest.
    public static readonly int[] GiveawayMinutes = [10, 30, 60, 360, 720, 1440, 2880, 10080];
    public const int MaxGiveawayWinners = 10;

    // « pendant 2h », « sur 24h », « pour une semaine », « 1 jour », « 30 min ».
    [GeneratedRegex(@"\b(?:pendant|sur|pour|durant|de|d|dans)?\s*(?<n>\d{1,3}|une|un|deux|trois)\s*(?<u>h|heures?|min|mn|minutes?|j|jours?|semaines?)\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex GiveawayLengthRegex();

    // « 2 gagnants », « trois gagnants ».
    [GeneratedRegex(@"\b(?<n>\d{1,2}|deux|trois|quatre|cinq)\s+gagnant(?:e)?s?\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex GiveawayWinnersRegex();

    // The prize: after « : », or after the giveaway word and « pour / de / d' / avec à gagner ».
    [GeneratedRegex(@"(?:giveaway|tirage(?:\s+au\s+sort)?|concours|loterie|tombola)\s*(?::\s*|\s+(?:pour\s+gagner|pour|de|d['’]|avec|à\s+gagner\s*:?)\s*)(?<prize>.+)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline, matchTimeoutMilliseconds: 200)]
    private static partial Regex GiveawayPrizeRegex();

    [GeneratedRegex(@"\s*(?:,|\bet\b)?\s*(?:pendant|sur|durant|pour|dans)?\s*(?:\d{1,3}|une|un|deux|trois)\s*(?:h|heures?|min|mn|minutes?|j|jours?|semaines?)\b|\s*(?:,|\bet\b|avec)?\s*(?:\d{1,2}|deux|trois|quatre|cinq)\s+gagnant(?:e)?s?\b|[\s,]*(?:stp|svp|s['’ ]il te pla[iî]t|merci|syncs?)?[\s!?.]*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex GiveawayNoiseRegex();

    [GeneratedRegex(@"\b(?:giveaway|tirage|concours|loterie|tombola)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex GiveawayWordRegex();

    [GeneratedRegex(@"(?<!\d)\s*:\s*(?!\d)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ColonRegex();

    // A link left in front once the length and winners are gone (« avec 3 gagnants pour un jeu »).
    [GeneratedRegex(@"^(?:(?:pour\s+gagner|pour|de|d['’]|avec|à\s+gagner|et)\s*)+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex PrizeLeadRegex();

    private static int Count(string n) => n switch
    {
        "une" or "un" => 1, "deux" => 2, "trois" => 3, "quatre" => 4, "cinq" => 5, var digits => int.Parse(digits),
    };

    /// <summary>
    /// « lance un giveaway : un jeu Steam, pendant 24h, 2 gagnants »: the prize as written, the length
    /// rounded to /giveaway create's nearest choice (an hour when unsaid), the winners (one when
    /// unsaid). Null without a prize.
    /// </summary>
    public static (string Prize, int Minutes, int Winners)? ReadGiveaway(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            var plain = MarkupRegex().Replace(content, " ");
            // After a colon (not between digits) when one follows the giveaway word, else after its link.
            string written;
            if (GiveawayWordRegex().Match(plain) is { Success: true } word
                && ColonRegex().Match(plain, word.Index) is { Success: true } colon)
                written = plain[(colon.Index + colon.Length)..];
            else if (GiveawayPrizeRegex().Match(plain) is { Success: true } p)
                written = p.Groups["prize"].Value;
            else return null;
            var prize = GiveawayNoiseRegex().Replace(written, " ").Trim(' ', ',', '.', '!', '?', ':', '-');
            prize = PrizeLeadRegex().Replace(prize, "").Trim(' ', ',', '.', '!', '?', ':', '-');
            if (prize.Length is < 2 or > InputCaps.Prize) return null;

            var folded = TypedText.Normalize(content);
            var minutes = 60;
            if (GiveawayLengthRegex().Match(folded) is { Success: true } len)
            {
                var n = Count(len.Groups["n"].Value);
                var unit = len.Groups["u"].Value;
                var said = unit.StartsWith('s') ? n * 10080 : unit.StartsWith('j') ? n * 1440
                    : unit.StartsWith('h') ? n * 60 : n;
                minutes = GiveawayMinutes.MinBy(m => Math.Abs(m - said));
            }
            var winners = GiveawayWinnersRegex().Match(folded) is { Success: true } w
                ? Math.Clamp(Count(w.Groups["n"].Value), 1, MaxGiveawayWinners)
                : 1;
            return (prize, minutes, winners);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    // ---- Which of their reminders -----------------------------------------------------------------

    public sealed record PendingReminder(int Id, string Text, DateTimeOffset DueAt, DateTimeOffset CreatedAt);

    // Words that say nothing about which reminder.
    private static readonly HashSet<string> ReminderStops = new()
    {
        "annule", "supprime", "efface", "retire", "enleve", "oublie", "decale", "repousse", "reporte", "deplace",
        "change", "avance", "recule", "retarde", "bouge", "rappel", "rappels", "dernier", "derniere", "prochain",
        "syncs", "sync", "merci", "stp", "svp", "pour", "avec", "dans", "demain", "minutes", "heure", "heures",
        "plus", "tard", "celui", "celle", "mettre", "acheter", "faire", "cette", "mais",
    };

    /// <summary>
    /// The reminder a « annule / décale mon rappel … » means, among theirs: the one set last for
    /// « dernier », the one whose text shares the most words with the message (four letters at least),
    /// the one at the time or on the day it names (« celui de 18h »), or the only one. Null: none, or they can't be told apart (the caller sends the list).
    /// </summary>
    public static int? PickReminder(string content, IReadOnlyList<PendingReminder> pending, bool last, DateTimeOffset nowUtc)
    {
        if (pending.Count == 0) return null;
        if (last) return pending.MaxBy(r => r.CreatedAt)!.Id;

        var words = Fold(content).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 4 && !ReminderStops.Contains(w)).ToHashSet();
        if (words.Count > 0)
        {
            var scored = pending
                .Select(r => (r.Id, Score: TypedText.Normalize(r.Text).Split(' ').Distinct().Count(words.Contains)))
                .Where(x => x.Score > 0).OrderByDescending(x => x.Score).ToList();
            if (scored.Count == 1 || (scored.Count > 1 && scored[0].Score > scored[1].Score)) return scored[0].Id;
            if (scored.Count > 1) return null;
        }

        // « le rappel de 18h », « celui de demain »: its time, then its day, then its hour on any day.
        if (ChatRequest.ReadSessionWhen(content, nowUtc) is { } when)
        {
            var at = AppTime.ToZoned(when);
            foreach (var same in new Func<DateTimeOffset, bool>[]
            {
                d => d.Date == at.Date && d.Hour == at.Hour && d.Minute == at.Minute,
                d => d.Date == at.Date,
                d => d.Hour == at.Hour && d.Minute == at.Minute,
            })
                if (pending.Where(r => same(AppTime.ToZoned(r.DueAt))).ToList() is [var only]) return only.Id;
        }
        return pending.Count == 1 ? pending[0].Id : null;
    }

    /// <summary>The text as the cues read it: tags dropped, her name as an address dropped, folded.</summary>
    public static string Fold(string content) =>
        AddressRegex().Replace(TypedText.Normalize(MarkupRegex().Replace(content, " ")), " ").Trim();

    [GeneratedRegex(@"<@!?(\d+)>", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex UserTagRegex();

    [GeneratedRegex(@"^(?:tag\d+\s*)+", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex LeadingTagsRegex();

    /// <summary>
    /// Like <see cref="Fold"/>, but a user tag stays as the word « tag{id} », so a reader can say who
    /// (« donne 50 cailloux à @Luca »). Tags opening the message are an address (« @SYNCS donne… »)
    /// and go, like her name.
    /// </summary>
    public static string FoldTags(string content)
    {
        var tagged = UserTagRegex().Replace(content, " tag$1 ");
        var folded = LeadingTagsRegex().Replace(TypedText.Normalize(MarkupRegex().Replace(tagged, " ")), "");
        folded = AddressRegex().Replace(folded, " ").Trim();
        return LeadingTagsRegex().Replace(folded, "").Trim();
    }

    /// <summary>The id in a « tag{id} » word of <see cref="FoldTags"/>, else null.</summary>
    public static ulong? TagId(string word) =>
        word.StartsWith("tag", StringComparison.Ordinal) && ulong.TryParse(word.AsSpan(3), out var id) ? id : null;

    /// <summary>The action asked, or null.</summary>
    public static ChatActionAsk? Read(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            var text = Fold(content);
            if (text.Length == 0) return null;

            // Their reminders before anything else: « annule mon rappel de samedi » names a day.
            if (ListRemindersRegex().IsMatch(text)) return new ChatActionAsk(ChatActionKind.ListReminders);
            if (CancelReminderRegex().Match(text) is { Success: true } cancel)
                return new ChatActionAsk(ChatActionKind.CancelReminder, cancel.Groups["last"].Success,
                    cancel.Groups["all"].Value.StartsWith("tous", StringComparison.Ordinal)
                    || cancel.Groups["all"].Value.StartsWith("tout", StringComparison.Ordinal));
            if (MoveReminderRegex().Match(text) is { Success: true } move)
                return new ChatActionAsk(ChatActionKind.MoveReminder, move.Groups["last"].Success);
            if (QuizRegex().IsMatch(text)) return new ChatActionAsk(ChatActionKind.Quiz);
            // Before the session readers: « je vote samedi », « un créneau samedi ou dimanche » name days.
            if (IsUndo(text)) return new ChatActionAsk(ChatActionKind.Undo);
            if (DailyRegex().IsMatch(text)) return new ChatActionAsk(ChatActionKind.Daily);
            if (ReadPay(content) is not null) return new ChatActionAsk(ChatActionKind.Pay);
            if (ReadChallenge(content) is not null) return new ChatActionAsk(ChatActionKind.Challenge);
            if (IsSlotAsk(text)) return new ChatActionAsk(ChatActionKind.FindSlot);
            if (ReadVote(content) is not null || ReadUnvote(content) is not null) return new ChatActionAsk(ChatActionKind.Vote);

            var names = SessionMentionRegex().IsMatch(text);

            // A session they organise, by its noun, or by its title (« le valo de ce soir »: a cancel by
            // title needs a day too, « annule le valo » could be anything).
            if (CancelSessionRegex().IsMatch(text)) return new ChatActionAsk(ChatActionKind.CancelSession);
            if (MoveSessionRegex().IsMatch(text)) return new ChatActionAsk(ChatActionKind.MoveSession);
            if (names && CancelTitledRegex().Match(text) is { Success: true } ct && !NotSession.Contains(ct.Groups["w"].Value))
                return new ChatActionAsk(ChatActionKind.CancelSession, ByTitle: true);
            if (MoveTitledRegex().Match(text) is { Success: true } mt && !NotSession.Contains(mt.Groups["w"].Value))
                return new ChatActionAsk(ChatActionKind.MoveSession, ByTitle: true);

            // « inscris-moi », « désinscris-moi » are asks by themselves. The rest needs a session named,
            // by a day or its noun, or by a title after the verb (« au valo »: ByTitle, the caller checks
            // it); « sors-moi de là », « compte sur moi pour le gâteau » name none. A statement (« je
            // viens pas ce soir ») needs her name in it too: said in passing, or under one of her posts
            // about something else, it is news, not an ask. A question is a question (« je viens
            // samedi ou pas ? »).
            var toHer = NamedRegex().IsMatch(TypedText.Normalize(content)) && !content.Contains('?');
            bool Target(Match m) => TargetRegex().Match(text[(m.Index + m.Length)..]) is { Success: true } t
                && !NotTarget.Contains(t.Groups["w"].Value);
            ChatActionAsk Ask(ChatActionKind kind, Match m) => new(kind, ByTitle: !names && Target(m));

            if (MaybeRegex().Match(text) is { Success: true } maybe && (names || Target(maybe))
                && (toHer || maybe.Value.Contains("moi ", StringComparison.Ordinal) || maybe.Value.StartsWith("m ", StringComparison.Ordinal)))
                return Ask(ChatActionKind.Maybe, maybe);
            if (DeclineExplicitRegex().Match(text) is { Success: true } leave) return Ask(ChatActionKind.Decline, leave);
            if (DeclineRegex().Match(text) is { Success: true } decline && (names || Target(decline))
                && (toHer || decline.Value.Contains("moi", StringComparison.Ordinal) || decline.Value.StartsWith("me ", StringComparison.Ordinal)))
                return Ask(ChatActionKind.Decline, decline);
            if (JoinExplicitRegex().Match(text) is { Success: true } join) return Ask(ChatActionKind.Join, join);
            if (names && CountOnMeRegex().IsMatch(text)) return new ChatActionAsk(ChatActionKind.Join);
            if (AddMeRegex().Match(text) is { Success: true } add && (names || Target(add)))
                return Ask(ChatActionKind.Join, add);
            if (toHer && JoinRegex().Match(text) is { Success: true } coming && (names || Target(coming)))
                return Ask(ChatActionKind.Join, coming);
            return null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }
}
