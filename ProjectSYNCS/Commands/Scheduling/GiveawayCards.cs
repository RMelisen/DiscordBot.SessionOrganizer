using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Commands;

// The giveaway card, the one render path for it: the command, the buttons, the draw and PostedCards. Static
// and Context-free, so the checks can build it.
public static class GiveawayCards
{
    // How many entrants the card lists before summarising the rest. Bounded by the
    // 1024-character embed field limit, and by not wanting the card to be a wall.
    private const int MaxEntrantsShown = 20;

    public static (Embed Embed, MessageComponent Buttons) Build(Giveaway giveaway) => (BuildEmbed(giveaway), BuildButtons(giveaway));

    private static Embed BuildEmbed(Giveaway giveaway)
    {
        var embed = new EmbedBuilder()
            .WithTitle($"🎉 {giveaway.Prize}")
            .WithColor(giveaway.IsClosed ? Color.DarkGrey : Color.Gold)
            .WithFooter($"ID #{giveaway.Id} · {FrenchText.Count(giveaway.WinnerCount, "gagnant", "gagnants")}");

        if (giveaway.Description.Length > 0)
            embed.WithDescription(giveaway.Description);

        if (!giveaway.IsClosed)
        {
            // Both forms of the same instant: the client renders each in the reader's
            // own locale and timezone, so nothing here is formatted server-side.
            embed.AddField("Fin", $"{Relative(giveaway.EndsAt)} ({Absolute(giveaway.EndsAt)})");
            AddEntrantsField(embed, giveaway);
            return embed.Build();
        }

        var winners = giveaway.Entries.Where(e => e.IsWinner).ToList();

        embed.AddField("Terminé", Absolute(giveaway.EndsAt));
        AddEntrantsField(embed, giveaway);
        embed.AddField(
            FrenchText.Plural(winners.Count, "Gagnant", "Gagnants"),
            winners.Count == 0
                ? "Personne n'a participé. Gênant."
                : string.Join("\n", winners.Select(w => $"🏆 <@{w.UserId}>")));

        return embed.Build();
    }

    // The entrant roster, like a session card's. Mentions render as names and do *not*
    // ping from inside an embed, which is why no AllowedMentions is needed here.
    //
    // Capped, unlike the session card: an embed field holds 1024 characters and a
    // mention costs ~23 with its newline, so an unbounded list throws at send time once
    // a giveaway gets popular — and a giveaway is exactly the thing that attracts a
    // crowd, where a session is a handful of people.
    private static void AddEntrantsField(EmbedBuilder embed, Giveaway giveaway)
    {
        var entrants = giveaway.Entries.OrderBy(e => e.EnteredAt).ToList();

        if (entrants.Count == 0)
        {
            embed.AddField("Participants", $"Personne pour l'instant. Soyez le premier {Emotes.Sparkle}");
            return;
        }

        embed.AddField($"Participants ({entrants.Count})",
            FrenchText.Mentions(entrants.Select(e => e.UserId), "\n", MaxEntrantsShown));
    }

    private static MessageComponent BuildButtons(Giveaway giveaway)
    {
        // Nothing to click once it is drawn — the card carries the result. Same choice
        // the session card makes when a session is cancelled or already started, rather
        // than leaving a disabled button behind.
        if (giveaway.IsClosed) return new ComponentBuilder().Build();

        return new ComponentBuilder()
            .WithButton("Participer", $"giveaway:enter:{giveaway.Id}",
                ButtonStyle.Success, new Emoji("🎉"))
            .WithButton("Ne plus participer", $"giveaway:leave:{giveaway.Id}",
                ButtonStyle.Danger, new Emoji("✖️"))
            .Build();
    }

    private static string Relative(DateTimeOffset instant) =>
        TimestampTag.FromDateTimeOffset(instant, TimestampTagStyles.Relative).ToString();

    private static string Absolute(DateTimeOffset instant) =>
        TimestampTag.FromDateTimeOffset(instant, TimestampTagStyles.ShortDateTime).ToString();
}
