namespace ProjectSYNCS.Services;

// Pools for one category; the index of every pool is in BotResponses.cs.
internal static partial class BotResponses
{
    // Added under every morning hello, on its own line, through Helpers/Core/DailyRotation.
    // Spent at one a day, so the pool needs to stay large. Every fact must be true — the joke is her commentary, or that the
    // fact is useless, never that it's made up. Each line brings its own lead-in.
    // No string.Format placeholder.
    // The facts live in one method per theme file (FunFacts.Tech, .World, .Culture, .Oddities), joined here: a static
    // field never reads a static field from another file. Start a new theme file before one passes ~40 KB.
    public static readonly string[] MorningFunFacts =
    [
        .. FunFactsTechAndGames(),
        .. FunFactsWorld(),
        .. FunFactsCulture(),
        .. FunFactsOddities(),
    ];
}
