namespace ProjectSYNCS.Helpers;

// One kind of plot (Potager, Champ…). Key is stored: append-only. YieldFactor multiplies the units of
// every harvest; MaxSize is how far a plot of this type can be enlarged (sizes run 1..MaxSize).
public sealed record PlotType(string Key, string Name, string Emoji, int UnlockLevel, double YieldFactor, int MaxSize);

// One crop. Key is the full `prod.<slug>` and is stored: append-only. Types are the plot types that
// grow it; Price is per unit; Xp is garden XP per harvest.
public sealed record Product(
    string Key, string Name, string Emoji, IReadOnlyList<string> Types,
    int UnlockLevel, int GrowHours, int BaseUnits, int Xp, long Price);

// The garden's types and products (Le potager). Pure data: the numbers come from the simulation
// (GardenSimulation in the checks), so retune them there. Nothing here reads ItemCatalog.
public static class GardenCatalog
{
    public const string StarterType = "potager";

    // Append-only; order is the display order and the order of "the newest type unlocked".
    public static readonly IReadOnlyList<PlotType> Types = new PlotType[]
    {
        new("potager", "Potager", "🌱", 1, 1.0, 4),
        new("champ", "Champ", "🌾", 4, 1.2, 4),
        new("verger", "Verger", "🌳", 7, 1.4, 4),
        new("elevage", "Élevage", "🐄", 10, 1.4, 4),
        new("rucher", "Rucher", "🐝", 13, 1.6, 4),
        new("pecherie", "Pêcherie", "🎣", 15, 1.5, 4),
    };

    private static readonly string[] Potager = { "potager" };
    private static readonly string[] PotagerChamp = { "potager", "champ" };
    private static readonly string[] Champ = { "champ" };
    private static readonly string[] Verger = { "verger" };
    private static readonly string[] Elevage = { "elevage" };
    private static readonly string[] Rucher = { "rucher" };
    private static readonly string[] Pecherie = { "pecherie" };

    // Append-only within a type: crops are listed in unlock order.
    public static readonly IReadOnlyList<Product> Products = new Product[]
    {
        // Potager (the Champ grows them all)
        new("prod.carotte", "carotte", "🥕", PotagerChamp, 1, 8, 1, 1, 1),
        new("prod.salade", "salade", "🥬", PotagerChamp, 1, 12, 2, 2, 1),
        new("prod.poireau", "poireau", "🧅", PotagerChamp, 2, 24, 3, 3, 1),
        new("prod.tomate", "tomate", "🍅", PotagerChamp, 3, 48, 3, 6, 2),
        new("prod.potiron", "potiron", "🎃", PotagerChamp, 5, 72, 4, 8, 2),
        // Champ
        new("prod.ble", "blé", "🌾", Champ, 4, 24, 3, 3, 1),
        new("prod.orge", "orge", "🍺", Champ, 6, 36, 5, 5, 1),
        new("prod.lin", "lin", "🌸", Champ, 8, 60, 7, 7, 1),
        new("prod.sarrasin", "sarrasin", "🥞", Champ, 11, 72, 4, 8, 2),
        new("prod.riz", "riz", "🍚", Champ, 14, 96, 5, 10, 2),
        // Verger
        new("prod.pomme", "pomme", "🍎", Verger, 7, 48, 3, 6, 2),
        new("prod.poire", "poire", "🍐", Verger, 9, 72, 4, 8, 2),
        new("prod.prune", "prune", "🍑", Verger, 12, 72, 2, 8, 4),
        new("prod.noix", "noix", "🌰", Verger, 16, 120, 3, 12, 4),
        // Élevage
        new("prod.oeufs", "œufs", "🥚", Elevage, 10, 12, 2, 2, 1),
        new("prod.lait", "lait", "🥛", Elevage, 12, 24, 3, 3, 1),
        new("prod.poulet", "poulet", "🍗", Elevage, 14, 72, 2, 8, 4),
        new("prod.porc", "porc", "🥓", Elevage, 17, 120, 2, 12, 6),
        // Rucher
        new("prod.miel", "miel", "🍯", Rucher, 13, 36, 3, 6, 2),
        new("prod.cire", "cire", "🕯️", Rucher, 17, 96, 5, 10, 2),
        // Pêcherie
        new("prod.poisson", "poisson", "🐟", Pecherie, 15, 16, 3, 3, 1),
        new("prod.ecrevisses", "écrevisses", "🦞", Pecherie, 18, 48, 3, 6, 2),
        new("prod.crevettes", "crevettes", "🦐", Pecherie, 19, 24, 3, 3, 1),
        new("prod.huitres", "huîtres", "🦪", Pecherie, 20, 96, 5, 10, 2),
    };

    public static PlotType? Type(string key) => Types.FirstOrDefault(t => t.Key == key);

    public static Product? Product(string key) => Products.FirstOrDefault(p => p.Key == key);

    // What a plot of this type can grow at this garden level, in catalogue order.
    public static IReadOnlyList<Product> CropsFor(string typeKey, int level) =>
        Products.Where(p => p.Types.Contains(typeKey) && p.UnlockLevel <= level).ToList();
}
