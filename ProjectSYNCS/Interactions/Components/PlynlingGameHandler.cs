using Discord.Interactions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /plynling play: one handler per game's buttons, all through PlayMoveAsync.
public class PlynlingGameHandler : SyncsModuleBase
{
    private readonly PlynlingPlayService _play;
    private readonly PlynlingService _plynlings;
    private readonly ResponsePicker _picker;

    public PlynlingGameHandler(PlynlingPlayService play, PlynlingService plynlings, ResponsePicker picker)
    {
        _play = play;
        _plynlings = plynlings;
        _picker = picker;
    }

    [ComponentInteraction("plyn:hide:*:*", ignoreGroupNames: true)]
    public Task OnHideAsync(string id, string rockStr) =>
        int.TryParse(rockStr, out var rock) && rock is >= 0 and < PlynlingGameState.Rocks
            ? PlayMoveAsync(id, s => s.Hide(rock, Random.Shared))
            : RefuseAsync(PlynlingText.Unknown);

    [ComponentInteraction("plyn:rps:*:*", ignoreGroupNames: true)]
    public Task OnRpsAsync(string id, string throwStr) =>
        int.TryParse(throwStr, out var t) && Enum.IsDefined(typeof(RpsThrow), t)
            ? PlayMoveAsync(id, s => s.Throw((RpsThrow)t, Random.Shared))
            : RefuseAsync(PlynlingText.Unknown);

    // The bag's and the pile's buttons carry the step they were drawn at: a second click from the
    // same card (a double click) would otherwise play blind, against a pebble nobody has seen yet.
    [ComponentInteraction("plyn:bag:*:*:*", ignoreGroupNames: true)]
    public Task OnBagAsync(string id, string call, string stepStr) =>
        call is "up" or "down" && int.TryParse(stepStr, out var step)
            ? PlayMoveAsync(id, s => { if (s.Step == step) s.Bag(call == "up", Random.Shared); })
            : RefuseAsync(PlynlingText.Unknown);

    // « J'ai retenu ! »: hides the sequence and opens the six picks.
    [ComponentInteraction("plyn:memogo:*", ignoreGroupNames: true)]
    public Task OnMemoriseAsync(string id) => PlayMoveAsync(id, s => s.Memorise());

    // A pick before « J'ai retenu ! » can't come from the card (it has no such button then): an old
    // or forged one is a no-op rather than a throw.
    [ComponentInteraction("plyn:memo:*:*", ignoreGroupNames: true)]
    public Task OnMemoryPickAsync(string id, string slotStr) =>
        int.TryParse(slotStr, out var slot) && slot is >= 0 and < PlynlingGameState.MemoryOptions
            ? PlayMoveAsync(id, s => { if (s.Memorised) s.Pick(slot); })
            : RefuseAsync(PlynlingText.Unknown);

    // A click from a stale card (another step, or a take larger than the pile) is ignored, the card redrawn.
    [ComponentInteraction("plyn:nim:*:*:*", ignoreGroupNames: true)]
    public Task OnNimAsync(string id, string takeStr, string stepStr) =>
        int.TryParse(takeStr, out var n) && n is >= 1 and <= PlynlingGameState.NimMaxTake && int.TryParse(stepStr, out var step)
            ? PlayMoveAsync(id, s => { if (s.Step == step && n <= s.Pile) s.Take(n, Random.Shared); })
            : RefuseAsync(PlynlingText.Unknown);

    [ComponentInteraction("plyn:dig:*:*", ignoreGroupNames: true)]
    public Task OnDigAsync(string id, string cellStr) =>
        int.TryParse(cellStr, out var cell) && cell is >= 0 and < PlynlingGameState.GridSize * PlynlingGameState.GridSize
            ? PlayMoveAsync(id, s => s.Dig(cell))
            : RefuseAsync(PlynlingText.Unknown);

    // One move: checked (the game still running, the owner pressing), applied under the game's
    // lock — so a double click plays once, and exactly one move finishes it — then, if that move
    // ended the game, the reward is paid and her reaction added. The message is redrawn in place.
    private async Task PlayMoveAsync(string id, Action<PlynlingGameState> move)
    {
        var now = DateTimeOffset.UtcNow;
        var session = _play.Get(id, now);
        if (session is null || session.OwnerId != Context.User.Id)
        {
            await RefuseAsync(session is null ? PlynlingText.GameOver : PlynlingText.NotYourGame);
            return;
        }

        bool over, finished = false;
        lock (session.Gate)
        {
            over = session.State.Status != GameStatus.Playing;
            if (!over)
            {
                move(session.State);
                finished = session.State.Status != GameStatus.Playing;
                if (finished) _play.End(id);
            }
        }
        if (over)
        {
            await RefuseAsync(PlynlingText.GameOver);
            return;
        }

        await DeferAsync();
        if (await _plynlings.GetByIdAsync(session.PlynlingId, now) is not { } plynling)
        {
            await RefuseAsync(PlynlingText.NoPlynling);   // abandoned mid-game
            return;
        }

        string? endLine = null;
        if (finished)
        {
            var won = session.State.Status == GameStatus.Won;
            var pebbles = won ? PlynlingLife.RollPlayPebbles(Random.Shared) : 0;
            var (after, balance, badges, find) = await _plynlings.FinishPlayAsync(plynling.Id, session.OwnerId, session.State.Game, won, pebbles, now);
            if (after is not null)
            {
                plynling = after;
                var pool = (won ? BotResponses.PlynlingPlayPlayerWonLines : BotResponses.PlynlingPlayPlayerLostLines).For(plynling.Gender);
                endLine = _picker.Format(pool, PlynlingCardUi.SafeName(plynling.Name)) +
                          "\n" + PlynlingGameUi.Reward(won, pebbles, balance);
                if (badges.Count > 0) endLine += "\n" + PlynlingBadges.NewBadgeLines(badges, plynling.Gender);
                if (find is not null)
                    endLine += "\n" + PlynlingText.FindLines(PlynlingText.PlayFind(PlynlingCardUi.SafeName(plynling.Name), find.Item), find, plynling.OwnerId);
            }
        }
        await ShowCardAsync(PlynlingPlayCards.BuildGame(session, plynling, now, endLine));
    }
}
