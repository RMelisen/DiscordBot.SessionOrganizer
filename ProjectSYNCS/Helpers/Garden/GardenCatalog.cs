namespace ProjectSYNCS.Helpers;

// One kind of plot (Potager, Champ…). Key is stored: append-only. MaxSize is how far a plot of this type
// can be enlarged (sizes run 1..MaxSize). YieldFactor multiplies a *guest* crop only, one whose home
// (Types[0]) is another type: a Potager crop in a Champ gives 1.5× (a field row, not the field's real
// area, which would break the economy). AreaOne is the size-1 area in AreaUnit (« m² », « arbres »…);
// each size step adds half of it, like the harvest (GardenRules.Area).
public sealed record PlotType(string Key, string Name, string Emoji, int UnlockLevel, double YieldFactor, int MaxSize,
    double AreaOne, string AreaUnit);

// What one unit of a product is, in French: One / Many after the number (« 1 pot », « 3 pots »), Per after
// a price (« 7 cailloux le pot de 500 g »). Piece has no words: the product's own noun is counted.
public sealed record GardenUnit(string One, string Many, string Per)
{
    public bool IsPiece => One.Length == 0;
}

// One crop. Key is the full `prod.<slug>` and is stored: append-only. Types are the plot types that
// grow it (the first is its home); BaseUnits is a size-1 harvest at home, in Unit; Price is per unit;
// Xp is garden XP per harvest. Noun is what follows the number and the unit: « de carottes », « d'œufs »,
// or for a Piece the plural noun (« salades »). Seed is what sowing it costs on a size-1 plot at home
// (seeds, plants, young stock), in cailloux; GardenRules.SeedPrice scales it like the harvest.
public sealed record Product(
    string Key, string Name, string Emoji, IReadOnlyList<string> Types,
    int UnlockLevel, int GrowHours, int BaseUnits, int Xp, long Price, GardenUnit Unit, string Noun, long Seed);

// The garden's types and products (Le potager), at kitchen-garden scale: real units and plausible
// quantities for the plot's area, prices close to real euros (1 caillou ≈ 1 €), the design in
// docs/superpowers/specs/2026-12-14-garden-units-design.md. The simulation (GardenSimulation in the
// checks) checks the paybacks. Nothing here reads ItemCatalog.
public static class GardenCatalog
{
    public const string StarterType = "potager";

    // Units: declared before Products, which reads them (same file, so textual order holds).
    public static readonly GardenUnit Kg = new("kg", "kg", "le kg");
    public static readonly GardenUnit Piece = new("", "", "pièce");
    public static readonly GardenUnit Botte = new("botte", "bottes", "la botte");
    public static readonly GardenUnit Sac10 = new("sac", "sacs", "le sac de 10 kg");
    public static readonly GardenUnit Sac25 = new("sac", "sacs", "le sac de 25 kg");
    public static readonly GardenUnit Pot500 = new("pot", "pots", "le pot de 500 g");
    public static readonly GardenUnit Boite6 = new("boîte", "boîtes", "la boîte de 6");
    public static readonly GardenUnit Litre = new("litre", "litres", "le litre");
    public static readonly GardenUnit Douzaine = new("douzaine", "douzaines", "la douzaine");
    public static readonly GardenUnit Bouquet = new("bouquet", "bouquets", "le bouquet");
    public static readonly GardenUnit Toison = new("toison", "toisons", "la toison");
    public static readonly GardenUnit Bougie = new("bougie", "bougies", "la bougie");
    public static readonly GardenUnit Gramme = new("g", "g", "le gramme");
    public static readonly GardenUnit Sachet = new("sachet", "sachets", "le sachet de 50 g");

