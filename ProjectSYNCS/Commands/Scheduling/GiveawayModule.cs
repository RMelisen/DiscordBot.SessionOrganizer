using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;
using System.Text;

namespace ProjectSYNCS.Commands;

[Group("giveaway", "Tirages au sort")]
// Guild-only: this module reads Context.Guild, which is null in a DM, and
// config.yaml ships register_globally: true (a global command is DM-enabled by
// default). Without this it is reachable somewhere it can only throw.
// No [DefaultMemberPermissions]: IsStaff also admits the owner, which a permission bit cannot
// express (see CLAUDE.md, Authorization). The handler check is the only gate.
[CommandContextType(InteractionContextType.Guild)]
public class GiveawayModule : SyncsModuleBase
{
    private const int MaxWinners = 10;

    private readonly GiveawayService _giveaways;
    private readonly PostedCards _cards;

    public GiveawayModule(GiveawayService giveaways, PostedCards cards)
    {
        _giveaways = giveaways;
        _cards = cards;
    }

    // ---- Creating ---------------------------------------------------------

    // One shot rather than a wizard: unlike /when and /vote there is no
    // variable-length list to assemble, so there is no draft to keep anywhere.
    //
    // The duration is a fixed choice list rather than free text — nothing to parse,
    // nothing to reject, and no error message to write. Discord allows 25 choices, so
    // there is room to add more.
    [SlashCommand("create", "Lancer un tirage au sort")]
    public async Task CreateAsync(
        [Summary("prize", "Ce qu'il y a à gagner")] [MaxLength(InputCaps.Prize)] string prize,
        [Summary("duration", "Combien de temps le tirage reste ouvert")]
        [Choice("10 minutes", 10)]
        [Choice("30 minutes", 30)]
        [Choice("1 heure", 60)]
        [Choice("6 heures", 360)]
        [Choice("12 heures", 720)]
        [Choice("24 heures", 1440)]
        [Choice("48 heures", 2880)]
        [Choice("7 jours", 10080)]
        int durationMinutes,
        [Summary("description", "Détails, conditions, ce que tu veux")]
        [MaxLength(InputCaps.Description)] string? description = null,
        [Summary("winners", "Combien de gagnants tirer (1 par défaut)")]
        [MinValue(1)] [MaxValue(MaxWinners)] int winners = 1)
    {
        if (await RefuseUnlessStaffAsync()) return;

        await DeferAsync();

        var giveaway = await _giveaways.CreateAsync(
            Context.Guild.Id,
            Context.Channel.Id,
            Context.User.Id,
            prize.Trim(),
            description?.Trim() ?? string.Empty,
            winners,
            DateTimeOffset.UtcNow.AddMinutes(durationMinutes));

        var message = await PostCardAsync(GiveawayCards.Build(giveaway));

        // The card has to know its own message so the sweep can edit it in place.
        await _giveaways.SetMessageLocationAsync(giveaway.Id, Context.Channel.Id, message.Id);
    }

    // ---- Listing + republishing -------------------------------------------

    [SlashCommand("list", "Lister les tirages en cours du serveur")]
    public async Task ListAsync()
    {
        if (await RefuseUnlessStaffAsync()) return;

        await DeferAsync(ephemeral: true);

        var giveaways = await _giveaways.GetActiveAsync(Context.Guild.Id);
        if (giveaways.Count == 0)
        {
            await FollowupAsync("Aucun tirage en cours pour le moment.", ephemeral: true);
            return;
        }

        var sb = new StringBuilder();
        foreach (var g in giveaways)
        {
            sb.AppendLine(
                $"**#{g.Id}** 🎉 {g.Prize} — 🎟️ {FrenchText.Count(g.Entries.Count, "participant", "participants")} — fin <t:{g.EndsAt.ToUnixTimeSeconds()}:R>");
        }

        var embed = new EmbedBuilder()
            .WithTitle($"Tirages en cours ({giveaways.Count})")
            .WithDescription(sb.ToString())
            .WithColor(Color.Gold)
            .Build();

        await FollowupAsync(embed: embed, ephemeral: true, components: RepublishMenu.Build(CardKind.Giveaway, "un tirage",
            giveaways.Select(g => (g.Id, g.Prize))));
    }

    [SlashCommand("delete", "Supprimer un tirage que tu as lancé")]
    public async Task DeleteAsync(
        [Summary("giveaway-id", "L'ID affiché dans le pied du tirage")] int giveawayId)
    {
        await DeferAsync(ephemeral: true);

        var giveaway = await _giveaways.GetAsync(giveawayId);
        if (giveaway is null || giveaway.GuildId != Context.Guild.Id)
        {
            await FollowupAsync("Tirage introuvable.", ephemeral: true);
            return;
        }

        if (!SessionPermissions.CanManage(Context.User, giveaway))
        {
            await FollowupAsync(
                "Seul l'organisateur ou un administrateur peut supprimer ce tirage.", ephemeral: true);
            return;
        }

        await _cards.RemoveAsync(Context.Guild, giveaway);

        await FollowupAsync($"Tirage **#{giveawayId}** supprimé.", ephemeral: true);
    }
}
