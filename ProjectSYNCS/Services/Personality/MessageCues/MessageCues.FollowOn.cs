using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// « et Luca ? », « pourquoi ? » right after one of her answers: the grammar is FollowOn's, what the message already
// means alone is decided here.
internal static partial class MessageCues
{
    /// <summary>
    /// The follow-up a message is (<see cref="FollowOn.Read"/>), or null: never one with an answer of its own
    /// (« et mes cailloux ? », « et toi, ça va ? », « t'es sûre ? »), nor an insult. Her rival's name is one by
    /// itself, but not here: « et Quokka ? » asks.
    /// </summary>
    public static FollowOnAsk? ReadFollowOn(string content, ulong selfId, DateTimeOffset now)
    {
        if (FollowOn.Read(content, selfId, now) is not { } ask) return null;
        // « et LoL ? » reads as a laugh, « pourquoi pas LoL ? » as a maybe, « et @Luca ? » as a tag and nothing else,
        // « tu peux expliquer ? » as a request for nothing she does, « pourquoi t'aimes pas LoL ? » as an opinion asked.
        var alone = ReadIntent(content);
        if (alone is not (ChatIntent.None or ChatIntent.Question or ChatIntent.LowEffort or ChatIntent.Sharing or ChatIntent.Laughter or ChatIntent.Maybe)
            && !(alone is ChatIntent.Request or ChatIntent.Opinion && ask.Kind == FollowOnKind.Why)) return null;
        return IsMean(content.Replace("quokka", "", StringComparison.OrdinalIgnoreCase).Replace("quoka", "", StringComparison.OrdinalIgnoreCase))
            ? null
            : ask;
    }
}