    // Append-only; the buy card sorts by UnlockLevel, so a type added later can open early.
    public static readonly IReadOnlyList<PlotType> Types = new PlotType[]
    {
        new("potager", "Potager", "🌱", 1, 1.0, 6, 4, "m²"),
        new("champ", "Champ", "🌾", 4, 1.5, 6, 2, "ares"),
        new("verger", "Verger", "🌳", 7, 1.0, 6, 2, "arbres"),
        new("elevage", "Élevage", "🐄", 10, 1.0, 6, 100, "m² d'enclos"),
        new("rucher", "Rucher", "🐝", 7, 1.0, 6, 2, "ruches"),
        new("pecherie", "Pêcherie", "🎣", 10, 1.0, 6, 20, "m² d'étang"),
        new("aromates", "Jardin d'aromates", "🫙", 1, 1.0, 6, 1, "m²"),
        new("bassecour", "Basse-cour", "🐓", 3, 1.0, 6, 20, "m²"),
        new("parterre", "Parterre de fleurs", "💐", 5, 1.0, 6, 4, "m²"),
        new("vigne", "Vigne", "🍷", 9, 1.0, 6, 2, "rangs"),
        // 9.2.0: medicinal plants, the Sauge's trade (docs/village-lore.md, la Maison aux Simples).
        new("simples", "Jardin de simples", "⚗️", 12, 1.0, 6, 4, "carrés"),
    };

    private static readonly string[] PotagerChamp = { "potager", "champ" };
    private static readonly string[] Champ = { "champ" };
    private static readonly string[] Verger = { "verger" };
    private static readonly string[] Elevage = { "elevage" };
    private static readonly string[] Rucher = { "rucher" };
    private static readonly string[] Pecherie = { "pecherie" };
    private static readonly string[] Aromates = { "aromates" };
    // Herbs that were remedies before they were seasoning: at home in the aromates, guests in the simples.
    private static readonly string[] AromatesSimples = { "aromates", "simples" };
    private static readonly string[] Simples = { "simples" };
    private static readonly string[] BasseCour = { "bassecour" };
    private static readonly string[] Parterre = { "parterre" };
    private static readonly string[] Vigne = { "vigne" };

