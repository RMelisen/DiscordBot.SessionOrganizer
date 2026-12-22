using Discord.Interactions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /recap's window buttons. The custom-id carries whose recap it is and the window
// (StatsPeriodUi appends « :{period}:0 »), so anyone can flip it and a restart breaks nothing.
public class RecapComponentHandler : SyncsModuleBase
{
    private readonly RecapService _recap;
    private readonly ResponsePicker _picker;

    public RecapComponentHandler(RecapService recap, ResponsePicker picker)
    {
        _recap = recap;
        _picker = picker;
    }

    [ComponentInteraction("recap:win:*:*:*", ignoreGroupNames: true)]
    public async Task OnWindowAsync(string userStr, string periodStr, string _)
    {
        if (!ulong.TryParse(userStr, out var userId)) return;
        var period = StatsPeriodUi.Parse(periodStr, RecapModule.DefaultPeriod);

        // The reads can outrun the 3 s: acknowledge first, then edit the card in place.
        await DeferAsync();
        var stats = await _recap.GetAsync(Context.Guild.Id, userId, period);
        var components = RecapModule.BuildCard(userId, Context.Guild.GetUser(userId), stats,
            RecapModule.Verdict(_picker, userId, stats));

        await ShowCardAsync(components);
    }
}
