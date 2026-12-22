using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>Someone's pending reminders and the menu that cancels one: /reminders, its redraw after a cancel, the list asked for in chat.</summary>
public static class RemindCards
{
    public static async Task<(Embed Embed, MessageComponent Buttons)> BuildListAsync(PersonalReminderStore store, ulong userId)
    {
        var pending = await store.GetPendingAsync(userId);
        var embed = new EmbedBuilder().WithTitle("⏰ Tes rappels").WithColor(Color.Gold);
        if (pending.Count == 0)
        {
            embed.WithDescription("Aucun rappel en attente. `/remindme` pour en créer un.");
            return (embed.Build(), new ComponentBuilder().Build());
        }

        // A select holds 25 options, and the description is capped well under 4096.
        var shown = pending.Take(25).ToList();
        embed.WithDescription(string.Join("\n", shown.Select(r =>
            $"<t:{r.DueAt.ToUnixTimeSeconds()}:f> — {FrenchText.Clip(FrenchText.OneLine(r.Text), 80)}{Whose(r, userId, true)}")));
        if (pending.Count > shown.Count)
            embed.WithFooter($"… et {FrenchText.Count(pending.Count - shown.Count, "autre", "autres")}");

        var menu = new SelectMenuBuilder()
            .WithCustomId("rem:cancel")
            .WithPlaceholder("Annuler un rappel…");
        foreach (var r in shown)
            menu.AddOption(FrenchText.Clip(FrenchText.OneLine(r.Text), 100), r.Id.ToString(),
                description: AppTime.ToZoned(r.DueAt).ToString("dd'/'MM HH':'mm") + Whose(r, userId, false));
        return (embed.Build(), new ComponentBuilder().WithSelectMenu(menu).Build());
    }

    // A reminder asked for someone else, or by someone else (« syncs, rappelle à @Luca de… »). Tags
    // in the embed (an embed never pings), words in the select, which can't show one.
    private static string Whose(PersonalReminder r, ulong userId, bool tags)
    {
        if (r.AskedById == 0 || r.AskedById == r.UserId) return string.Empty;
        if (r.UserId == userId) return tags ? $" · de la part de <@{r.AskedById}>" : " · de la part de quelqu'un";
        return tags ? $" · pour <@{r.UserId}>" : " · pour quelqu'un d'autre";
    }
}
