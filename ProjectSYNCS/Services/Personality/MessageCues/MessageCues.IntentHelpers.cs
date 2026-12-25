using System.Text;
using System.Text.RegularExpressions;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Reading an intent: choices, topics, sharing and phrase finders.
internal static partial class MessageCues
{
    /// <summary>
    /// The two options of a « X ou Y ? » asked with nothing else (« Valo ou LoL ? », « je joue ou je
    /// dors ? », « pile ou face »), or null. Each side is one to four words; « … ou pas ? », « … ou
    /// quoi ? » are not options, and a side opening on a question word or on « tu » asks something
    /// else (« c'est vrai ou faux ? », « tu dors ou quoi ? »).
    /// </summary>
    public static (string A, string B)? ReadChoice(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        try
        {
            // One space per run, like Opinion and ShipAsk: these patterns backtrack for minutes on a run of spaces.
            return ReadSqueezedChoice(Opinion.TrimTail(FrenchText.OneLine(
                _leadingAddress.Replace(CustomEmoteRegex().Replace(MentionMarkupRegex().Replace(content, " "), " "), " "))).Trim());
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    private static (string A, string B)? ReadSqueezedChoice(string text)
    {
        var match = ChoiceRegex().Match(text);
        // « j'hésite entre pizza et burger » asks for the pick without a « ? ».
        var torn = TornRegex().Match(text);
        if (torn.Success) match = torn;
        if (!match.Success) return null;
        var (a, b) = (match.Groups["a"].Value.Trim(), match.Groups["b"].Value.Trim());
        var (ta, tb) = (TypedText.Words(a), TypedText.Words(b));
        if (ta.Count is 0 or > MaxChoiceSideTokens || tb.Count is 0 or > MaxChoiceSideTokens) return null;
        // Without a « ? », one word against one word: « valo ou lol », « pile ou face ». Not a day or a number,
        // which answers her (« lundi ou mardi »), nor « plus ou moins », « tôt ou tard ».
        if (!text.EndsWith('?') && !torn.Success
            && !(ta.Count == 1 && tb.Count == 1 && !_notAChoiceUnasked.Contains(ta[0]) && !_notAChoiceUnasked.Contains(tb[0])
                 && !ta[0].Any(char.IsDigit) && !tb[0].Any(char.IsDigit)))
            return null;
        if (_notChoiceStart.Contains(ta[0]) || _notChoiceEnd.Contains(tb[0])) return null;
        return (a, b);
    }

    // The side's words, the « ou » between, and a closing « ? » (or « pile ou face » as said).
    // « je prends quoi, valo ou lol ? », « on fait quoi : valo ou minecraft ? »: the choice after the asking.
    [GeneratedRegex(@"^(?:(?:alors|bon|du coup|bref|dis|dis moi|dis-moi)[\s,]+)?(?:(?:je|on) (?:prend|prends|fait|fais|joue [àa]|lance|mange|choisis|choisit|regarde|met|mets|ach[èe]te)[\s-]+quoi\s*[,:]?\s+)?(?<a>[^?,;.!:]+?)\s+ou\s+(?<b>[^?,;.!:]+?)[\s?!.]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, Opinion.MatchTimeoutMs)]
    private static partial Regex ChoiceRegex();
    [GeneratedRegex(@"^(?:bon\s+)?j['’ ]?h[ée]site (?:encore |toujours |trop )?entre (?<a>[^?,;.!:]+?)\s+(?:et|ou)\s+(?<b>[^?,;.!:]+?)[\s?!.]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, Opinion.MatchTimeoutMs)]
    private static partial Regex TornRegex();
    private const int MaxChoiceSideTokens = 4;
    private static readonly HashSet<string> _notChoiceStart = new()
    {
        "qui", "quoi", "quel", "quelle", "quels", "quelles", "comment", "pourquoi", "ou", "quand", "combien", "est",
        "tu", "t", "vous", "ca", "c", "il", "elle", "ils", "elles", "mais", "et", "sinon",
    };
    private static readonly HashSet<string> _notChoiceEnd = new()
    {
        "pas", "non", "quoi", "bien", "alors", "sinon", "plus", "meme", "ptet", "autre", "koi", "comment", "rien",
    };

    private static readonly HashSet<string> _notAChoiceUnasked = new()
    {
        "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche", "demain", "hier", "midi", "minuit", "matin", "soir", "deux", "trois",
        "quatre", "plus", "moins", "tot", "tard", "un",
    };

    // « je devrais y aller ? », « j'y vais ou pas ? », « Valo ou LoL ? », « pile ou face ».
    private static bool IsShouldI(List<string> t, string stripped, bool asks, HashSet<int> breaks)
    {
        if (ReadChoice(stripped) is not null) return true;
        if (!asks || t.Any(_openQuestionWords.Contains)) return false;
        if (FindPhrase(t, _shouldIPhrases, cancelAfter: false, cancelBefore: false)) return true;
        // « … ou pas ? » closing a question that is about the asker.
        return t.Count is >= 3 and <= 10 && t.Any(_firstPerson.Contains)
            && (EndsWith(t, "ou pas") || breaks.Any(b => b >= 2 && t[b - 2] == "ou" && t[b - 1] == "pas"));
    }

    // « syncs reviens », « reviens parmi nous stp »: the call back is the whole message (see _comeBackAlone).
    private static bool IsComeBack(List<string> t)
    {
        var words = t.Select(Squash).Where(w => !_comeBackFillers.Contains(w)).ToList();
        return words.Count > 0 && _comeBackAlone.Contains(string.Join(' ', words));
    }

    // « réponds à ma question », « t'as pas répondu », « tu esquives », « réponds ! » (see _answerMePhrases).
    private static bool IsAnswerMe(List<string> t, HashSet<int> breaks)
    {
        if (t.Count is 0 or > MaxAnswerMeTokens) return false;
        if (FindPhrase(t, _answerMePhrases, cancelAfter: false, cancelBefore: false, notAfter: _notAnswerMeAfter)) return true;
        if (IsClosingAsk(t, _answerMeClosing, breaks, _answerMeFollowers)) return true;
        if (t.Any(w => w is "reponds" or "repond") && t.All(w => w is "reponds" or "repond" || _answerMeFillers.Contains(w)))
            return true;
        if (!FindPhrase(t, _myQuestion, cancelAfter: false, cancelBefore: false)) return false;
        for (var i = 0; i < t.Count; i++)
            if (_answerWords.Contains(t[i])
                && !t.Skip(Math.Max(0, i - AnswerSubjectWindow)).Take(i - Math.Max(0, i - AnswerSubjectWindow)).Any(_notHerAnswering.Contains))
                return true;
        return false;
    }

    // « chut » then what she is called: « chut vil amas de chrome », « chut espèce de machine ». Said to
    // her, however long; « chut, il dort » stays said to the room.
    private const int MaxChutAddressTokens = 10;
    private static readonly HashSet<string> _chutAddress = new()
    {
        "vil", "vile", "espece", "machine", "robot", "bot", "boite", "tas", "amas", "sale",
    };

    // « tais-toi » in a short message, or « chut » / « silence » / « la ferme » as (nearly) all of it.
    private static bool IsShutUp(List<string> t)
    {
        if (t.Count is >= 2 and <= MaxChutAddressTokens && Squash(t[0]) == "chut" && _chutAddress.Contains(t[1])) return true;
        if (t.Count <= MaxNotAskedTokens
            && (FindPhrase(t, _notAskedPhrases, cancelAfter: false, cancelBefore: false)
                || IsClosingAsk(t, _notConcernedClosing, _noBreaks, _notConcernedFollowers)))
            return true;
        if (t.Count is 0 or > MaxShutUpTokens) return false;
        // A « non » opening the message refuses what she said, it doesn't negate the shush: « non,
        // tais-toi », « non mais tais-toi ».
        var lead = 0;
        while (lead < t.Count && t[lead] == "non") lead++;
        if (FindPhrase(t.GetRange(lead, t.Count - lead), _shutUpPhrases, cancelAfter: false, cancelBefore: true)) return true;
        if (IsClosingAsk(t, _shutUpClosing, _noBreaks, _shutUpClosingFollowers)) return true;
        var said = string.Join(' ', t.Where(w => !_shutUpFillers.Contains(w)).Select(Squash));
        return _shutUpAlone.Contains(said) || _shutUpAlone.Contains(string.Join(' ', t.Select(Squash)));
    }

    /// <summary>What a MyStats question asks about (level, cailloux, Plynling, everything), or null.</summary>
    public static MyStatsTopic? ReadMyStatsTopic(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        var text = LinkRegex().Replace(CustomEmoteRegex().Replace(MentionMarkupRegex().Replace(content, " "), " "), " ");
        return ReadMyStatsTopic(TypedText.Words(text), text.Contains('?'), QuestionBreaks(text));
    }

    private static MyStatsTopic? ReadMyStatsTopic(List<string> t, bool asks, HashSet<int> breaks)
    {
        foreach (var (topic, phrases) in _myStatsPhrases)
            foreach (var phrase in phrases)
                if ((asks || phrase.Split(' ').Any(_myStatsAskWords.Contains))
                    && FindPhrase(t, [phrase], cancelAfter: false, cancelBefore: false))
                    return topic;

        var said = string.Join(' ', t);
        if (_myStatsAlone.TryGetValue(said, out var alone)) return alone;
        if (!asks || t.Count > MaxMyStatsShortTokens) return null;
        if (said == "solde") return MyStatsTopic.Balance;
        foreach (var (topic, phrases) in _myStatsShortAsks)
            if (IsClosingAsk(t, phrases, breaks, _myStatsFollowers)) return topic;
        return null;
    }

    // Past up to two of _downIntensifiers (« je suis vraiment trop nul »), to where the adjective should be.
    private static int PastIntensifiers(List<string> t, int at)
    {
        for (var skipped = 0; skipped < 2 && at < t.Count && _downIntensifiers.Contains(t[at]); skipped++) at++;
        return at;
    }

    // « tu me notes ? », or « je suis beau ? » / « tu me trouves drôle ? » asked with the adjective closing.
    private static bool IsRateMe(List<string> t, bool asks, HashSet<int> breaks)
    {
        if (FindPhrase(t, _rateMePhrases, cancelAfter: false, cancelBefore: true)) return true;
        if (!asks) return false;

        foreach (var subject in _rateMeSubjects)
        {
            var length = subject.Split(' ').Length;
            for (var i = 0; i + length < t.Count; i++)
            {
                if (!PhraseStartsAt(t, i, subject)) continue;
                var j = PastIntensifiers(t, i + length);
                if (j >= t.Count || !_rateMeAdjectives.Contains(Squash(t[j])) && !_rateMeAdjectives.Contains(t[j])) continue;
                var end = j + 1;
                if (end == t.Count || breaks.Contains(end) || _rateMeFollowers.Contains(t[end])) return true;
                // « en vrai » only: « je suis beau en vrai ? » asks, « je suis fort en maths ? » doesn't.
                if (t[end] == "en" && end + 1 < t.Count && t[end + 1] == "vrai") return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A call and nothing else: her name or tag with at most an interjection and punctuation (« syncs ? »,
    /// « hé syncs », a bare tag). What comes next from that person is for her (ChatListening). Shared
    /// with her Minecraft body's call (McTalkReader.IsBareCall), mentions and emotes dropped first.
    /// </summary>
    public static bool IsBareCall(string content)
    {
        if (content is null) return false;
        var text = LinkRegex().Replace(CustomEmoteRegex().Replace(MentionMarkupRegex().Replace(content, " "), " "), " ");
        return McTalkReader.IsBareCall(text);
    }

    /// <summary>
    /// Whether the message speaks to someone (« tu », « toi », « t'es »…). A sad message that does is
    /// not let through a mean reading: « j'en ai marre de toi, t'es nulle » is an insult.
    /// </summary>
    public static bool SpeaksToSomeone(string content) =>
        !string.IsNullOrWhiteSpace(content) && TypedText.Words(MentionMarkupRegex().Replace(content, " ")).Any(_secondPerson.Contains);

    /// <summary>
    /// What a Request asks her to do, or null when the message isn't one. A request marker
    /// (« tu peux », « stp »…) not cancelled by a negator (« tu peux pas »), or an imperative
    /// opening the message; then the first topic it names. A marker without a topic is
    /// <see cref="RequestTopic.Other"/>; an imperative without one (« fais gaffe ») is no request.
    /// </summary>
    public static RequestTopic? ReadRequestTopic(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        var text = LinkRegex().Replace(CustomEmoteRegex().Replace(MentionMarkupRegex().Replace(content, " "), " "), " ");
        // Her name as an address dropped, as ReadIntent does: « syncs, organise… » and « syncs organise
        // un valo samedi » open on « organise ».
        text = StripAddress(text);
        var tokens = TypedText.Words(text);
        if (IsReminderForSomeone(content, tokens)) return RequestTopic.Reminder;
        if (ChatActions.Read(content) is { } act) return ActionTopic(act.Kind);
        return ReadRequestTopic(tokens, text);
    }

    /// <summary>The request topic a chat action is counted and answered under.</summary>
    public static RequestTopic ActionTopic(ChatActionKind kind) => kind switch
    {
        ChatActionKind.Join or ChatActionKind.Maybe or ChatActionKind.Decline => RequestTopic.Signup,
        ChatActionKind.Quiz => RequestTopic.Quiz,
        ChatActionKind.Undo => RequestTopic.Undo,
        ChatActionKind.Daily => RequestTopic.Daily,
        ChatActionKind.Vote => RequestTopic.Vote,
        ChatActionKind.FindSlot => RequestTopic.Slots,
        ChatActionKind.Pay => RequestTopic.Pay,
        ChatActionKind.Challenge => RequestTopic.Arcade,
        ChatActionKind.ListReminders or ChatActionKind.CancelReminder or ChatActionKind.MoveReminder => RequestTopic.Reminders,
        _ => RequestTopic.SessionChange,
    };

    // « syncs, rappelle à @Luca de voter ce soir », « n'oublie pas de rappeler à Léa de… à 18h »: a
    // reminder for someone else at a time (ChatRequest.ReadReminderFor) asked of her, whatever else it
    // names. On the raw text (the target may be a tag), and only when the message opens on the asking
    // (ReminderLead): « je vais rappeler à Luca de venir à 21h » tells her, it asks nothing.
    internal static bool IsReminderForSomeone(string content, List<string> tokens) =>
        ReminderLead(tokens) && ChatRequest.RemindsSomeoneLater(content);

    // The words that may come before a reminder verb in an ask: her name, politeness, the asking
    // (« tu pourras », « vous pouvez », « j'aimerais que tu »), « n'oublie pas de », « pense à », and
    // the noun's verb (« mets un petit rappel »). The verb found past only these opens the message.
    private static readonly HashSet<string> _reminderLeadWords = new()
    {
        "syncs", "sync", "stp", "svp", "please", "plz", "tu", "peux", "pourrais", "peut", "veux", "voudrais", "bien",
        "est", "ce", "que", "me", "m", "moi", "hey", "eh", "yo", "allez", "bon", "alors", "ok", "oui", "dis", "n", "ne",
        "oublie", "oublies", "pas", "de", "d", "pense", "penses", "a", "et", "aussi", "fais", "fait", "s", "il", "te",
        "plait", "plais", "sinon", "pourras", "pourrez", "pourriez", "pouvez", "vous", "voudras", "voudriez", "voulez",
        "faudrait", "faudra", "faut", "j", "aimerais", "voudrais", "merci", "vouloir", "mets", "met", "programme",
        "cree", "ajoute", "pose", "lance", "un", "le", "petit",
    };
    private static readonly HashSet<string> _reminderLeadVerbs = new()
    {
        "rappelle", "rappelles", "rappeler", "rappelez", "rappel", "previens", "prevenir", "previent", "penser",
        "remind", "remindme", "reveille", "reveiller", "reveillez",
    };

    private static bool ReminderLead(List<string> tokens)
    {
        for (var i = 0; i < tokens.Count; i++)
        {
            // « préviens tout le monde que… » announces: no reminder.
            if (_reminderLeadVerbs.Contains(tokens[i]))
                return !(tokens[i] is "previens" or "prevenir" && i + 1 < tokens.Count && tokens[i + 1] is "tout" or "tous" or "tlm" or "les" or "le" or "la");
            if (!_reminderLeadWords.Contains(tokens[i])) return false;
        }
        return false;
    }

    // What may come before the vote word in a message that opens on asking for one: the asking, then
    // « lance un », « fais-nous un petit », « tu peux faire un ».
    private static readonly HashSet<string> _voteLeadWords = new()
    {
        "syncs", "sync", "stp", "svp", "please", "plz", "s", "il", "te", "vous", "plait", "plais", "hey", "eh", "yo",
        "allez", "bon", "alors", "ok", "oui", "dis", "et", "est", "ce", "que", "tu", "peux", "pourrais", "pourras",
        "veux", "voudrais", "bien", "pas", "j", "je", "aimerais", "faudrait", "faut", "ca", "dirait", "de", "d", "m", "aider", "a",
        "moi", "nous", "me", "vite", "un", "une", "le", "petit", "ptit", "nouveau", "autre", "grand", "vrai", "rapide",
        "lance", "lancer", "lances", "relance", "relancer", "relances", "fais", "fait", "faire", "fasses",
        "cree", "creer", "crees", "organise", "organiser", "organises", "prepare", "preparer", "prepares",
        "programme", "programmer", "planifie", "planifier", "ouvre", "ouvrir", "ouvres", "mets", "mettre",
        "ajoute", "ajouter", "genere", "generer",
    };
    private static readonly HashSet<string> _voteNouns = new() { "sondage", "vote", "poll", "strawpoll" };

    // A noun, so never the first word: « vote pour ban Luca stp » tells someone to vote.
    private static bool VoteLead(List<string> tokens)
    {
        var noun = tokens.FindIndex(t => !_voteLeadWords.Contains(t));
        return noun > 0 && _voteNouns.Contains(tokens[noun]);
    }

    private static readonly string[] _youRemindMe = { "que tu me rappelles", "que tu me rappelle" };
    private static readonly string[] _remindMe = { "rappelle moi", "rappel moi", "rappelles moi", "previens moi", "reveille moi", "fais moi penser" };
    // The words of a time. Nothing else may come before the asking: « Luca m'a dit rappelle-moi demain » tells.
    private static readonly HashSet<string> _timeWords = new()
    {
        "dans", "a", "vers", "le", "la", "l", "ce", "cet", "cette", "et", "un", "une", "demain", "apres", "midi", "minuit", "matin", "soir", "aprem", "nuit",
        "h", "heure", "heures", "min", "mins", "minute", "minutes", "jour", "jours", "semaine", "semaines", "quart", "demi", "demie", "prochain", "prochaine",
        "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche", "dix", "vingt", "trente", "deux", "trois", "cinq", "quinze",
        "stp", "svp", "bon", "ok", "alors", "hey", "syncs", "sync",
    };
    private static bool AsksReminderAfterItsTime(List<string> tokens)
    {
        for (var i = 1; i < tokens.Count; i++)
        {
            if (_remindMe.Any(p => PhraseStartsAt(tokens, i, p))) return true;
            if (!_timeWords.Contains(tokens[i - 1]) && !char.IsDigit(tokens[i - 1][0])) return false;
        }
        return false;
    }

    // A vote written as its own title: « petit sondage pizza ou burger ? », « sondage : samedi ou dimanche ? ».
    // The noun first, give or take « un petit », then a choice; « sondage nul ou quoi » has none.
    private static bool OpensOnVote(List<string> tokens, string text)
    {
        var noun = PhraseStartsAt(tokens, 0, "on vote")
            ? 1
            : tokens.FindIndex(w => w is not ("un" or "petit" or "ptit" or "mini" or "rapide" or "nouveau" or "allez" or "bon"));
        if (noun < 0 || !_voteNouns.Contains(tokens[noun]) || tokens.Count < noun + 4 || !text.Contains('?')) return false;
        var or = tokens.FindIndex(noun + 1, w => w == "ou");
        return or > noun + 1 && or < tokens.Count - 1 && tokens[^1] is not ("quoi" or "pas" or "non");
    }

    // Without a topic word, a session verb with a day or a time is still a session (« organise un
    // valo samedi 21h »), and so is a proposal said to her with one (« on se fait un lol demain ? »).
    // « fais gaffe demain » is neither: « fais » alone is no session verb. The date is read by the
    // same readers as /schedule create's (ChatRequest.HasWhen), so what counts as one never drifts.
    private static RequestTopic? ReadRequestTopic(List<string> tokens, string text)
    {
        // « sondage : pizza ou sushi ? » is one, whatever its « ? » looks like.
        if (OpensOnVote(tokens, text)) return RequestTopic.Poll;
        // « tu me rappelles dans 2h ? » asks for a reminder; « tu me rappelles ton nom ? » doesn't.
        // So does « dans 20 minutes rappelle-moi la pizza », the time said first. « rappelle-toi » asks to remember.
        if (tokens.Count > 1 && tokens[0].StartsWith("rappel") && tokens[1] is "toi" or "vous") return null;
        if ((PhraseStartsAt(tokens, 0, "tu me rappelles") || AsksReminderAfterItsTime(tokens)
             || (ReminderLead(tokens) && FindPhrase(tokens, _youRemindMe, cancelAfter: false, cancelBefore: false)))
            && ChatRequest.HasWhen(text))
            return RequestTopic.Reminder;
        var marker = FindPhrase(tokens, _requestMarkers, cancelAfter: true, cancelBefore: false, notAfter: _notRequestAfter);
        var imperative = tokens.Count > 0
                         && (_requestImperatives.Contains(tokens[0]) || _requestImperativePhrases.Any(p => PhraseStartsAt(tokens, 0, p)));
        var topic = FindTopic(tokens);
        if (marker || imperative)
        {
            // Asked to remind, what to remind may name anything: « rappelle-moi de voter ce soir » is
            // no poll and no /tonight call.
            if (ReminderLead(tokens)) return RequestTopic.Reminder;
            // So may what to vote on: « lance un vote pour savoir qui veut ban Luca » is no
            // moderation, « un sondage pour ce soir » no /tonight call.
            if (VoteLead(tokens)) return RequestTopic.Poll;
            if (topic != RequestTopic.Other) return topic;
            var sessionVerb = imperative ? _sessionVerbs.Contains(tokens[0]) : tokens.Any(_sessionVerbs.Contains);
            if (sessionVerb && ChatRequest.HasWhen(text)) return RequestTopic.Session;
            return marker ? RequestTopic.Other : null;
        }
        // Not for tonight: « on lance une game ce soir ? » is an invitation to the room, not an
        // order (a Question). Not a « quoi » or an « ou » either: « on fait quoi samedi ? » asks, and
        // « on se fait un valo ou un lol samedi ? » is a choice to make.
        if (topic is not RequestTopic.Tonight && !tokens.Contains("quoi") && !tokens.Contains("ou")
            && FindPhrase(tokens, _sessionProposals, cancelAfter: false, cancelBefore: false) && ChatRequest.HasWhen(text))
            return topic != RequestTopic.Other ? topic : RequestTopic.Session;
        return null;
    }

    /// <summary>
    /// The command topic a message names, request or not (« comment ça marche les sondages ? » is
    /// Poll), or <see cref="RequestTopic.Other"/>: what a Help answer points at.
    /// </summary>
    public static RequestTopic ReadTopic(string content) =>
        string.IsNullOrWhiteSpace(content)
            ? RequestTopic.Other
            : FindTopic(TypedText.Words(LinkRegex().Replace(CustomEmoteRegex().Replace(MentionMarkupRegex().Replace(content, " "), " "), " ")));

    private static RequestTopic FindTopic(List<string> tokens)
    {
        foreach (var (topic, words) in _requestTopics)
            if (FindPhrase(tokens, words, cancelAfter: false, cancelBefore: false)) return topic;
        return RequestTopic.Other;
    }

    /// <summary>What an AboutHer question asks (age, birthday, home, favourites, version), or null.</summary>
    public static HerTopic? ReadHerTopic(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        var text = LinkRegex().Replace(CustomEmoteRegex().Replace(MentionMarkupRegex().Replace(content, " "), " "), " ");
        return ReadHerTopic(TypedText.Words(text), QuestionBreaks(text));
    }

    private static HerTopic? ReadHerTopic(List<string> tokens, HashSet<int> questionBreaks)
    {
        if (IsClosingAsk(tokens, _versionPhrases, questionBreaks, _versionFollowers)) return HerTopic.Version;
        foreach (var (topic, phrases) in _aboutHerPhrases)
            if (FindPhrase(tokens, phrases, cancelAfter: false, cancelBefore: false)) return topic;

        // « ton jeu préféré », « c'est quoi ta couleur favorite », « t'as un animal préféré ? ».
        for (var i = 0; i < tokens.Count; i++)
        {
            if (!_yourWords.Contains(tokens[i])
                && !(i >= 2 && tokens[i] is "un" or "une" && tokens[i - 1] == "as" && tokens[i - 2] is "t" or "tu"))
                continue;
            for (var j = i + 1; j <= Math.Min(tokens.Count - 1, i + FavouriteWindow); j++)
                if (_favouriteWords.Contains(tokens[j])) return HerTopic.Favourite;
        }

        return null;
    }

    // « à plus » / « à toute » opening the message, or closing it after a word that isn't « y »,
    // « en », « il »…
    private static bool IsShortFarewell(List<string> tokens)
    {
        if (tokens.Count < 2) return false;
        if (tokens[0] == "a" && _shortFarewells.Contains(tokens[1])) return true;

        var i = tokens.Count - 2;
        return tokens[i] == "a" && _shortFarewells.Contains(tokens[i + 1])
               && (i == 0 || !_notFarewellBefore.Contains(tokens[i - 1]));
    }

    // A first-person statement about their own life, once the opening fillers are skipped: « je »
    // or « j' » with something after it that isn't an opinion, a wish or « te » (_notSharingAfterSelf),
    // or « on » with a verb of what people do (« on a perdu », « on est sortis »).
    private static bool IsSharing(List<string> tokens)
    {
        // Fillers and openers first, so « tu sais quoi, j'ai gagné » is judged on « j'ai gagné ».
        var k = 0;
        while (k < tokens.Count)
        {
            if (_sharingFillers.Contains(tokens[k])) { k++; continue; }
            var opener = _sharingOpeners.FirstOrDefault(p => PhraseStartsAt(tokens, k, p));
            if (opener is null) break;
            k += opener.Split(' ').Length;
        }
        if (k + 1 >= tokens.Count) return false;
        if (tokens.Skip(k).Any(_notSharingWords.Contains)) return false;

        var (first, next) = (tokens[k], tokens[k + 1]);
        if (_sharingSelf.Contains(first)) return !_notSharingAfterSelf.Contains(next);
        // « on s'est fait battre » tells; « on s'appelle plus tard » proposes.
        if (first == "on" && next == "s") return k + 2 < tokens.Count && tokens[k + 2] == "est";
        if (first == "on") return _sharingUsVerbs.Contains(next);
        if (_sharingWeVerbs.Contains(first)) return true;
        // « mon avis c'est que… » is an opinion, and « c'est » describes rather than tells.
        if (!_sharingMine.Contains(first) || _notSharingMineNouns.Contains(next)) return false;
        for (var j = k + 1; j < Math.Min(tokens.Count, k + 1 + SharingMineWindow); j++)
            if (_sharingMineVerbs.Contains(tokens[j]) && tokens[j - 1] != "c") return true;
        return false;
    }

    // One of the phrases asking something of her: closing the message or its own question (« salut,
    // ça va ? tu viens ce soir ? »), or followed by one of the followers (« toi », « bien »…) — never
    // by anything else, a negator included (« ça va pas la tête », « comment tu vas faire », « t'es là
    // ce soir ? »). Right after a word of notAfter it doesn't count (« heureusement que t'es là »).
    private static bool IsClosingAsk(List<string> tokens, string[] phrases, HashSet<int> questionBreaks,
        HashSet<string> followers, HashSet<string>? notAfter = null)
    {
        foreach (var phrase in phrases)
        {
            var length = phrase.Split(' ').Length;
            for (var i = 0; i + length <= tokens.Count; i++)
            {
                if (!PhraseStartsAt(tokens, i, phrase)) continue;
                if (notAfter is not null && i > 0 && notAfter.Contains(tokens[i - 1])) continue;
                var end = i + length;
                if (end == tokens.Count || questionBreaks.Contains(end) || followers.Contains(tokens[end])) return true;
            }
        }

        return false;
    }

    // The token indexes a « ? » sits just before: « ça va ? tu viens » gives { 2 }. The « ? » is a
    // separator to TypedText.Words, so tokenizing each piece and counting lands on the same tokens.
    private static HashSet<int> QuestionBreaks(string text) => Breaks(text, '?');

    // The same for any end of sentence or clause: « je vais dormir, à demain » gives { 3 }.
    private static HashSet<int> SentenceBreaks(string text) => Breaks(text, '?', '!', '.', ',', ';', '…', '\n');

    private static HashSet<int> Breaks(string text, params char[] separators)
    {
        var breaks = new HashSet<int>();
        var count = 0;
        var pieces = text.Split(separators);
        for (var p = 0; p < pieces.Length - 1; p++)
        {
            count += TypedText.Words(pieces[p]).Count;
            breaks.Add(count);
        }

        return breaks;
    }

    // Whether the phrase closes the message.
    private static bool EndsWith(List<string> tokens, string phrase)
    {
        var length = phrase.Split(' ').Length;
        return tokens.Count >= length && PhraseStartsAt(tokens, tokens.Count - length, phrase);
    }

    // One of the phrases on adjacent tokens, not cancelled by a negator within two tokens after
    // it (cancelAfter) or three before it (cancelBefore). « plus que » after a phrase is the
    // comparative, not a negation: « je t'aime plus que tout ». A phrase right after a word of
    // notAfter, or right before a word of notFollowedBy, doesn't count either.
    private static bool FindPhrase(List<string> tokens, string[] phrases, bool cancelAfter, bool cancelBefore,
        HashSet<string>? notAfter = null, HashSet<string>? notFollowedBy = null)
    {
        foreach (var phrase in phrases)
        {
            var length = phrase.Split(' ').Length;
            for (var i = 0; i + length <= tokens.Count; i++)
            {
                if (!PhraseStartsAt(tokens, i, phrase)) continue;
                if (notAfter is not null && i > 0 && notAfter.Contains(tokens[i - 1])) continue;
                if (notFollowedBy is not null && i + length < tokens.Count && notFollowedBy.Contains(tokens[i + length])) continue;

                var end = i + length;
                var negatedAfter = cancelAfter && Enumerable.Range(end, Math.Min(ForwardNegationWindow, tokens.Count - end))
                    .Any(j => IsNegator(tokens[j]) && !(tokens[j] == "plus" && j + 1 < tokens.Count && tokens[j + 1] == "que"));
                var negatedBefore = cancelBefore && Enumerable.Range(Math.Max(0, i - NegationWindow), i - Math.Max(0, i - NegationWindow))
                    .Any(j => IsNegator(tokens[j]));
                if (!negatedAfter && !negatedBefore) return true;
            }
        }

        return false;
    }

    // True when the message calls the bot by the wrong name "Inabot" — written as
    // one word ("inabot"), split in two ("ina bot"), or spelled out letter by
    // letter ("I.N.A.B.O.T", "I N A B O T", "i-n-a-b-o-t"). The bot is SYNCS, and
    // it takes offence at being mistaken for Inabot.
    public static bool IsMistakenIdentity(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return false;

        var words = TypedText.Words(content);
        // A spelled-out name tokenizes into isolated letters (the dots and dashes
        // are dropped as separators), so try again with those runs glued back
        // together. Gluing only runs of single letters keeps innocent text safe:
        // "domina bottes" has no such run, and "in a bot" starts with a two-letter
        // token, so neither collapses into the name.
        //
        // Each form is also tried with repeated letters squashed, so drawing the
        // name out ("innnabot") doesn't smuggle it past her. "nabot" — which is a
        // real word, and one of Amandine's comebacks — squashes to itself and stays
        // safe, since the test needs "ina" before "bot".
        var squashed = words.Select(Squash).ToList();

        return NamesInabot(words) || NamesInabot(GlueSpelledOutRuns(words))
            || NamesInabot(squashed) || NamesInabot(GlueSpelledOutRuns(squashed));
    }

    // The name test itself: one word, or "ina" somewhere before "bot".
    private static bool NamesInabot(List<string> words)
    {
        if (words.Contains("inabot")) return true;
        int ina = words.IndexOf("ina");
        return ina >= 0 && words.IndexOf("bot") > ina;
    }

    // Merges every run of consecutive single-letter tokens into one word,
    // preserving the order of everything else: ["i","n","a","bot"] -> ["ina","bot"].
    private static List<string> GlueSpelledOutRuns(List<string> words)
    {
        var glued = new List<string>(words.Count);
        var run = new StringBuilder();

        foreach (var word in words)
        {
            if (word.Length == 1)
            {
                run.Append(word);
                continue;
            }

            if (run.Length > 0)
            {
                glued.Add(run.ToString());
                run.Clear();
            }
            glued.Add(word);
        }

        if (run.Length > 0) glued.Add(run.ToString());
        return glued;
    }
}
