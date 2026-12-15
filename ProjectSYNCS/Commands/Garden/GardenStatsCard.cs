using Discord;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Commands;

// /garden stats, and « Statistiques » on the overview: a garden's history as one Components V2 card
// with two tabs, « Résumé » (totals, spending, balance, favourite crops, neighbours) and « Cultures »
// (one line per crop, paged). Static and Context-free, so the checks measure it at its largest. Sent
// with AllowedMentions.None: the neighbours are <@id> pills, silent. Ids are listed in GardenCards.cs.
public static partial class GardenCards
{
    public const int StatsCropsPerPage = 15;

    /// <summary>
    /// The stats card: <paramref name="tab"/> 0 is « Résumé », 1 « Cultures » (a page past the end shows the
    /// last). « Retour » goes to the garden's overview, whoever opened it, on page <paramref name="back"/>: the
    /// overview page « Statistiques » was clicked on (0 from /garden stats), carried by every stats id.
    /// </summary>
    public static MessageComponent BuildStats(GardenStatsView stats, string ownerName, int tab, int page, int back = 0)
    {
        var ownerId = stats.UserId;
        tab = tab == 1 ? 1 : 0;
        var pages = Math.Max(1, (stats.Crops.Count + StatsCropsPerPage - 1) / StatsCropsPerPage);
        page = Math.Clamp(page, 0, pages - 1);

        var container = new ContainerBuilder().WithAccentColor(Green)
            .AddComponent(new TextDisplayBuilder(
                $"## Statistiques du potager de {GardenText.Safe(ownerName)}\n{GardenText.LevelLine(stats.Xp)}"))
            .AddComponent(new SeparatorBuilder())
            .AddComponent(new TextDisplayBuilder(tab == 0 ? Summary(stats) : CropsPage(stats, page, pages)));
        if (stats.CountedSince is { } since)
            container.AddComponent(new TextDisplayBuilder(
                $"-# Récoltes en détail et dépenses comptées depuis le <t:{since.ToUnixTimeSeconds()}:D>."));
        container.AddComponent(new ActionRowBuilder()
            .WithButton("Résumé", $"gdn:stats:{ownerId}:0:0:{back}", tab == 0 ? ButtonStyle.Primary : ButtonStyle.Secondary)
            .WithButton("Cultures", $"gdn:stats:{ownerId}:1:0:{back}", tab == 1 ? ButtonStyle.Primary : ButtonStyle.Secondary)
            .WithButton("Retour", $"gdn:page:{ownerId}:{back}", ButtonStyle.Secondary));

        var card = new ComponentBuilderV2().AddComponent(container);
        if (tab == 1 && pages > 1)
            card.AddComponent(new ActionRowBuilder()
                .WithButton("◀", $"gdn:statpg:{ownerId}:1:{Math.Max(0, page - 1)}:{back}", ButtonStyle.Secondary, disabled: page == 0)
                .WithButton("▶", $"gdn:statpg:{ownerId}:1:{Math.Min(pages - 1, page + 1)}:{back}", ButtonStyle.Secondary, disabled: page >= pages - 1));
        return card.Build();
    }

    // « Résumé »: harvests, spending and balance (from the ledger), then the neighbours (from the helps).
    // Visitors see it too, so nothing is said in the second person about the garden's owner.
    private static string Summary(GardenStatsView s)
    {
        var lines = new List<string> { "### Récoltes", $"**{Count(s.Harvests, "récolte", "récoltes")}** en tout" };
        if (s.CountedSince is null)
            lines.Add("Rien n'est encore compté : le détail commence au prochain semis ou au prochain achat.");
        else
        {
            lines.Add($"Valeur récoltée : **{PebbleEconomy.Cailloux(s.Value)}**");
            lines.Add($"Cultures essayées : {LevelCardUi.Xp(s.CropsTried)} sur {LevelCardUi.Xp(s.CropsInCatalogue)}");
            if (s.Favourite is { } fav)
                lines.Add($"Culture préférée : {CropLabel(fav.ProductKey)} ({Count(fav.Harvests, "récolte", "récoltes")})");
            if (s.MostProfitable is { } best)
                lines.Add($"La plus rentable : {CropLabel(best.ProductKey)} ({GardenText.Signed(best.Balance)})");
            lines.Add("### Dépenses");
            lines.Add($"Graines : {PebbleEconomy.Cailloux(s.SpentSeeds)}");
            lines.Add($"Parcelles : {PebbleEconomy.Cailloux(s.SpentPlots)}");
            lines.Add($"Agrandissements : {PebbleEconomy.Cailloux(s.SpentEnlarge)}");
            lines.Add($"Total : {PebbleEconomy.Cailloux(s.Spent)}");
            lines.Add($"**Bilan : {GardenText.Signed(s.Balance)}**");
        }

        lines.Add("### Voisins");
        lines.Add($"Coups de main reçus : {LevelCardUi.Xp(s.HelpsReceived)}{Saved(s.SecondsReceived, "d'attente en moins")}");
        lines.Add($"Coups de main donnés : {LevelCardUi.Xp(s.HelpsGiven)}{Saved(s.SecondsGiven, "d'attente en moins pour les autres")}");
        if (s.TopHelper is { } helper)
            lines.Add($"Meilleur voisin : <@{helper.UserId}> ({Count(helper.Helps, "coup de main", "coups de main")})");
        if (s.TopHelped is { } helped)
            lines.Add($"Voisin le plus aidé : <@{helped.UserId}> ({Count(helped.Helps, "coup de main", "coups de main")})");
        return string.Join("\n", lines);
    }

    // « Cultures »: one line per crop, best value first.
    private static string CropsPage(GardenStatsView s, int page, int pages)
    {
        if (s.Crops.Count == 0) return "### Cultures\nAucune culture comptée pour l'instant.";
        var lines = new List<string> { pages > 1 ? $"### Cultures · page {page + 1}/{pages}" : "### Cultures" };
        foreach (var c in s.Crops.Skip(page * StatsCropsPerPage).Take(StatsCropsPerPage))
        {
            var amount = GardenCatalog.Product(c.ProductKey) is { } p ? GardenText.Amount(p, c.Units) : LevelCardUi.Xp(c.Units);
            lines.Add($"{CropLabel(c.ProductKey)} · {Count(c.Harvests, "récolte", "récoltes")} · {amount} · " +
                      $"valeur {PebbleEconomy.Cailloux(c.Value)} · graines {PebbleEconomy.Cailloux(c.Seeds)} · **{GardenText.Signed(c.Balance)}**");
        }
        return string.Join("\n", lines);
    }

    private static string CropLabel(string key) => GardenCatalog.Product(key) is { } p ? GardenText.ProductLabel(p) : key;

    private static string Count(long n, string one, string many) => $"{LevelCardUi.Xp(n)} {(n == 1 ? one : many)}";

    private static string Saved(long seconds, string what) => seconds > 0 ? $" ({GardenText.SavedTime(seconds)} {what})" : "";
}
