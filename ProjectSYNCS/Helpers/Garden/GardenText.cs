using Discord;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Helpers;

// Le potager's French: the labels the card shows, the refusals (private) and the few short lines she
// says above the card after a harvest, a purchase, a help or a level-up. Pure, so the checks can
// read them. The lines follow docs/syncs-voice.md: never gender the person, no kaomoji from the
// owner's refused list. Pools are sent through ResponsePicker; `{0}`… are documented above each.
public static class GardenText
{
    /// <summary>A product's picture: the catalogue's emoji. Produce has no drawn icon (dropped for now).</summary>
    public static string ProductEmoji(Product p) => p.Emoji;

    /// <summary>« 🥕 carotte »: the picture and the name.</summary>
    public static string ProductLabel(Product p) => $"{ProductEmoji(p)} {p.Name}";

    /// <summary>« Potager 2 », without a picture.</summary>
    public static string PlotName(PlotType type, int slot) => $"{type.Name} {slot}";

    /// <summary>
    /// An amount of a product in its unit: « 16 kg de carottes », « 1 pot de miel », « 20 boîtes d'œufs »,
    /// and for a piece the noun itself: « 1 salade », « 24 salades ». Numbers grouped like every number she prints.
    /// </summary>
    public static string Amount(Product p, long n)
    {
        var number = LevelCardUi.Xp(n);
        if (p.Unit.IsPiece) return n == 1 ? $"1 {p.Name}" : $"{number} {p.Noun}";
        return $"{number} {(n == 1 ? p.Unit.One : p.Unit.Many)} {p.Noun}";
    }

    /// <summary>Time neighbours saved: « 45 min » under an hour, « 7 h » under a day, then « 3 j 4 h » (« 3 j »).</summary>
    public static string SavedTime(long seconds)
    {
        var minutes = Math.Max(0, seconds) / 60;
        if (minutes < 60) return $"{minutes} min";
        var hours = minutes / 60;
        if (hours < 24) return $"{hours} h";
        var days = LevelCardUi.Xp(hours / 24);
        return hours % 24 == 0 ? $"{days} j" : $"{days} j {hours % 24} h";
    }

    /// <summary>A balance in cailloux with its sign: « +1 234 cailloux », « −560 cailloux », « 0 caillou ».</summary>
    public static string Signed(long cailloux) => cailloux switch
    {
        > 0 => "+" + PebbleEconomy.Cailloux(cailloux),
        < 0 => "−" + PebbleEconomy.Cailloux(-cailloux),
        _ => PebbleEconomy.Cailloux(0),
    };

    /// <summary>The price of one unit: « 1 caillou le kg », « 12 cailloux pièce ».</summary>
    public static string PriceLabel(Product p) => $"{PebbleEconomy.Cailloux(p.Price)} {p.Unit.Per}";

    /// <summary>A plot's area at this size: « 4 m² », « 1,5 m² », « 7 arbres ».</summary>
    public static string AreaLabel(PlotType type, int size) =>
        $"{GardenRules.Area(type, size).ToString("0.#", Fr)} {type.AreaUnit}";

    private static readonly System.Globalization.CultureInfo Fr = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>The XP line of the heading: « Niveau 3 · 48/73 XP ». No top level: there is always a next one.</summary>
    public static string LevelLine(long xp)
    {
        var level = GardenRules.LevelFor(xp);
        return $"Niveau {level} · {LevelCardUi.Xp(xp)}/{LevelCardUi.Xp(GardenRules.XpFor(level + 1))} XP";
    }

    // The explanation under a refusal; a private message (answers to a click are never public).
    public static string Refusal(GardenOutcome outcome) => outcome switch
    {
        GardenOutcome.NotOwner => "Ce potager n'est pas à toi. Les registres, c'est moi : je sais qui possède quoi.",
        GardenOutcome.UnknownPlot => "Cette parcelle n'existe plus. Je l'ai cherchée partout dans la base, rien.",
        GardenOutcome.Locked => "Ton potager n'a pas encore le niveau pour ça. Récolte encore un peu.",
        GardenOutcome.WrongType => "Ça ne pousse pas dans cette parcelle.",
        GardenOutcome.Busy => "Il y a déjà quelque chose en terre, ici.",
        GardenOutcome.NotReady => "Ce n'est pas encore mûr. Hmpf. " + Emotes.SyncsSulk,   // she pouts (the owner's call)
        GardenOutcome.Idle => "Il n'y a rien en terre, ici.",
        GardenOutcome.TooPoor => "Tu n'as pas assez de cailloux pour ça.",
        GardenOutcome.MaxSize => "Cette parcelle a déjà sa taille maximale.",
        GardenOutcome.OwnGarden => "Aider son propre potager, c'est juste de la jardinerie. Un coup de main, c'est chez les autres.",
        GardenOutcome.AlreadyHelpedToday => "Tu as déjà donné un coup de main dans ce potager aujourd'hui. Reviens demain.",
        GardenOutcome.HelpsFull => "Cette culture a déjà reçu tous les coups de main possibles.",
        GardenOutcome.Bot => "Les bots n'ont pas de potager, et ne donnent pas de coups de main non plus.",
        GardenOutcome.AlreadyReady => "C'est déjà mûr : trop tard pour aider, il n'y a plus qu'à récolter.",
        GardenOutcome.Stale => "Le prix a changé entre-temps : regarde à nouveau avant de confirmer.",
        _ => "Ça n'a pas marché.",
    };

