using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>The /arcade games she offers from chat (<see cref="ChatActions.ReadChallenge"/>).</summary>
public enum ChallengeGame
{
    Duel,
    TicTacToe,
    Connect4,
    Quote,
}

/// <summary>
/// « je défie @Luca au morpion pour 50 » read: the game, who (a tag, a typed name, or her:
/// <see cref="AgainstHer"/>, the default for a game with no one named) and the stake (0 unsaid).
/// The quote game has no opponent.
/// </summary>
public sealed record ChallengeAsk(ChallengeGame Game, ulong? TargetTag, string TargetName, bool AgainstHer, int Stake);

/// <summary>« qui est premier ? » read (<see cref="ChatActions.ReadTop"/>): which ranking, over which period.</summary>
public sealed record TopAsk(LeaderboardView View, StatsPeriod Period);

// Games asked in chat: an /arcade challenge or game, offered behind a button; the leaderboard asked,
// answered with its top three.
public static partial class ChatActions
{
    private const string GameWord = @"(?<g>morpion|tic tac toe|puissance 4|puissance quatre|p4|pfc|pierre feuille ciseaux?|pierre papier ciseaux?|shifumi|chifoumi|duel|qui a dit ca|jeu des citations|devinette des citations)";
    private const string Opponent = @"(?<who>tag\d+|toi|moi|[a-z][a-z0-9]*(?:\s+[a-z][a-z0-9]*)?)";

