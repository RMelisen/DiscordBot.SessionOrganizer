using ProjectSYNCS.Services;

namespace ProjectSYNCS.Helpers;

// Which way a chat message reached her (ChatterService): a reply to one of her messages, an
// @mention, or her name said untagged.
public enum ChatPath
{
    Reply,
    Mention,
    Name,
}

/// <summary>
/// Every kind of chat answer she gives, as the string key `/debug answers` counts it by
/// (ChatAnswerStat). Pure: the keys live here and nowhere else.
/// </summary>
/// <remarks>
/// <b>Stored keys, so append-only</b> (root CLAUDE.md, Data): renaming one orphans its rows. The
/// builders put an enum's <i>name</i> in the key, so ChatIntent, ReplyContext, ChatFact and
/// CardReplyIntent may be reordered but never renamed.
/// </remarks>
public static class AnswerKinds
{
    public const string Nice = "nice";
    public const string Greeting = "greeting";
    public const string Reference = "reference";
    public const string Tata = "tata";
    // A /bribe chouchou's warm line (ChouchouGreetings / ChouchouReplies), like Tata's a stand-in.
    public const string Chouchou = "chouchou";
    public const string Comeback = "comeback";
    public const string PapaComeback = "papa:comeback";
    public const string PapaMean = "papa:mean";
    public const string PapaGreeting = "papa:greeting";
    public const string Interrogation = "interrogation";
    public const string TalkedAbout = "talked-about";
    public const string PapaTalkedAbout = "papa:talked-about";
    public const string Backbite = "backbite";
    public const string Rescue = "rescue";
    public const string Shutdown = "shutdown";
    // « je vais te ban »: the shutdown threat's twin (BanThreat*).
    public const string Ban = "ban";
    public const string Inabot = "inabot";
    public const string Breakdown = "breakdown";
    public const string StreakNudge = "streak:nudge";
    public const string StreakEnd = "streak:end";
    public const string StreakSulk = "streak:sulk";
    public const string PapaRaspberry = "papa:pet-raspberry";
    public const string PapaChild = "papa:pet-child";
    // Told « chut » in that channel: a sulk reaction instead of words (ChatHush).
    public const string Hushed = "hushed";
    // A word or two answering one of her open questions (OpenAnswerLines).
    public const string OpenAnswer = "open-answer";
    // A greeting from someone back after three weeks or more (ReturningGreetings, LongAbsence).
    public const string Returning = "returning";
    public const string PapaReturning = "papa:returning";
    // A reply to one of her messages hours or days old (LateReplyLines, LateReply).
    public const string LateReply = "late-reply";
    public const string PapaLateReply = "papa:late-reply";
    // Her name said untagged, in what was said about her (MessageCues.ReadNameTalk): someone defending
    // her, Papa working on her, ship talk.
    public const string Defended = "talked-about:defended";
    public const string PapaDefended = "papa:defended";
    public const string PapaWorksOnHer = "papa:works-on-her";
    public const string ShipTalk = "talked-about:ship";
    public const string Dig = "talked-about:dig";
    public const string PapaDig = "papa:dig";
    // « demande à syncs », « syncs est du côté de @Luca », a laugh about her (TalkedAbout*Lines).
    public const string Consulted = "talked-about:consulted";
    public const string Sides = "talked-about:sides";
    public const string PapaSides = "papa:sides";
    public const string Laughed = "talked-about:laughed";
    // « les logs de syncs », « pour refroidir syncs »: her insides talked about (TalkedAboutInsidesLines).
    // From Papa it is his work on her, counted PapaWorksOnHer.
    public const string Insides = "talked-about:insides";
    // One of her commands written as a message (« /visit syncs »): where to type it (TypedCommandLines).
    public const string TypedCommand = "typed-command";
    // A reply under the morning hello struck by its fun fact (FunFactReactionLines).
    public const string FunFactReaction = "context:MorningHello:fun-fact";

    // « et Luca ? », « pourquoi ? » picking up from her last answer (FollowOn).
    public const string FollowOnAnd = "follow:and";
    public const string FollowOnWhy = "follow:why";

    internal static string Intent(ChatIntent intent) => "intent:" + intent;
    // A request she acted on (a session or vote offered, a reminder saved, teams dealt), apart from
    // the requests she only pointed at a command for (intent:Request).
    internal static string Request(RequestTopic topic) => "request:" + topic;
    public static string Context(ReplyContext context) => "context:" + context;
    public static string Fact(ChatFact fact) => "fact:" + fact;
    internal static string Card(CardReplyIntent intent) => "card:" + intent;

    public static string Key(ChatPath path) => path switch
    {
        ChatPath.Reply => "reply",
        ChatPath.Mention => "mention",
        _ => "name",
    };

    /// <summary>
    /// Whether this answer means she found nothing specific to say: the plain fallbacks, and the
    /// fact and nudge lines that stood in for one. These are the messages worth reading to find
    /// what she should learn next (UnansweredLog).
    /// </summary>
    public static bool IsUnrecognised(string kind) =>
        kind is Reference or Tata or Chouchou or Comeback or PapaComeback or Interrogation or TalkedAbout or PapaTalkedAbout
            or StreakNudge
        || kind.StartsWith("fact:", StringComparison.Ordinal);
}
