using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Autocomplete;

/// <summary>
/// The ids of /schedule edit and /schedule cancel: the upcoming sessions of this server the person
/// may manage (theirs, or all of them for staff), with title and date, so nobody has to read the
/// card's footer.
/// </summary>
public sealed class SessionIdAutocompleteHandler : AutocompleteHandler
{
    public override async Task<AutocompletionResult> GenerateSuggestionsAsync(
        IInteractionContext context, IAutocompleteInteraction interaction, IParameterInfo parameter, IServiceProvider services)
    {
        if (context.Guild is null) return Suggestions.None;
        var typed = Suggestions.Typed(interaction);

        await using var scope = services.CreateAsyncScope();
        var events = await scope.ServiceProvider.GetRequiredService<EventService>().GetActiveEventsAsync(context.Guild.Id);
        return Suggestions.Of(events
            .Where(e => SessionPermissions.CanManage(context.User, e))
            .Where(e => SchedulingIds.Fits(typed, e.Id, e.Title))
            .Select(e => (SchedulingIds.Label($"#{e.Id} {SessionCategories.Emoji(e.Category)} {e.Title}",
                SessionTime.Preview(e.ScheduledAt)), (object)e.Id)));
    }
}

/// <summary>The ids of /when delete: the open date polls the person may manage.</summary>
public sealed class PollIdAutocompleteHandler : AutocompleteHandler
{
    public override Task<AutocompletionResult> GenerateSuggestionsAsync(
        IInteractionContext context, IAutocompleteInteraction interaction, IParameterInfo parameter, IServiceProvider services) =>
        SchedulingIds.PollsAsync(context, interaction, services, PollKind.DateSlots);
}

/// <summary>The ids of /vote delete: the open votes the person may manage.</summary>
public sealed class VoteIdAutocompleteHandler : AutocompleteHandler
{
    public override Task<AutocompletionResult> GenerateSuggestionsAsync(
        IInteractionContext context, IAutocompleteInteraction interaction, IParameterInfo parameter, IServiceProvider services) =>
        SchedulingIds.PollsAsync(context, interaction, services, PollKind.Text);
}

internal static class SchedulingIds
{
    // « 12 » finds #12 and #120, words find the title.
    public static bool Fits(string typed, int id, string title) =>
        id.ToString().StartsWith(typed) || Suggestions.Fits(typed, title);

    // « #12 🎮 Among Us — sam. 1 nov. à 21:00 », the title cut first so the date always shows.
    public static string Label(string head, string tail) =>
        $"{FrenchText.Clip(head, Suggestions.MaxLength - tail.Length - 3)} — {tail}";

    public static async Task<AutocompletionResult> PollsAsync(
        IInteractionContext context, IAutocompleteInteraction interaction, IServiceProvider services, PollKind kind)
    {
        if (context.Guild is null) return Suggestions.None;
        var typed = Suggestions.Typed(interaction);

        await using var scope = services.CreateAsyncScope();
        var polls = await scope.ServiceProvider.GetRequiredService<PollService>().GetActivePollsAsync(context.Guild.Id, kind);
        return Suggestions.Of(polls
            .Where(p => SessionPermissions.CanManage(context.User, p))
            .Where(p => Fits(typed, p.Id, p.Title))
            .Select(p => (Label($"#{p.Id} {p.Title}", $"fin {SessionTime.Preview(p.ClosesAt)}"), (object)p.Id)));
    }
}