    // « je te défie au morpion », « je défie @Luca à pierre-feuille-ciseaux ».
    [GeneratedRegex(@"\b(?:je|j)\s+(?:(?<te>te|vous)\s+)?defie\s+(?:" + Opponent + @"\s+)?(?:a|au|a la|en|aux)\s+(?:un\s+|une\s+)?(?:partie de\s+|petit\s+|petite\s+)?" + GameWord + @"\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex DefyRegex();

    // « lance un morpion contre @Luca », « tu peux lancer un qui a dit ça ? », « fais-nous un puissance 4 ».
    [GeneratedRegex(AskHer + @"(?:lance|lancer|fais|faire|organise|organiser|demarre|demarrer|propose|proposer|commence|commencer)\s+(?:nous\s+|moi\s+)?(?:un|une|le|la)\s+(?:petit\s+|petite\s+|nouvelle\s+|nouveau\s+|autre\s+)?(?:partie de\s+|partie d\s+|match de\s+|round de\s+)?" + GameWord + @"(?:\s+(?:contre|avec)\s+" + Opponent + @")?\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex LaunchGameRegex();

    // To her: « on fait un morpion ? », « tu veux jouer au puissance 4 ? », « joue au morpion avec moi ».
    [GeneratedRegex(@"\b(?:on\s+(?:fait|se fait|joue|se joue|se refait|refait|rejoue)|tu\s+(?:veux|voudrais)\s+(?:jouer|faire)|tu\s+(?:joues|fais)|ca te dit)\s+(?:un|une|au|a la|a|une partie de|un match de|une petite partie de|un petit)\s+" + GameWord + @"\b|\b(?:joue|jouer|viens jouer)\s+(?:au|a la|a|une partie de|un)\s+" + GameWord + @"\s+avec\s+moi\b|\b(?:joue|jouer|viens jouer)\s+avec\s+moi\s+(?:au|a la|a|une partie de|un)\s+" + GameWord + @"\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex PlayWithHerRegex();

    // The game alone, asked: « morpion ? », « un duel ! », « une petite partie de p4 ? », « chifoumi ? ».
    [GeneratedRegex(@"^(?:(?:allez|alors|bon|et)\s+)?(?<det>(?:un|une)\s+)?(?:petit\s+|petite\s+)?(?<det>partie de\s+|partie d\s+|match de\s+)?" + GameWord + @"(?:\s+(?:avec moi|contre moi|stp|svp|syncs?|maintenant|vite))*$",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex BareGameRegex();

    // How the game works is a question, not an invitation (« comment on joue au puissance 4 ? »).
    [GeneratedRegex(@"\b(?:comment|pourquoi|c est quoi|ca marche|les regles|regle|quand|combien)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex GameHowRegex();

    // « défie @Luca pour 50 », « duel contre @Luca », « tu peux défier Léa au morpion ? ».
    [GeneratedRegex(AskHer + @"(?:defie|defier)\s+(?<who>tag\d+|[a-z][a-z0-9]*(?:\s+[a-z][a-z0-9]*)?)(?:\s+(?:a|au|a la|en)\s+(?:un\s+|une\s+)?" + GameWord + @")?(?=\s|$)|\bduel\s+(?:contre|avec)\s+" + Opponent,
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex DefyThemRegex();

    // The stake: « pour 50 », « 50 cailloux », « mise de 100 ». Never an hour (« 21h »).
    [GeneratedRegex(@"\b(?:(?:pour|a|mise|mise de|avec une mise de|en jeu|de)\s+(?<n>\d{1,4})(?!\s*h)\b(?:\s*(?:cailloux|caillou|c)\b)?|(?<n>\d{1,4})\s*(?:cailloux|caillou)\b)",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex StakeRegex();
    // The game whose name has a number in it, which is no stake.
    [GeneratedRegex(@"\bpuissance 4\b|\bp4\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex FourInARowRegex();
    // What follows a name: the stake's word, or politeness.
    [GeneratedRegex(@"\s+(?:pour|a|au|en|de|avec|contre|stp|svp)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex AfterNameRegex();

    // A word after « contre / défie » that is no one.
    private static readonly HashSet<string> NotOpponent = new()
    {
        "un", "une", "le", "la", "les", "des", "tout", "tous", "quelqu", "quelqun", "personne", "nous", "vous", "eux", "lui",
        "elle", "pour", "en", "a", "au", "qui", "quoi", "ca",
    };

    private static ChallengeGame GameOf(string word) => word switch
    {
        "morpion" or "tic tac toe" => ChallengeGame.TicTacToe,
        "puissance 4" or "puissance quatre" or "p4" => ChallengeGame.Connect4,
        "qui a dit ca" or "jeu des citations" or "devinette des citations" => ChallengeGame.Quote,
        _ => ChallengeGame.Duel,
    };

    /// <summary>« je défie @Luca au morpion pour 50 », « lance un qui a dit ça », « on fait un morpion ? »:
    /// the game, who and the stake, or null.</summary>
    public static ChallengeAsk? ReadChallenge(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            var text = FoldTags(content);
            if (GameHowRegex().IsMatch(text)) return null;
            string who;
            string game;
            // « qui a dit ça ? » alone is a question about a message: the game needs its article.
            if (BareGameRegex().Match(text) is { Success: true } bare && (content.Contains('?') || content.Contains('!'))
                && (bare.Groups["det"].Success || GameOf(bare.Groups["g"].Value) != ChallengeGame.Quote))
            {
                game = bare.Groups["g"].Value;
                who = "toi";
            }
            else if (DefyRegex().Match(text) is { Success: true } defy)
            {
                game = defy.Groups["g"].Value;
                who = defy.Groups["te"].Success ? "toi" : defy.Groups["who"].Value;
            }
            else if (LaunchGameRegex().Match(text) is { Success: true } launch)
            {
                game = launch.Groups["g"].Value;
                who = launch.Groups["who"].Value;
            }
            // « on se fait un morpion ? » is said to the room unless she's named; « tu veux jouer… ? » is hers.
            else if (PlayWithHerRegex().Match(text) is { Success: true } play
                     && (play.Value.Contains("avec moi", StringComparison.Ordinal) || content.Contains('?') || content.Contains('!'))
                     && (!play.Value.StartsWith("on ", StringComparison.Ordinal) || NamedRegex().IsMatch(TypedText.Normalize(content))))
            {
                game = play.Groups["g"].Value;
                who = "toi";
            }
            else if (DefyThemRegex().Match(text) is { Success: true } them)
            {
                game = them.Groups["g"].Success ? them.Groups["g"].Value : "duel";
                who = them.Groups["who"].Value;
            }
            else return null;

            var kind = GameOf(game);
            // The stake, read where the game words aren't (« puissance 4 »).
            var rest = FourInARowRegex().Replace(text, " ");
            var stake = StakeRegex().Match(rest) is { Success: true } s && int.TryParse(s.Groups["n"].Value, out var n) ? n : 0;
            if (kind == ChallengeGame.Quote) return new ChallengeAsk(kind, null, string.Empty, false, 0);

            who = who.Trim();
            if (who is "" or "toi" or "moi") return new ChallengeAsk(kind, null, string.Empty, true, stake);
            if (TagId(who) is { } tag) return new ChallengeAsk(kind, tag, string.Empty, false, stake);
            if (NotOpponent.Contains(who.Split(' ')[0])) return null;
            // « je défie Luca pour 50 »: the name stops at the stake's word.
            var name = AfterNameRegex().Replace(who, "");
            return new ChallengeAsk(kind, null, name, false, stake);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    // ---- The leaderboard, asked --------------------------------------------------------------------

    // « qui est premier ? », « c'est qui le premier du classement ? », « qui a le plus d'xp ? », « qui
    // est le plus actif cette semaine ? », « qui traîne le plus en vocal ? », « le top 3 ? ».
    [GeneratedRegex(@"\bqui\s+(?:est|c est|est ce qui est|c qui)?\s*(?:le\s+|la\s+)?(?<first>premier|premiere|1er|1ere|numero 1|numero un|en tete|le meilleur|la meilleure|le plus fort|la plus forte|le boss|la boss|le roi|la reine)\b|\bc est qui\s+(?:le|la)\s+(?<first>premier|premiere|1er|meilleur|meilleure|numero 1|boss|roi|reine)\b|\bc est qui\s+(?:le|la)\s+plus\s+(?:actif|active|present|presente|bavard|bavarde)\b|\bqui\s+(?:a|as|c est qui a|est ce qui a)\s+le\s+plus\s+(?:d xp|de niveaux?|d experience|de reactions?|de temps\s+(?:en|dans le)\s+(?:vocal|voc))\b|\bqui\s+(?:est|c est)?\s*(?:le|la)\s+plus\s+(?:actif|active|present|presente|bavard|bavarde|haut|haute)\b|\bqui\s+(?:parle|traine|reste|passe le plus de temps|a passe le plus de temps|est le plus)\s+(?:le plus\s+)?(?:en|dans le)\s+(?:vocal|voc)\b|\bqui\s+(?:a|as)\s+le\s+(?:plus\s+(?:haut|gros|grand)\s+(?:niveau|level|lvl)|meilleur\s+(?:niveau|level|lvl))\b|\bqui\s+(?:mene|domine|gagne)(?:\s+(?:le classement|au classement))?\s*$|^(?:le\s+)?(?:top\s*(?:3|trois|5|cinq|10|dix)|classement|podium|leaderboard)(?:\s+(?:du mois|de la semaine|du serveur|en vocal|des reactions|xp|de l xp))*$|\bqui\s+(?:est|c est)?\s*(?:le\s+|la\s+)?(?<first>n 1|n1|no 1|num 1)\b|\b(?:c est quoi le|c est qui le|montre(?: moi)? le|donne(?: moi)? le|^le|^ton|t as le)\s+(?:top\s*(?:3|trois|5|cinq|10|dix)|classement|leaderboard|podium)\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TopRegex();

    // Their own place (MyStats), or another ranking (the quiz has its own, a race is a game).
    [GeneratedRegex(@"\b(?:je suis|j en suis|suis je|ma place|mon rang|mon classement|mon niveau)\b|\b(?:quiz|course|partie|game|match|tour|manche|round|tournoi|jeu|pari|plynling|plynlings)\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex NotTopRegex();

    // What may follow « qui est premier »: the ranking, the server, a window, and politeness.
    [GeneratedRegex(@"^(?:(?:du|au|sur le|dans le|de ton|de mon)\s+(?:classement|serveur|leaderboard|top)|ici|sur le serveur|en xp|en vocal|en voc|en niveau|en reactions?|de tous|de tout le monde|de tout le serveur|cette semaine|ce mois(?:\s+ci)?|de la semaine|du mois|depuis toujours|en ce moment|actuellement|stp|svp|syncs?|alors|\s)+$",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TopAfterRegex();

    // Which ranking and which window, said along with it.
    [GeneratedRegex(@"^(?:qui|c est qui|montre|donne)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TopAskedRegex();
    [GeneratedRegex(@"\b(?:vocal|voc)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TopVoiceRegex();
    [GeneratedRegex(@"\breactions?\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TopReactionsRegex();
    [GeneratedRegex(@"\b(?:cette semaine|de la semaine|sur la semaine|7 jours|sept jours)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TopWeekRegex();
    [GeneratedRegex(@"\b(?:ce mois|du mois|sur le mois|30 jours|trente jours|mensuel)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TopMonthRegex();

    /// <summary>« qui est premier ? »: the ranking and period asked (XP all-time unless said), or null.
    /// Asked only: a « ? », or opening on « qui », « c'est qui », « montre », « donne ».</summary>
    public static TopAsk? ReadTop(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            var text = Fold(content);
            if (TopRegex().Match(text) is not { Success: true } m || NotTopRegex().IsMatch(text)) return null;
            var asked = content.Contains('?') || TopAskedRegex().IsMatch(text);
            if (!asked) return null;
            // « qui est premier ? » is the server's; « le premier arrivé », « le meilleur bot » are not:
            // after it, only the ranking, the server or a window.
            if (m.Groups["first"].Success)
            {
                var after = text[(m.Index + m.Length)..].Trim();
                if (after.Length > 0 && !TopAfterRegex().IsMatch(after)) return null;
            }

            var view = TopVoiceRegex().IsMatch(text) ? LeaderboardView.Voice
                : TopReactionsRegex().IsMatch(text) ? LeaderboardView.Reactions
                : LeaderboardView.Xp;
            var period = TopWeekRegex().IsMatch(text) ? StatsPeriod.Week
                : TopMonthRegex().IsMatch(text) ? StatsPeriod.Month
                : StatsPeriod.AllTime;
            return new TopAsk(view, period);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }
}
