using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// The /tonight card, the one render path for it: the command, the buttons, midnight's close and PostedCards.
// Static and Context-free, so the checks can build it.
public static class TonightCards
{
    // How many names a field lists before « … et N autres » — the giveaway's cap, same reason.
    private const int MaxNamesShown = 20;

    public static (Embed Embed, MessageComponent Buttons) Build(TonightCall call) => (BuildEmbed(call), BuildButtons(call));

    private static Embed BuildEmbed(TonightCall call)
    {
        var title = string.IsNullOrEmpty(call.Game) ? "Qui est chaud ce soir ?" : $"{call.Game} — qui est chaud ce soir ?";
        var ts = call.StartsAt.ToUnixTimeSeconds();
        var inCount = TonightRules.CountIn(call);

        // Her line is chosen by the call's id, not the picker: the card is redrawn on every click
        // and must keep saying the same thing.
        string line;
        Color color;
        if (call.SessionEventId != 0)
        {
            line = "✅ C'est devenu une vraie session. Rendez-vous sur sa carte.";
            color = Color.DarkGrey;
        }
        else if (call.Closed)
        {
            line = StableRoll.Pick(BotResponses.TonightExpiredLines, call.Id, 41, 0);
            color = Color.DarkGrey;
        }
        else
        {
            line = StableRoll.Pick(BotResponses.TonightCardLines, call.Id, 40, 0);
            color = inCount >= call.Minimum ? Color.Green : Color.Orange;
        }

        var embed = new EmbedBuilder()
            .WithTitle(title)
            .WithDescription($"{line}\n\n" +
                             $"Rendez-vous <t:{ts}:t> (<t:{ts}:R>) · lancé par <@{call.OrganizerId}>\n" +
                             $"Il faut **{call.Minimum}** chauds pour lancer la session.")
            .AddField($"Chauds ({inCount}/{call.Minimum})", Names(call, TonightStatus.In), inline: true)
            .AddField("Peut-être", Names(call, TonightStatus.Maybe), inline: true)
            .AddField("Pas ce soir", Names(call, TonightStatus.Out), inline: true)
            .WithColor(color);
        return embed.Build();
    }

    private static string Names(TonightCall call, TonightStatus status)
    {
        var ids = call.Responses.Where(r => r.Status == status).OrderBy(r => r.AnsweredAt).Select(r => r.UserId).ToList();
        if (ids.Count == 0) return "—";
        return FrenchText.Mentions(ids, "\n", MaxNamesShown);
    }

    // No emotes on these buttons, at the owner's request. Each carries its own verb.
    private static MessageComponent BuildButtons(TonightCall call)
    {
        var builder = new ComponentBuilder();
        if (call.Closed) return builder.Build();

        builder.WithButton("Chaud", $"tonight:in:{call.Id}", ButtonStyle.Success, row: 0)
            .WithButton("Peut-être", $"tonight:maybe:{call.Id}", ButtonStyle.Secondary, row: 0)
            .WithButton("Pas ce soir", $"tonight:out:{call.Id}", ButtonStyle.Danger, row: 0);
        if (TonightRules.CountIn(call) >= call.Minimum)
            builder.WithButton("Créer la session", $"tonight:session:{call.Id}", ButtonStyle.Primary, row: 1);
        return builder.Build();
    }
}
