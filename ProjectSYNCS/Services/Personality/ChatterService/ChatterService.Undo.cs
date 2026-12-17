using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

internal sealed partial class ChatterService
{
    // ---- « annule ça »: her last chat action for them, taken back ----------------------------------
    // ChatUndo keeps each person's last action that can be undone (a session answer, reminders set,
    // cancelled or moved, a vote) for ten minutes. Replied under one of her messages, the undo is about
    // that message's action only. What can't be undone any more (a session started, a reminder sent, a
    // vote closed) says why.

    private readonly ChatUndo _undo = new();

    private async Task<bool> UndoAsync(SocketUserMessage message, ChatPath path)
    {
        var now = DateTimeOffset.UtcNow;
        var selfId = _client.CurrentUser.Id;
        ulong? repliedTo = message.ReferencedMessage is { } replied && replied.Author.Id == selfId ? replied.Id : null;
        if (_undo.Take(message.Author.Id, repliedTo, now) is not { } entry)
            return await ReplyActionAsync(message, path, RequestTopic.Undo, _picker.Pick(BotResponses.NothingToUndoLines),
                "nothing to undo");

        await using var scope = _services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var (done, refusal) = entry switch
        {
            UndoSessionAnswer answer => await UndoSessionAnswerAsync(sp, message, answer),
            UndoRemindersSet set => await UndoRemindersSetAsync(sp, message, set),
            UndoRemindersCancelled cancelled => await UndoRemindersCancelledAsync(sp, cancelled, now),
            UndoReminderMoved moved => await UndoReminderMovedAsync(sp, message, moved, now),
            UndoVote vote => await UndoVoteAsync(sp, message, vote, now),
            _ => (null, "Ça, je ne sais pas le défaire."),
        };
        var line = done is not null ? $"{_picker.Pick(BotResponses.UndoneLines)}\n{done}" : refusal!;
        return await ReplyActionAsync(message, path, RequestTopic.Undo, line, done is not null ? "an action undone" : "an undo refused");
    }

    private static string AnswerLabel(ParticipantStatus status) => status switch
    {
        ParticipantStatus.Joined => "« je viens »",
        ParticipantStatus.Maybe => "« peut-être »",
        _ => "« je ne viens pas »",
    };

    private async Task<(string? Done, string? Refusal)> UndoSessionAnswerAsync(IServiceProvider sp, SocketUserMessage message,
        UndoSessionAnswer entry)
    {
        if (_client.GetGuild(entry.GuildId) is not { } guild) return (null, "Je ne retrouve plus ce serveur.");
        var answers = sp.GetRequiredService<SessionAnswers>();
        var cards = sp.GetRequiredService<CardUpdater>();
        var result = await answers.RestoreAsync(guild.Id, entry.EventId, message.Author, entry.Previous,
            s => cards.RedrawSessionAsync(guild, s));
        if (result.Refusal is { } refusal) return (null, refusal);
        await answers.AfterAsync(guild, result);
        var title = $"**{Discord.Format.Sanitize(entry.Title)}**";
        return (entry.Previous is { } previous
            ? $"Ta réponse à {title} est revenue à {AnswerLabel(previous)}."
            : $"Ta réponse à {title} est effacée.", null);
    }

    private static async Task<(string? Done, string? Refusal)> UndoRemindersSetAsync(IServiceProvider sp, SocketUserMessage message,
        UndoRemindersSet entry)
    {
        var store = sp.GetRequiredService<PersonalReminderStore>();
        var cancelled = 0;
        foreach (var id in entry.Ids)
            if (await store.CancelAsync(id, message.Author.Id)) cancelled++;
        return cancelled switch
        {
            0 => (null, "Ce rappel n'est plus en attente : déjà envoyé, ou déjà annulé."),
            1 => ("Le rappel est annulé.", null),
            _ => ($"Les {cancelled} rappels sont annulés.", null),
        };
    }

    private static async Task<(string? Done, string? Refusal)> UndoRemindersCancelledAsync(IServiceProvider sp,
        UndoRemindersCancelled entry, DateTimeOffset now)
    {
        var store = sp.GetRequiredService<PersonalReminderStore>();
        var restored = 0;
        foreach (var r in entry.Copies.Where(r => r.DueAt - now >= ReminderTime.Min))
        {
            await store.AddAsync(r.GuildId, r.ChannelId, r.UserId, r.Text, r.DueAt, r.AskedById);
            restored++;
        }
        return restored switch
        {
            0 => (null, "Leur heure est déjà passée : il n'y a plus rien à remettre."),
            1 => ("Ton rappel est remis, à la même heure.", null),
            _ => ($"Tes {restored} rappels sont remis, aux mêmes heures.", null),
        };
    }

    private static async Task<(string? Done, string? Refusal)> UndoReminderMovedAsync(IServiceProvider sp, SocketUserMessage message,
        UndoReminderMoved entry, DateTimeOffset now)
    {
        if (entry.OldDue - now < ReminderTime.Min) return (null, "Son ancienne heure est déjà passée.");
        var store = sp.GetRequiredService<PersonalReminderStore>();
        if (!await store.MoveAsync(entry.Id, message.Author.Id, entry.OldDue))
            return (null, "Ce rappel n'est plus en attente : déjà envoyé, ou annulé.");
        var unix = entry.OldDue.ToUnixTimeSeconds();
        return ($"Ton rappel est revenu à <t:{unix}:F> (<t:{unix}:R>).", null);
    }

    private async Task<(string? Done, string? Refusal)> UndoVoteAsync(IServiceProvider sp, SocketUserMessage message, UndoVote entry,
        DateTimeOffset now)
    {
        if (_client.GetGuild(entry.GuildId) is not { } guild) return (null, "Je ne retrouve plus ce serveur.");
        var polls = sp.GetRequiredService<PollService>();
        var locks = sp.GetRequiredService<SchedulingLocks>();
        var cards = sp.GetRequiredService<CardUpdater>();
        using (await locks.Polls.AcquireAsync(entry.PollId))
        {
            if (await polls.GetPollWithVotesAsync(entry.PollId) is not { } poll || !PollRules.IsOpen(poll, now))
                return (null, "Ce vote est clôturé : je ne peux plus rien y changer.");
            if (await polls.SetVotesAsync(entry.PollId, message.Author.Id, message.Author.Username, entry.Previous) is not { } updated)
                return (null, "Ce vote n'existe plus.");
            await cards.RedrawPollAsync(guild, updated);
        }
        return ($"Ton vote sur **{Discord.Format.Sanitize(entry.Title)}** est revenu comme avant.", null);
    }
}
