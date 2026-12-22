using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>
/// What /arcade's commands (ArcadeModule) and buttons (ArcadeComponentHandler) share: the table, what runs the
/// games on it, and whether somebody can afford to play.
/// </summary>
public abstract class ArcadeModuleBase : SyncsModuleBase
{
    protected ArcadeModuleBase(ArcadeTables tables, ArcadeRunner arcade, PartyRunner party, ArcadeService wallets, ResponsePicker picker)
    {
        Tables = tables;
        Arcade = arcade;
        Party = party;
        Wallets = wallets;
        Picker = picker;
    }

    protected ArcadeTables Tables { get; }
    protected ArcadeRunner Arcade { get; }
    protected PartyRunner Party { get; }
    protected ArcadeService Wallets { get; }
    protected ResponsePicker Picker { get; }

    /// <summary>
    /// Whether they can cover this stake, as things stand (settling checks again). When they can't, says so as the
    /// first answer; <paramref name="what"/> is what it pays for (« pour la cagoule »).
    /// </summary>
    protected async Task<bool> CanPayAsync(long stake, string what = "")
    {
        if (stake == 0) return true;
        var balance = await Wallets.BalanceAsync(Context.Guild.Id, Context.User.Id);
        if (balance >= stake) return true;
        await RespondAsync($"Il faut **{PebbleEconomy.Cailloux(stake)}**{(what == "" ? "" : " " + what)}, et tu n'as que " +
                           $"**{PebbleEconomy.Cailloux(balance)}**. Va faire un `/work`.", ephemeral: true);
        return false;
    }
}
