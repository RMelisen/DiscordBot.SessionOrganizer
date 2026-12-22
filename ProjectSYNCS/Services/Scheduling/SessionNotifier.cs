using Discord;
using Discord.WebSocket;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using Microsoft.Extensions.Logging;

namespace ProjectSYNCS.Services;

public static class SessionNotifier
{
    /// <summary>Tells everyone Joined or Maybe, by DM, that the session is cancelled. Never throws.</summary>
    public static async Task NotifyCancelledAsync(DiscordSocketClient client, SessionEvent session, ILogger logger)
    {
        var ts = session.ScheduledAt.ToUnixTimeSeconds();
        var text = $"La session **{Format.Sanitize(session.Title)}** prévue <t:{ts}:F> (<t:{ts}:R>) a été annulée.\n" +
                   "Mais, c'est pas grave ! (ง ͠ಥ_ಥ)ง";
        foreach (var participant in session.Participants.Where(p => p.Status is ParticipantStatus.Joined or ParticipantStatus.Maybe))
            await BotChat.DmAsync(client, participant.UserId, text, logger, $"cancellation of session {session.Id}");
    }
}
