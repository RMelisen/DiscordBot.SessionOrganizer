using Discord;
using Discord.Net;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

/// <summary>
/// Delivers /remindme: its own 1-minute loop (a reminder five minutes late reads as broken, so it
/// can't ride ReminderService's five). By DM, in her voice; a refused DM falls back to a ping in the
/// channel where it was asked. One asked for someone else (« rappelle à @Luca de… ») goes the other
/// way: a ping in that channel naming the asker, a DM only if the channel fails. The row is claimed before sending — a crash costs the reminder,
/// never a second copy — and every reminder is guarded on its own.
/// </summary>
public class PersonalReminderService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    // Later than this (she was down), the reminder says so.
    private static readonly TimeSpan LateAfter = TimeSpan.FromMinutes(10);

    private readonly IServiceProvider _services;
    private readonly DiscordSocketClient _client;
    private readonly ResponsePicker _picker;
    private readonly ILogger<PersonalReminderService> _logger;

    public PersonalReminderService(IServiceProvider services, DiscordSocketClient client, ResponsePicker picker,
        ILogger<PersonalReminderService> logger)
    {
        _services = services;
        _client = client;
        _picker = picker;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Loop.EveryAsync(_client, _logger, Interval,
        () => Loop.SweepAsync(_services, _logger, s => s.GetRequiredService<PersonalReminderStore>().GetDueAsync(DateTimeOffset.UtcNow),
            r => $"deliver reminder {r.Id}", DeliverAsync), stoppingToken);

    private async Task DeliverAsync(IServiceProvider services, PersonalReminder reminder)
    {
        var store = services.GetRequiredService<PersonalReminderStore>();
        if (!await store.ClaimSendAsync(reminder.Id)) return;

        var late = DateTimeOffset.UtcNow - reminder.DueAt > LateAfter;
        var asked = $"-# Demandé <t:{reminder.CreatedAt.ToUnixTimeSeconds()}:R>";

        // Asked by someone else: in the channel where it was asked, so it's never a quiet DM from a
        // stranger; a DM only when that channel is gone or refuses her.
        if (reminder.AskedById != 0 && reminder.AskedById != reminder.UserId)
        {
            var pool = late ? BotResponses.ReminderForLateLines : BotResponses.ReminderForLines;
            var forBody = $"{_picker.Format(pool, $"<@{reminder.AskedById}>")}\n" +
                          $"{MessageFormat.Quote(reminder.Text, InputCaps.Reminder)}\n{asked}";
            if (!await TryPingInChannelAsync(reminder, forBody))
                await TryDmAsync(reminder.UserId, forBody);
            await store.DeleteAsync(reminder.Id);
            return;
        }

        var line = _picker.Pick(late ? BotResponses.ReminderLateLines : BotResponses.ReminderLines);
        var body = $"{line}\n{MessageFormat.Quote(reminder.Text, InputCaps.Reminder)}\n{asked}";

        if (!await TryDmAsync(reminder.UserId, body))
            await TryPingInChannelAsync(reminder, body);

        await store.DeleteAsync(reminder.Id);
    }

    // Any DM that doesn't arrive falls back to the channel, whatever Discord's reason.
    private async Task<bool> TryDmAsync(ulong userId, string body) =>
        await BotChat.DmAsync(_client, userId, body, _logger, "reminder") is not null;

    // Only for a reminder asked in a server: one asked in a DM has nowhere else to go. Pings the
    // person reminded and nobody else (the asker, named in the line, stays silent). False when the
    // channel is gone or refuses her.
    private async Task<bool> TryPingInChannelAsync(PersonalReminder reminder, string body)
    {
        if (reminder.GuildId == 0) return false;
        var channel = _client.GetGuild(reminder.GuildId)?.GetTextChannel(reminder.ChannelId);
        if (channel is null) return false;
        try
        {
            await channel.SendMessageAsync($"<@{reminder.UserId}> {body}",
                allowedMentions: new AllowedMentions { UserIds = new List<ulong> { reminder.UserId } });
            return true;
        }
        catch (HttpException ex)
        {
            _logger.LogWarning(ex, "Could not post reminder {ReminderId} in channel {ChannelId}.", reminder.Id, reminder.ChannelId);
            return false;
        }
    }
}