    /// <summary>`{0}` is the name of someone who has no garden.</summary>
    public const string NoGarden = "{0} n'a pas encore de potager. Ça viendra peut-être.";

    public const string BotGarden = "Un bot n'a pas de potager. Moi non plus : j'ai déjà assez à faire avec les vôtres.";

    public const string OwnerOnly = "Ce potager n'est pas à toi : seul son propriétaire peut y toucher. Toi, tu peux donner un coup de main.";

    public const string NotYourCard = "Cette carte n'est pas la tienne : lance `/garden view` pour avoir la tienne.";

    public const string BuyIntro = "Une nouvelle parcelle coûte {0}. Quelle sorte de terrain ?";

    // `{0}` the plot, `{1}` and `{2}` its area now and after (« 4 m² », « 6 m² »), `{3}` the price.
    public const string GrowIntro = "Agrandir {0}, de {1} à {2}, coûte {3}. Ce qui est déjà en terre garde sa récolte ; les suivantes seront plus grosses.";

    public const string NothingToHelp = "Rien à aider sur cette parcelle pour l'instant : la terre est vide, c'est déjà mûr, ou elle a eu tous ses coups de main.";

    // The overview's footer: what « Ouvrir » is for.
    public const string OverviewHintOwner = "Ouvre une parcelle pour semer, récolter ou l'agrandir. Tes voisins peuvent l'ouvrir pour te donner un coup de main.";

    public const string OverviewHintVisitor = "Ouvre une parcelle pour donner un coup de main.";

    // `{0}` is what came in (« 🥕 16 kg de carottes, 🥬 24 salades »).
    public static readonly string[] HarvestLines =
    {
        "Récolte rentrée : {0}. Je note tout, évidemment.",
        "{0}, rangé dans ton inventaire par mes soins.",
        "Voilà pour la récolte : {0}. Je ne mange pas de légumes, mais je sais très bien les compter.",
        "{0}. Ça a poussé pendant que tu faisais autre chose : c'est tout le principe.",
        "Au grenier : {0}. Les registres sont à jour.",
    };

    // `{0}` is the type bought (« 🌾 Champ »).
    public static readonly string[] BoughtLines =
    {
        "Nouvelle parcelle : {0}. J'ai mis le cadastre à jour.",
        "Une parcelle de plus, un {0}. Les cailloux ont changé de poche, je regarde ailleurs.",
        "{0} ajouté à ton potager. Il ne reste plus qu'à semer.",
    };

    public static readonly string[] EnlargedLines =
    {
        "Parcelle agrandie ! Les prochaines récoltes s'en souviendront.",
        "Plus grande, la parcelle. Ce qui est déjà en terre ne change pas : je précise parce que quelqu'un râlera.",
        "Agrandie. Je tiens le compte des mètres carrés, ne me demande pas pourquoi.",
    };

    // `{0}` is the neighbour, `{1}` the owner, `{2}` the crop (« 🥕 carotte »).
    public static readonly string[] HelpedLines =
    {
        "{0} donne un coup de main chez {1} : {2} avance. Je note, c'est mignon.",
        "{0} a aidé {1}, et {2} pousse plus vite. Je note, c'est adorable.",
        "{0} a fait un saut chez {1}. {2} gagne du temps. Je ne dis rien, mais je suis touchée.",
    };

    // `{0}` is who levelled up, `{1}` the level. What the level opens is not said (the owner's call).
    public static readonly string[] LevelUpLines =
    {
        "{0} passe au niveau {1} du potager !",
        "Niveau {1} pour {0}. Les mains sont de plus en plus vertes.",
        "Niveau {1} pour {0} ! Je suis presque fière.",
    };

    /// <summary>The harvested crops as « 🥕 24 kg de carottes, 🥬 24 salades », a crop once however many plots gave it.</summary>
    public static string Harvested(IEnumerable<HarvestLine> lines) =>
        string.Join(", ", lines
            .GroupBy(l => l.ProductKey)
            .Select(g => (Product: GardenCatalog.Product(g.Key), Units: g.Sum(l => l.Units)))
            .Where(x => x.Product is not null)
            .Select(x => $"{ProductEmoji(x.Product!)} {Amount(x.Product!, x.Units)}"));

    /// <summary>A person's name as shown inside a line: hostile text is escaped.</summary>
    public static string Safe(string name) => Format.Sanitize(name);
}
