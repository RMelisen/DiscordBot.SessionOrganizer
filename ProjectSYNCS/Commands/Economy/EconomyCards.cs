using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>What the cailloux commands show besides a gain (<see cref="EarningService"/>): the /balance card, the reminder DMs, /pay's answer.</summary>
public static class EconomyCards
{
    public const string RemindOnId = "bal:remind:on";
    public const string RemindOffId = "bal:remind:off";
    public const string DailyRemindOnId = "bal:daily:on";
    public const string DailyRemindOffId = "bal:daily:off";

    // /balance's card, shared with the reminder buttons' redraw. A button names the action, not the
    // state; the state lines say where each stands. Two reminders, so each label names its command.
    public static (string Text, MessageComponent Buttons) BalanceCard(PebbleBalance balance, DateTimeOffset now, string? notice)
    {
        var work = balance.NextWorkAt is { } next && next > now
            ? $"<t:{next.ToUnixTimeSeconds()}:R>"
            : "disponible maintenant";
        static string State(bool on) => on ? "🔔 activé" : "🔕 désactivé";

        var text =
            $"🪨 **{PebbleEconomy.Cailloux(balance.Balance)}**\n" +
            $"Prochain `/work` : {work}\n" +
            $"Rappel en MP quand ton service est prêt : {State(balance.WorkReminder)}\n" +
            $"Rappel en MP le matin pour ton `/daily` : {State(balance.DailyReminder)}\n" +
            $"Cailloux passifs aujourd'hui : {balance.PassiveToday} / {PebbleEconomy.PassiveDailyCap}";
        if (notice is not null) text += $"\n\n{notice}";

        var workButton = balance.WorkReminder
            ? new ButtonBuilder("Couper le rappel /work", RemindOffId, ButtonStyle.Secondary, emote: new Emoji("🔕"))
            : new ButtonBuilder("Rappel /work", RemindOnId, ButtonStyle.Primary, emote: new Emoji("🔔"));
        var dailyButton = balance.DailyReminder
            ? new ButtonBuilder("Couper le rappel /daily", DailyRemindOffId, ButtonStyle.Secondary, emote: new Emoji("🔕"))
            : new ButtonBuilder("Rappel /daily", DailyRemindOnId, ButtonStyle.Primary, emote: new Emoji("🔔"));
        return (text, new ComponentBuilder().WithButton(workButton).WithButton(dailyButton).Build());
    }

    public const string RemindOnNotice =
        "🔔 C'est noté. Je t'écris en MP à la fin de chaque repos.\n-# Il faut que tes MP soient ouverts aux membres du serveur.";
    public const string RemindOffNotice = "🔕 Plus de rappel en MP pour le `/work`.";
    public const string DailyRemindOnNotice =
        "🔔 C'est noté. Chaque matin, si ton `/daily` t'attend encore, je t'écris en MP.\n-# Il faut que tes MP soient ouverts aux membres du serveur.";
    public const string DailyRemindOffNotice = "🔕 Plus de rappel en MP pour le `/daily`.";

    // The /daily reminder DM's « Réclamer », for the server the reminder is about (a DM has no guild,
    // so the id carries it). EconomyComponentHandler answers it like « Travailler ».
    public const string DailyFromDmPrefix = "daily:dm:";

    // The DM's text: her line, then the streak a claim today carries on (none when it would start
    // over, DailyStreak.StreakAtStake). The line is sent as is, no placeholder.
    public static string DailyReadyText(string line, int streakAtStake) =>
        streakAtStake > 0 ? $"{line}\n-# Série en cours : {FrenchText.Days(streakAtStake)}" : line;

    public static MessageComponent DailyReadyComponents(ulong guildId) =>
        new ComponentBuilder().WithButton("Réclamer", $"{DailyFromDmPrefix}{guildId}", ButtonStyle.Primary).Build();

    // The reminder DM's buttons: the shift itself, or the shift then a forage (/plynling forage, no
    // place), for the server the reminder is about (a DM has no guild, so the id carries it).
    // EconomyComponentHandler answers both. The second only for a member with a living Plynling when
    // the DM goes out; one who loses it before clicking gets the forage refusal, the shift still paid.
    public const string WorkFromDmPrefix = "work:dm:";
    public const string WorkForageFromDmPrefix = "work:dmforage:";

    public static MessageComponent WorkReadyComponents(ulong guildId, bool hasPlynling)
    {
        var buttons = new ComponentBuilder()
            .WithButton("Travailler", $"{WorkFromDmPrefix}{guildId}", ButtonStyle.Primary);
        if (hasPlynling)
            buttons.WithButton("Travailler et fouiller", $"{WorkForageFromDmPrefix}{guildId}", ButtonStyle.Primary);
        return buttons.Build();
    }

    public const string WorkFromDmGone = "Tu n'es plus sur ce serveur. Pas de serveur, pas de boulot.";
    public const string DailyFromDmGone = "Tu n'es plus sur ce serveur. Pas de serveur, pas de récompense.";

    public const string PaySelfRefusal = "Te payer toi-même ? Ça s'appelle garder ses cailloux.";
    public const string PayBotRefusal = "Les bots n'ont pas de porte-monnaie. Moi non plus, d'ailleurs.";

    // What /pay answers. The refusals name the number that settles it: the total with the tax, or
    // what is left of today's cap.
    public static (string Text, bool Refused) PayReply(PayResult result, ulong fromId, ulong toId) => result.Outcome switch
    {
        PayOutcome.Paid =>
            ($"💸 <@{fromId}> a donné **{PebbleEconomy.Cailloux(result.Amount)}** à <@{toId}> · taxe : {PebbleEconomy.Cailloux(result.Tax)}", false),
        PayOutcome.Self => (PaySelfRefusal, true),
        PayOutcome.TooSmall =>
            ($"Le minimum, c'est {PebbleEconomy.Cailloux(PebbleEconomy.PayMin)}.", true),
        PayOutcome.TooPoor =>
            ($"Il te faut {PebbleEconomy.Cailloux(result.Amount + result.Tax)} (dont {PebbleEconomy.Cailloux(result.Tax)} de taxe), et tu en as {PebbleEconomy.Cailloux(result.Balance)}.", true),
        _ when result.RoomLeft == 0 =>
            ($"Tu as déjà donné {PebbleEconomy.Cailloux(PebbleEconomy.PayDailyCap)} aujourd'hui, le maximum. Reviens après minuit.", true),
        // Room left, but less than the minimum: suggesting it would only earn a second refusal.
        _ when result.RoomLeft < PebbleEconomy.PayMin =>
            ($"Il te reste {PebbleEconomy.Cailloux(result.RoomLeft)} à donner aujourd'hui, sous le minimum de {PebbleEconomy.Cailloux(PebbleEconomy.PayMin)}. Reviens après minuit.", true),
        _ =>
            ($"Tu ne peux plus donner que {PebbleEconomy.Cailloux(result.RoomLeft)} aujourd'hui (maximum {PebbleEconomy.Cailloux(PebbleEconomy.PayDailyCap)} par jour).", true),
    };
}
