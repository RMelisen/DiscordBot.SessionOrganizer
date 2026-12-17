using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// « Lancer la partie », under her answer to « je défie @Luca au morpion » or « lance un qui a dit ça »
// (ChatterService.Games, ChatOffers): the command's own code, run from the click, so a game started
// from chat has the same checks (balances, one game at a time) and the same card, posted as a new
// message (the click's response). Only the asker may press; her button then greys out.
public partial class ArcadeModule
{
    [ComponentInteraction("chatreq:arcade:*", ignoreGroupNames: true)]
    public async Task OnChatGameAsync(string idText)
    {
        if (!int.TryParse(idText, out var id) || !_offers.TryGet(id, out var offer))
        {
            await RespondAsync(ChatOfferText.Expired("`/arcade`"), ephemeral: true);
            return;
        }
        if (offer.AskerId != Context.User.Id)
        {
            await RespondAsync(_picker.Pick(BotResponses.RequestNotYoursLines), ephemeral: true);
            return;
        }
        if (!_offers.TryTake(id, out offer))
        {
            await RespondAsync("C'est déjà lancé.", ephemeral: true);
            return;
        }

        IUser? opponent = null;
        if (offer.TargetId != 0)
        {
            opponent = Context.Guild.GetUser(offer.TargetId);
            if (opponent is null)
            {
                await RespondAsync("Je ne trouve plus ton adversaire sur le serveur.", ephemeral: true);
                return;
            }
        }

        var stake = (int)offer.Amount;
        var before = _tables.All<ArcadeGame>().Select(g => g.Id).ToHashSet();
        switch (offer.Game)
        {
            case ChallengeGame.Quote:
                await QuoteAsync();
                break;
            case ChallengeGame.TicTacToe:
                await StartBoardAsync(BoardKind.TicTacToe, opponent, stake);
                break;
            case ChallengeGame.Connect4:
                await StartBoardAsync(BoardKind.Connect4, opponent, stake);
                break;
            default:
                await DuelAsync(opponent ?? Context.Client.CurrentUser, Math.Clamp(stake, Duel.MinStake, Duel.MaxStake));
                break;
        }

        // Opened: a new table, or a duel card that isn't a private refusal. Refused (a balance, a game
        // already running): the offer stays, so they can click again once it's settled.
        bool opened;
        try
        {
            opened = offer.Game == ChallengeGame.Duel
                ? (await GetOriginalResponseAsync()).Flags?.HasFlag(MessageFlags.Ephemeral) != true
                : _tables.All<ArcadeGame>().Any(g => g.GuildId == Context.Guild.Id && !before.Contains(g.Id));
        }
        catch (Exception)
        {
            opened = true;
        }
        if (!opened)
        {
            _offers.PutBack(id, offer);
            return;
        }

        // Her answer keeps its line; its button greys out.
        try
        {
            await ((SocketMessageComponent)Context.Interaction).Message.ModifyAsync(m => m.Components =
                new ComponentBuilder().WithButton("Partie lancée", $"chatreq:done:{Context.Interaction.Id}", ButtonStyle.Secondary,
                    disabled: true).Build());
        }
        catch (Exception ex)
        {
            (_services.GetService(typeof(ILogger<ArcadeModule>)) as ILogger)?.LogDebug(ex, "Could not grey out a chat game's button.");
        }
    }
}
