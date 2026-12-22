using Discord.Interactions;
using ProjectSYNCS.Commands;

namespace ProjectSYNCS.Interactions.Components;

// The pages of /help. No database: answered in place, no defer needed.
public class HelpComponentHandler : SyncsModuleBase
{
    [ComponentInteraction("help:page:*")]
    public async Task OnPageAsync(string pageStr)
    {
        var page = int.TryParse(pageStr, out var p) && HelpModule.Pages.Contains(p) ? p : HelpModule.CommandsPage;
        await RewriteAsync(embed: HelpModule.BuildEmbed(page), buttons: HelpModule.BuildButtons(page));
    }
}
