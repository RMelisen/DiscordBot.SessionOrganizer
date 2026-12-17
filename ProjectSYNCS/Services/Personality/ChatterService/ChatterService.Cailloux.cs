using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

internal sealed partial class ChatterService
{
    // ---- The cailloux, asked in chat: « mon daily », « donne 50 cailloux à @Luca » -----------------
    // /daily is claimed at once (it's theirs, and /daily's own answer is public): the same claim and
    // the same text as the command and the ;daily shortcut. A payment is offered behind a green button
    // only the asker can press (`chatreq:pay:`), with the tax said before the click; /pay's own rules
    // run at the click.

    private async Task<bool> ClaimDailyAsync(SocketUserMessage message, ChatPath path)
    {
        var guild = ((SocketGuildChannel)message.Channel).Guild;
        var now = DateTimeOffset.UtcNow;
        await using var scope = _services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<PebbleService>()
            .ClaimDailyAsync(guild.Id, message.Author.Id, now, Random.Shared);
        var chouchou = await _chouchous.IsFavouriteAsync(guild.Id, message.Author.Id, now);
        var (text, _) = EconomyModule.DailyReply(result, message.Author.Id, chouchou, _picker);
        return await ReplyActionAsync(message, path, RequestTopic.Daily, text, "a daily claimed from chat");
    }

    // Who a chat ask names: a tag, the author of the message replied to, or a typed name matching one
    // member (MemberName). Null with the line to answer instead (nobody, several, a bot), or 0 for her.
    private (ulong? Id, string? Refusal) ResolveTarget(SocketUserMessage message, SocketGuild guild, ulong? tag,
        string typed, bool replied, string botRefusal)
    {
        var selfId = _client.CurrentUser.Id;
        IUser? user;
        if (replied) user = message.ReferencedMessage?.Author;
        else if (tag is { } id) user = message.MentionedUsers.FirstOrDefault(u => u.Id == id) ?? (IUser?)guild.GetUser(id);
        else
        {
            var (found, name) = FindMember(guild, typed);
            if (found.Count != 1)
            {
                var pool = found.Count == 0 ? BotResponses.ReminderForUnknownLines : BotResponses.ReminderForAmbiguousLines;
                return (null, string.Format(_picker.Pick(pool), Discord.Format.Sanitize(name)));
            }
            user = guild.GetUser(found[0]);
        }
        if (user is null) return (null, "Je ne trouve pas cette personne sur le serveur.");
        if (user.Id == selfId) return (0, null);
        if (user.IsBot) return (null, botRefusal);
        return (user.Id, null);
    }

    private async Task<bool> OfferPayAsync(SocketUserMessage message, ChatPath path)
    {
        if (message.Author is not SocketGuildUser author) return false;
        if (ChatActions.ReadPay(message.Content ?? string.Empty) is not { } ask) return false;
        if (ask.ToHer)
            return await ReplyActionAsync(message, path, RequestTopic.Pay, EconomyModule.PayBotRefusal, "a payment to her");

        var (target, refusal) = ResolveTarget(message, author.Guild, ask.TargetTag, ask.TargetName, ask.ToReplied,
            EconomyModule.PayBotRefusal);
        var problem = refusal
            ?? (target == 0 ? EconomyModule.PayBotRefusal : null)
            ?? (target == author.Id ? EconomyModule.PaySelfRefusal : null)
            ?? (ask.Amount < PebbleEconomy.PayMin ? $"Le minimum, c'est {PebbleEconomy.Cailloux(PebbleEconomy.PayMin)}." : null)
            ?? (ask.Amount > PebbleEconomy.PayDailyCap
                ? $"C'est {PebbleEconomy.Cailloux(PebbleEconomy.PayDailyCap)} par jour au maximum." : null);
        if (problem is not null)
            return await ReplyActionAsync(message, path, RequestTopic.Pay, problem, "a payment refused before the offer");

        var tax = PebbleEconomy.PayTax(ask.Amount);
        var id = _offers.Add(new ChatOffer(author.Id, string.Empty, null, Array.Empty<string>(), TargetId: target!.Value,
            Amount: ask.Amount));
        var line = string.Format(_picker.Pick(BotResponses.PayOfferLines), $"**{PebbleEconomy.Cailloux(ask.Amount)}**",
            $"<@{target}>", PebbleEconomy.Cailloux(tax), PebbleEconomy.Cailloux(ask.Amount + tax));
        var components = new ComponentBuilder()
            .WithButton("Donner", $"chatreq:pay:{id}", ButtonStyle.Success, new Emoji("💸")).Build();
        return await SendActionAsync(message, path, RequestTopic.Pay, line, components);
    }
}
