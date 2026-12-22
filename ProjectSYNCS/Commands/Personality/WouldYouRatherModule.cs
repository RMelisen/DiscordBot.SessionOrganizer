using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /wouldyourather: a two-button dilemma, hers (WouldYouRatherDilemmas) or the asker's own. Votes
// stay hidden for WouldYouRatherService.Window, then the card turns into the result: the split,
// who chose what, her comment and her own pick. Guild-only: the round lives in a channel and
// closes by editing its card.
[CommandContextType(InteractionContextType.Guild)]
public class WouldYouRatherModule : SyncsModuleBase
{
    private const string HalfRefusal =
        "Un dilemme, c'est deux options. Donne-moi `a` **et** `b`, ou aucune des deux et je choisis.";

    private readonly WouldYouRatherService _rounds;
    private readonly ResponsePicker _picker;

    public WouldYouRatherModule(WouldYouRatherService rounds, ResponsePicker picker)
    {
        _rounds = rounds;
        _picker = picker;
    }

    [SlashCommand("wouldyourather", "Tu préfères… ? Un dilemme, deux boutons, résultats dans 10 minutes")]
    public async Task WouldYouRatherAsync(
        [Summary("a", "Ta première option (sinon, je choisis le dilemme)")]
        [MaxLength(InputCaps.WyrOption)]
        string? a = null,
        [Summary("b", "Ta deuxième option")]
        [MaxLength(InputCaps.WyrOption)]
        string? b = null)
    {
        var hasA = !string.IsNullOrWhiteSpace(a);
        var hasB = !string.IsNullOrWhiteSpace(b);
        if (hasA != hasB)
        {
            await RespondAsync(HalfRefusal, ephemeral: true);
            return;
        }

        string optionA, optionB;
        if (hasA)
        {
            // Shown in a field title and inside her pick.
            (optionA, optionB) = (FrenchText.OneLine(a!), FrenchText.OneLine(b!));
        }
        else
        {
            var parts = _picker.Pick(BotResponses.WouldYouRatherDilemmas).Split('|', 2);
            (optionA, optionB) = (parts[0], parts[1]);
        }

        var round = _rounds.Open(Context.Channel.Id, optionA, optionB,
            _picker.Pick(BotResponses.WyrIntroLines));
        try
        {
            round.MessageId = (await PostCardAsync(WouldYouRatherCards.Open(round, 0))).Id;
            _rounds.ScheduleClose(round);
        }
        catch
        {
            _rounds.Drop(round.Id);
            throw;
        }
    }
}