    // Append-only: the first 24 are the 8.34.0 keys in their order; new crops go at the end. The order
    // of a type's crops in its sow menu is catalogue order.
    public static readonly IReadOnlyList<Product> Products = new Product[]
    {
        // key, name, emoji, types, level, hours, units, XP, price, unit, noun, seed
        new("prod.carotte", "carotte", "🥕", PotagerChamp, 1, 8, 16, 5, 1, Kg, "de carottes", 2),
        new("prod.salade", "salade", "🥬", PotagerChamp, 1, 12, 24, 10, 1, Piece, "salades", 2),
        new("prod.poireau", "poireau", "🧅", PotagerChamp, 2, 24, 12, 15, 3, Kg, "de poireaux", 4),
        new("prod.tomate", "tomate", "🍅", PotagerChamp, 3, 48, 32, 30, 3, Kg, "de tomates", 10),
        new("prod.potiron", "potiron", "🎃", PotagerChamp, 5, 72, 12, 40, 12, Piece, "potirons", 14),
        new("prod.ble", "blé", "🌾", Champ, 4, 24, 16, 15, 3, Sac10, "de blé", 5),
        new("prod.orge", "orge", "🍺", Champ, 6, 36, 16, 25, 4, Sac10, "d'orge", 6),
        new("prod.lin", "lin", "🌸", Champ, 8, 60, 40, 35, 4, Kg, "de lin", 16),
        new("prod.sarrasin", "sarrasin", "🥞", Champ, 11, 72, 40, 40, 5, Kg, "de sarrasin", 20),
        new("prod.riz", "riz", "🍚", Champ, 14, 96, 120, 50, 2, Kg, "de riz", 24),
        new("prod.pomme", "pomme", "🍎", Verger, 7, 48, 60, 30, 2, Kg, "de pommes", 6),
        new("prod.poire", "poire", "🍐", Verger, 9, 72, 70, 40, 3, Kg, "de poires", 11),
        new("prod.prune", "prune", "🫐", Verger, 12, 72, 60, 40, 4, Kg, "de prunes", 12),
        new("prod.noix", "noix", "🌰", Verger, 16, 120, 40, 60, 10, Kg, "de noix", 20),
        new("prod.oeufs", "œufs", "🥚", BasseCour, 3, 12, 20, 10, 2, Boite6, "d'œufs", 2),
        new("prod.lait", "lait", "🥛", Elevage, 10, 24, 90, 15, 1, Litre, "de lait", 5),
        new("prod.poulet", "poulet", "🍗", BasseCour, 10, 72, 18, 40, 15, Piece, "poulets", 14),
        new("prod.porc", "porc", "🥓", Elevage, 17, 120, 56, 60, 9, Kg, "de porc", 25),
        new("prod.miel", "miel", "🍯", Rucher, 7, 36, 20, 30, 7, Pot500, "de miel", 7),
        new("prod.cire", "cire", "🕯️", Rucher, 13, 96, 32, 50, 10, Bougie, "de cire", 16),
        new("prod.poisson", "poisson", "🐟", Pecherie, 10, 16, 8, 15, 12, Kg, "de poisson", 5),
        new("prod.ecrevisses", "écrevisses", "🦞", Pecherie, 18, 48, 8, 30, 25, Kg, "d'écrevisses", 10),
        new("prod.crevettes", "crevettes", "🦐", Pecherie, 19, 24, 6, 15, 18, Kg, "de crevettes", 5),
        new("prod.huitres", "huîtres", "🦪", Pecherie, 20, 96, 48, 50, 9, Douzaine, "d'huîtres", 22),

        // 9.1.0. Potager (the Champ grows them too)
        new("prod.haricots", "haricots", "🫘", PotagerChamp, 1, 24, 6, 15, 4, Kg, "de haricots", 2),
        new("prod.courgette", "courgette", "🥒", PotagerChamp, 1, 24, 16, 15, 2, Kg, "de courgettes", 3),
        new("prod.petits_pois", "petits pois", "🫛", PotagerChamp, 4, 36, 8, 25, 5, Kg, "de petits pois", 4),
        new("prod.ail", "ail", "🧄", PotagerChamp, 6, 72, 6, 40, 8, Kg, "d'ail", 5),
        new("prod.fraise", "fraise", "🍓", PotagerChamp, 7, 48, 6, 30, 8, Kg, "de fraises", 5),
        new("prod.poivron", "poivron", "🫑", PotagerChamp, 8, 48, 12, 30, 4, Kg, "de poivrons", 5),
        new("prod.melon", "melon", "🍈", PotagerChamp, 9, 72, 12, 40, 4, Piece, "melons", 5),
        new("prod.aubergine", "aubergine", "🍆", PotagerChamp, 9, 48, 16, 30, 3, Kg, "d'aubergines", 5),
        new("prod.piment", "piment", "🌶️", PotagerChamp, 11, 48, 4, 30, 10, Kg, "de piments", 4),
        // Champ
        new("prod.pomme_de_terre", "pomme de terre", "🥔", Champ, 4, 48, 20, 30, 4, Sac25, "de pommes de terre", 8),
        new("prod.mais", "maïs", "🌽", Champ, 6, 72, 18, 40, 3, Sac10, "de maïs", 5),
        new("prod.tournesol", "tournesol", "🌻", Champ, 8, 72, 50, 40, 3, Kg, "de graines de tournesol", 15),
        // Verger
        new("prod.cerise", "cerise", "🍒", Verger, 7, 48, 30, 30, 4, Kg, "de cerises", 6),
        new("prod.citron", "citron", "🍋", Verger, 10, 48, 50, 30, 3, Kg, "de citrons", 8),
        new("prod.kiwi", "kiwi", "🥝", Verger, 14, 72, 60, 40, 3, Kg, "de kiwis", 9),
        new("prod.chataigne", "châtaigne", "🌰", Verger, 17, 120, 80, 60, 4, Kg, "de châtaignes", 16),
        new("prod.olive", "olive", "🫒", Verger, 18, 96, 40, 50, 5, Kg, "d'olives", 10),
        // Rucher
        new("prod.pollen", "pollen", "🏵️", Rucher, 11, 48, 2, 30, 25, Kg, "de pollen", 3),
        // Élevage
        new("prod.laine", "laine", "🐑", Elevage, 16, 120, 8, 60, 15, Toison, "de laine", 6),
        new("prod.lait_chevre", "lait de chèvre", "🐐", Elevage, 18, 24, 30, 15, 2, Litre, "de lait de chèvre", 3),
        new("prod.boeuf", "bœuf", "🥩", Elevage, 20, 120, 30, 60, 15, Kg, "de bœuf", 23),
        // Pêcherie
        new("prod.truite", "truite", "🐠", Pecherie, 11, 48, 10, 30, 14, Kg, "de truite", 7),
        new("prod.calamar", "calamar", "🦑", Pecherie, 13, 48, 6, 30, 15, Kg, "de calamar", 5),
        new("prod.crabe", "crabe", "🦀", Pecherie, 20, 96, 10, 50, 15, Piece, "crabes", 8),
        // Jardin d'aromates
        new("prod.basilic", "basilic", "🌿", Aromates, 1, 12, 16, 10, 2, Botte, "de basilic", 3),
        new("prod.persil", "persil", "☘️", Aromates, 1, 24, 12, 15, 1, Botte, "de persil", 1),
        new("prod.menthe", "menthe", "🍃", Aromates, 2, 24, 10, 15, 2, Botte, "de menthe", 2),
        new("prod.thym", "thym", "🪴", AromatesSimples, 4, 72, 20, 40, 2, Botte, "de thym", 4),
        new("prod.gingembre", "gingembre", "🫚", Aromates, 8, 96, 6, 50, 10, Kg, "de gingembre", 6),
        new("prod.safran", "safran", "💮", Aromates, 15, 120, 4, 60, 30, Gramme, "de safran", 12),
        // Basse-cour
        new("prod.caille", "caille", "🐦", BasseCour, 4, 48, 12, 30, 4, Piece, "cailles", 2),
        new("prod.lapin", "lapin", "🐇", BasseCour, 6, 72, 10, 40, 12, Piece, "lapins", 6),
        new("prod.canard", "canard", "🦆", BasseCour, 8, 96, 8, 50, 20, Piece, "canards", 8),
        new("prod.oie", "oie", "🪿", BasseCour, 12, 120, 4, 60, 35, Piece, "oies", 7),
        new("prod.dinde", "dinde", "🦃", BasseCour, 14, 120, 6, 60, 30, Piece, "dindes", 9),
        // Parterre de fleurs
        new("prod.tulipe", "tulipe coupée", "🌷", Parterre, 5, 48, 16, 30, 4, Bouquet, "de tulipes", 6),
        new("prod.rose", "rose", "🌹", Parterre, 7, 72, 12, 40, 8, Bouquet, "de roses", 10),
        new("prod.lavande", "lavande", "🪻", Parterre, 9, 96, 20, 50, 6, Bouquet, "de lavande", 12),
        new("prod.pivoine", "pivoine", "🌺", Parterre, 11, 72, 12, 40, 10, Bouquet, "de pivoines", 12),
        // Vigne
        new("prod.raisin", "raisin", "🍇", Vigne, 9, 96, 60, 50, 3, Kg, "de raisin", 9),
        // 9.1.1: more crops
        new("prod.radis", "radis", "🔴", PotagerChamp, 1, 8, 12, 5, 2, Botte, "de radis", 2),
        new("prod.epinards", "épinards", "🥗", PotagerChamp, 5, 24, 8, 15, 4, Kg, "d'épinards", 3),
        new("prod.avoine", "avoine", "🥣", Champ, 9, 36, 20, 25, 3, Sac10, "d'avoine", 6),
        new("prod.ciboulette", "ciboulette", "🌱", Aromates, 1, 24, 12, 15, 1, Botte, "de ciboulette", 1),
        new("prod.romarin", "romarin", "🌲", AromatesSimples, 3, 72, 20, 40, 2, Botte, "de romarin", 4),
        new("prod.coriandre", "coriandre", "🍀", Aromates, 5, 24, 12, 15, 2, Botte, "de coriandre", 2),
        new("prod.sauge", "sauge", "🍵", AromatesSimples, 7, 48, 16, 30, 2, Botte, "de sauge", 3),
        new("prod.estragon", "estragon", "🎋", Aromates, 10, 48, 10, 30, 3, Botte, "d'estragon", 3),
        new("prod.oeufs_caille", "œufs de caille", "🍳", BasseCour, 5, 24, 10, 15, 3, Douzaine, "d'œufs de caille", 2),
        new("prod.pintade", "pintade", "🐓", BasseCour, 11, 96, 8, 50, 15, Piece, "pintades", 6),
        new("prod.muguet", "muguet", "🔔", Parterre, 5, 48, 12, 30, 3, Bouquet, "de muguet", 4),
        new("prod.dahlia", "dahlia", "🌼", Parterre, 8, 72, 12, 40, 6, Bouquet, "de dahlias", 7),
        new("prod.iris", "iris", "💜", Parterre, 13, 72, 12, 40, 8, Bouquet, "d'iris", 10),
        new("prod.lys", "lys", "⚜️", Parterre, 15, 96, 12, 50, 12, Bouquet, "de lys", 14),
        new("prod.abricot", "abricot", "🥭", Verger, 8, 48, 30, 30, 4, Kg, "d'abricots", 6),
        new("prod.peche", "pêche", "🍑", Verger, 11, 72, 50, 40, 4, Kg, "de pêches", 10),
        new("prod.figue", "figue", "🟣", Verger, 13, 72, 30, 40, 7, Kg, "de figues", 11),
        new("prod.noisette", "noisette", "🥜", Verger, 15, 120, 30, 60, 10, Kg, "de noisettes", 15),
        new("prod.propolis", "propolis", "🧪", Rucher, 14, 120, 100, 60, 2, Gramme, "de propolis", 10),
        new("prod.gelee_royale", "gelée royale", "👑", Rucher, 17, 120, 50, 60, 6, Gramme, "de gelée royale", 15),
        new("prod.feuilles_vigne", "feuilles de vigne", "🍂", Vigne, 10, 24, 4, 15, 6, Kg, "de feuilles de vigne", 1),
        new("prod.muscat", "muscat", "🥂", Vigne, 13, 96, 40, 50, 5, Kg, "de muscat", 10),
        new("prod.raisin_noir", "raisin noir", "🍷", Vigne, 16, 120, 60, 60, 4, Kg, "de raisin noir", 12),
        new("prod.lait_brebis", "lait de brebis", "🍼", Elevage, 12, 24, 20, 15, 3, Litre, "de lait de brebis", 3),
        new("prod.agneau", "agneau", "🍖", Elevage, 14, 120, 30, 60, 12, Kg, "d'agneau", 18),
        new("prod.moules", "moules", "🐚", Pecherie, 12, 48, 20, 30, 5, Kg, "de moules", 5),
        new("prod.anguille", "anguille", "🐍", Pecherie, 16, 96, 8, 50, 25, Kg, "d'anguille", 10),
        new("prod.saumon", "saumon", "🍣", Pecherie, 17, 72, 15, 40, 16, Kg, "de saumon", 12),
        // 9.2.0: Jardin de simples (dried flowers and leaves by the sachet, roots by the kg)
        new("prod.camomille", "camomille", "🫖", Simples, 12, 48, 20, 30, 5, Sachet, "de camomille", 10),
        new("prod.melisse", "mélisse", "💚", Simples, 12, 24, 12, 15, 4, Sachet, "de mélisse", 5),
        new("prod.souci", "souci", "🟠", Simples, 13, 48, 24, 30, 4, Sachet, "de fleurs de souci", 10),
        new("prod.verveine", "verveine", "🧉", Simples, 14, 72, 24, 40, 6, Sachet, "de verveine", 14),
        new("prod.valeriane", "valériane", "🐈", Simples, 15, 96, 6, 50, 40, Kg, "de racine de valériane", 24),
        new("prod.guimauve", "guimauve", "🍬", Simples, 16, 72, 5, 40, 35, Kg, "de racine de guimauve", 18),
        new("prod.millepertuis", "millepertuis", "⭐", Simples, 17, 72, 20, 40, 9, Sachet, "de millepertuis", 18),
        new("prod.arnica", "arnica", "🩹", Simples, 18, 96, 16, 50, 15, Sachet, "d'arnica", 24),
        new("prod.angelique", "angélique", "😇", Simples, 19, 120, 8, 60, 35, Kg, "d'angélique", 28),
        new("prod.gentiane", "gentiane", "⛰️", Simples, 20, 120, 5, 60, 70, Kg, "de racine de gentiane", 35),
    };

    public static PlotType? Type(string key) => Types.FirstOrDefault(t => t.Key == key);

    public static Product? Product(string key) => Products.FirstOrDefault(p => p.Key == key);

    // What a plot of this type can grow at this garden level, by opening level (stable: catalogue order
    // within a level), so a sow menu reads in the order crops arrive.
    public static IReadOnlyList<Product> CropsFor(string typeKey, int level) =>
        Products.Where(p => p.Types.Contains(typeKey) && p.UnlockLevel <= level).OrderBy(p => p.UnlockLevel).ToList();
}
