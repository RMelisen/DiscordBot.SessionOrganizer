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
        if (_offers.Take(idText, Context.User.Id, "`/arcade`", out var offer) is { } refusal)
        {
            await RespondAsync(refusal, ephemeral: true);
            return;
        }

        var opened = false;
        try
        {
            opened = await StartOfferedAsync(offer);
        }
        finally
        {
            // Refused (a balance, a game already running, an opponent gone): the offer stays, so they can
            // click again once it's settled.
            if (!opened) _offers.PutBack(offer);
        }
        if (!opened) return;

        // Her answer keeps its line. The click's own response is the game's card, so her message is
        // edited as a message.
        try
        {
            await ((SocketMessageComponent)Context.Interaction).Message.ModifyAsync(m => m.Rewrite(buttons: ChatOffers.Done("Partie lancée")));
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not grey out a chat game's button.");
        }
    }

    // Runs the command; true when a game opened, false when it answered with a refusal.
    private async Task<bool> StartOfferedAsync(ChatOffer offer)
    {
        IUser? opponent = null;
        if (offer.TargetId != 0 && (opponent = Context.Guild.GetUser(offer.TargetId)) is null)
        {
            await RespondAsync("Je ne trouve plus ton adversaire sur le serveur.", ephemeral: true);
            return false;
        }

        var stake = (int)offer.Amount;
        return offer.Game switch
        {
            ChallengeGame.Quote => await StartQuoteAsync(),
            ChallengeGame.TicTacToe => await StartBoardAsync(BoardKind.TicTacToe, opponent, stake),
            ChallengeGame.Connect4 => await StartBoardAsync(BoardKind.Connect4, opponent, stake),
            _ => await StartDuelAsync(opponent ?? Context.Client.CurrentUser, Math.Clamp(stake, Duel.MinStake, Duel.MaxStake)),
        };
    }
}
