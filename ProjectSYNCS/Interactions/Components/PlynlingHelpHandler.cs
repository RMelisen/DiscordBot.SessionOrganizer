using Discord.Interactions;
using ProjectSYNCS.Commands;

namespace ProjectSYNCS.Interactions.Components;

// The two pages of /plynling help. No database: answered in place, no defer needed.
public class PlynlingHelpHandler : SyncsModuleBase
{
    [ComponentInteraction("plyn:help:*", ignoreGroupNames: true)]
    public async Task OnPageAsync(string pageStr)
    {
        var page = pageStr == "1" ? 1 : 0;
        await RewriteAsync(embed: PlynlingModule.BuildHelpEmbed(page), buttons: PlynlingModule.BuildHelpButtons(page));
    }
}
