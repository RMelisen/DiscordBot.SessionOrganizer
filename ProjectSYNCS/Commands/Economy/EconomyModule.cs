using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// The cailloux commands. Guild-only: a wallet belongs to one server.
[CommandContextType(InteractionContextType.Guild)]
public class EconomyModule : SyncsModuleBase
{
    private readonly PebbleService _pebbles;
    private readonly ResponsePicker _picker;
    private readonly ChouchouBook _chouchous;

    public EconomyModule(PebbleService pebbles, ResponsePicker picker, ChouchouBook chouchous)
    {
        _pebbles = pebbles;
        _picker = picker;
        _chouchous = chouchous;
    }

    // Public, in her voice: routine actions are public because they happen in a
    // dedicated channel. Works without owning a Plynling — people save up before
    // adopting, and keep earning after a death.
    [SlashCommand("work", "Travailler pour gagner des cailloux (toutes les 4 h)")]
    public async Task WorkAsync()
    {
        var now = DateTimeOffset.UtcNow;
        var result = await _pebbles.WorkAsync(Context.Guild.Id, Context.User.Id, PebbleEconomy.RollWorkPay(), now);
        var (text, refused) = WorkReply(result, _picker);
        if (refused)
            await RespondAsync(text, ephemeral: true);
        else
            await RespondAsync(text, allowedMentions: AllowedMentions.None);
    }

    // What /work answers, shared with the ;work shortcut (PlynlingShortcutService). A refusal is
    // shown privately — or as a passing reply, from the shortcut. A graced shift opens on her pout.
    public static (string Text, bool Refused) WorkReply(WorkResult result, ResponsePicker picker)
    {
        if (!result.Paid) return (PlynlingText.WorkCooldown(result.NextWorkAt), true);

        var line = string.Format(picker.Pick(BotResponses.WorkLines),
            $"+{PebbleEconomy.Cailloux(result.Amount)}");
        if (result.Graced) line = $"{picker.Pick(BotResponses.WorkGraceLines)}\n{line}";
        var hint = result.WorkReminder ? "" : " · 🔔 rappel en MP : `/balance`";
        return ($"{line}\n-# Solde : {PebbleEconomy.Cailloux(result.Balance)} · prochain service <t:{result.NextWorkAt.ToUnixTimeSeconds()}:R>{hint}",
            false);
    }

    // Public, like /work: the streak is something to show. Deferred, since the claim writes before
    // anything shows; a refusal stays private (the deferred reply is deleted, then a private follow-up).
    [SlashCommand("daily", "Ta récompense du jour, qui grandit avec ta série")]
    public async Task DailyAsync()
    {
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var result = await _pebbles.ClaimDailyAsync(Context.Guild.Id, Context.User.Id, now, Random.Shared);
        var chouchou = await _chouchous.IsFavouriteAsync(Context.Guild.Id, Context.User.Id, now);
        var (text, refused) = DailyReply(result, Context.User.Id, chouchou, _picker);
        if (refused)
        {
            await DeleteOriginalResponseAsync();
            await FollowupAsync(text, ephemeral: true, allowedMentions: AllowedMentions.None);
        }
        else
        {
            await ModifyOriginalResponseAsync(m =>
            {
                m.Content = text;
                m.AllowedMentions = AllowedMentions.None;
            });
        }
    }

    // What /daily answers, shared with the ;daily shortcut. « trouvé : » rather than an agreed
    // participle, because items carry no grammatical gender. A claim opens on one of her lines (Papa,
    // Tata and a /bribe chouchou have their own, BotResponses.DailyPool); a refusal stays bare.
    public static (string Text, bool Refused) DailyReply(DailyResult result, ulong userId, bool chouchou, ResponsePicker picker)
    {
        if (!result.Claimed)
            return ($"Déjà réclamé aujourd'hui. Prochain `/daily` <t:{result.NextClaimAt.ToUnixTimeSeconds()}:R> · série : {DailyStreak.Days(result.Streak)}", true);

        var text = $"{picker.Pick(BotResponses.DailyPool(userId, chouchou))}\nSérie : {DailyStreak.Days(result.Streak)}\n+{PebbleEconomy.Cailloux(result.Amount)}";
        if (result.Doubled) text += "\n🫙 Journée double, grâce au bocal !";
        if (result.Find is { } find)
            text = PlynlingText.FindLines($"{text}  ·  trouvé : {PlynlingText.ItemLabel(find.Item)}", find, userId);
        // Like /work's footer: the hint goes once the morning DM is on.
        if (!result.DailyReminder) text += "\n-# 🔔 rappel en MP chaque matin : `/balance`";
        return (text, false);
    }

    // Private: balances are nobody else's business, and nothing in v1 needs a rich list.
    // The passive line makes the cap visible rather than mysterious. Ephemeral, so whoever clicks
    // its reminder button (EconomyComponentHandler) is its owner.
    [SlashCommand("balance", "Voir tes cailloux (visible par toi seul)")]
    public async Task BalanceAsync()
    {
        var balance = await _pebbles.GetBalanceAsync(Context.Guild.Id, Context.User.Id);
        var (text, components) = BalanceCard(balance, DateTimeOffset.UtcNow, null);
        await RespondAsync(text, components: components, ephemeral: true);
    }

    public const string RemindOnId = "bal:remind:on";
    public const string RemindOffId = "bal:remind:off";
    public const string DailyRemindOnId = "bal:daily:on";
    public const string DailyRemindOffId = "bal:daily:off";

    // /balance's card, shared with the reminder buttons' redraw. A button names the action, not the
    // state; the state lines say where each stands. Two reminders, so each label names its command.
    public static (string Text, MessageComponent Components) BalanceCard(PebbleBalance balance, DateTimeOffset now, string? notice)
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
        streakAtStake > 0 ? $"{line}\n-# Série en cours : {DailyStreak.Days(streakAtStake)}" : line;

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

    // Public when it goes through, so the gift is seen; both people as pills, never pinged. The amount
    // and the tax are capped at the option too, so Discord refuses them before anything runs. Deferred,
    // since the save comes before anything shows; a refusal stays private, like /daily's.
    [SlashCommand("pay", "Donner des cailloux à quelqu'un (taxe de 10 %)")]
    public async Task PayAsync(
        [Summary("member", "Qui reçoit les cailloux")] IUser member,
        [Summary("amount", "Combien (la taxe de 10 % s'ajoute, à ta charge)"), MinValue(PebbleEconomy.PayMin), MaxValue(PebbleEconomy.PayDailyCap)] long amount)
    {
        if (member.Id == Context.User.Id)
        {
            await RespondAsync(PaySelfRefusal, ephemeral: true);
            return;
        }
        if (member.IsBot)
        {
            await RespondAsync(PayBotRefusal, ephemeral: true);
            return;
        }

        await DeferAsync();
        var result = await _pebbles.PayAsync(Context.Guild.Id, Context.User.Id, member.Id, amount, DateTimeOffset.UtcNow);
        var (text, refused) = PayReply(result, Context.User.Id, member.Id);
        if (refused)
        {
            await DeleteOriginalResponseAsync();
            await FollowupAsync(text, ephemeral: true, allowedMentions: AllowedMentions.None);
        }
        else
        {
            await ModifyOriginalResponseAsync(m =>
            {
                m.Content = text;
                m.AllowedMentions = AllowedMentions.None;
            });
        }
    }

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
