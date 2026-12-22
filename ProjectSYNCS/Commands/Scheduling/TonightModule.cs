using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /tonight: « qui est chaud ce soir ? » — lighter than /schedule. One open call per guild at a
// time; its card in TonightCards, buttons in TonightComponentHandler; ReminderService closes it at midnight.
[CommandContextType(InteractionContextType.Guild)]
public class TonightModule : SyncsModuleBase
{
    private readonly TonightService _tonight;

    public TonightModule(TonightService tonight)
    {
        _tonight = tonight;
    }

    [SlashCommand("tonight", "Demander qui est chaud pour jouer ce soir")]
    public async Task TonightAsync(
        [Summary("game", "À quoi vous joueriez (facultatif)")]
        [MaxLength(InputCaps.TonightGame)]
        string? game = null,
        [Summary("time", "À quelle heure (21:00 par défaut) — « 21h », « 20h30 », « 21:15 »")]
        [MaxLength(10)]
        string? hour = null,
        [Summary("minimum", "Combien de « chauds » pour lancer la session (4 par défaut)")]
        [MinValue(2)] [MaxValue(10)]
        int minimum = TonightRules.DefaultMinimum)
    {
        var now = DateTimeOffset.UtcNow;
        if (!TonightRules.TryParseHour(hour ?? TonightRules.DefaultHour, now, out var startsAt))
        {
            await RespondAsync("Je n'ai pas compris l'heure. Essaie « 21h », « 20h30 » ou « 21:15 ».", ephemeral: true);
            return;
        }
        if (startsAt <= now)
        {
            await RespondAsync("Cette heure-là est déjà passée. Ce soir, c'est plus tard.", ephemeral: true);
            return;
        }

        await DeferAsync();
        var open = await _tonight.GetOpenAsync(Context.Guild.Id);
        if (open is not null)
        {
            // The deferred reply is public: say it there, briefly, with the link.
            await FollowupAsync($"Quelqu'un a déjà demandé qui était chaud ce soir : {MessageFormat.Link(open)}");
            return;
        }

        var call = await _tonight.CreateAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id,
            game?.Trim() ?? "", startsAt, minimum, TonightRules.ExpiryFor(startsAt, now));
        var message = await PostCardAsync(TonightCards.Build(call));
        await _tonight.SetMessageLocationAsync(call.Id, Context.Channel.Id, message.Id);
    }
}
