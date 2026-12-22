using Discord.Interactions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /reminders' cancel menu: deletes the pick (the person reminded, or whoever asked for it) and
// redraws the list in place.
public class RemindComponentHandler : SyncsModuleBase
{
    private readonly PersonalReminderStore _store;

    public RemindComponentHandler(PersonalReminderStore store)
    {
        _store = store;
    }

    [ComponentInteraction("rem:cancel")]
    public async Task OnCancelAsync(string[] values)
    {
        await DeferAsync();
        if (values.Length > 0 && int.TryParse(values[0], out var id))
            await _store.CancelAsync(id, Context.User.Id);
        await ShowCardAsync(await RemindCards.BuildListAsync(_store, Context.User.Id));
    }
}
