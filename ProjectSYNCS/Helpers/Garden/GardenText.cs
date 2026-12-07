using Discord;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Helpers;

// Le potager's French: the labels the card shows, the refusals (private) and the few short lines she
// says above the card after a harvest, a purchase, a help or a level-up. Pure, so the checks can
// read them. The lines follow docs/syncs-voice.md: never gender the person, no kaomoji from the
// owner's refused list. Pools are sent through ResponsePicker; `{0}`… are documented above each.
public static class GardenText
{
    /// <summary>A product's picture: its uploaded icon when there is one, else the catalogue's emoji.</summary>
    public static string ProductEmoji(Product p) => ItemEmojis.For(p.Key) ?? p.Emoji;

    /// <summary>« 🥕 carotte »: the picture and the name.</summary>
    public static string ProductLabel(Product p) => $"{ProductEmoji(p)} {p.Name}";

    /// <summary>« Potager n°2 », without a picture.</summary>
    public static string PlotName(PlotType type, int slot) => $"{type.Name} n°{slot}";

    /// <summary>A crop or a plot type by its key, for « what the next level opens ».</summary>
    public static string Unlocked(string key) =>
        GardenCatalog.Type(key) is { } type ? $"{(StartsWithVowel(type.Name) ? "l'" : "le ")}{type.Name} {type.Emoji}"
        : GardenCatalog.Product(key) is { } product ? ProductLabel(product)
        : key;

    // A plot type's name starts with a vowel (É included) when the article elides: « l'Élevage ».
    private static bool StartsWithVowel(string name) => name.Length > 0 && "AEIOUYÀÂÉÈÊÎÔÛ".Contains(char.ToUpperInvariant(name[0]));

    /// <summary>What a level opens, as one phrase (« le Verger 🌳, 🥕 carotte »), or null when it opens nothing.</summary>
    public static string? UnlockedAt(int level)
    {
        var keys = GardenRules.UnlocksAt(level);
        return keys.Count == 0 ? null : string.Join(", ", keys.Select(Unlocked));
    }

    /// <summary>The XP line of the heading: « Niveau 3 · 48/73 XP », or the top level.</summary>
    public static string LevelLine(long xp)
    {
        var level = GardenRules.LevelFor(xp);
        return level >= GardenRules.MaxLevel
            ? $"Niveau {level} (le plus haut) · {LevelCardUi.Xp(xp)} XP"
            : $"Niveau {level} · {LevelCardUi.Xp(xp)}/{LevelCardUi.Xp(GardenRules.XpFor(level + 1))} XP";
    }

    // The explanation under a refusal; a private message (answers to a click are never public).
    public static string Refusal(GardenOutcome outcome) => outcome switch
    {
        GardenOutcome.NotOwner => "Ce potager n'est pas à toi. Les registres, c'est moi : je sais qui possède quoi.",
        GardenOutcome.UnknownPlot => "Cette parcelle n'existe plus. Je l'ai cherchée partout dans la base, rien.",
        GardenOutcome.Locked => "Ton potager n'a pas encore le niveau pour ça. Récolte encore un peu.",
        GardenOutcome.WrongType => "Ça ne pousse pas dans cette parcelle.",
        GardenOutcome.Busy => "Il y a déjà quelque chose en terre, ici.",
        GardenOutcome.NotReady => "Ce n'est pas encore mûr. Une carotte ne se presse pas.",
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

    public const string GrowIntro = "Agrandir {0}, de la taille {1} à la taille {2}, coûte {3}. Ce qui est déjà en terre garde sa récolte ; les suivantes seront plus grosses.";

    public const string NothingToHelp = "Rien à aider ici pour l'instant : tout est mûr ou la terre est vide. Reviens plus tard.";

    // `{0}` is what came in (« 🥕 carotte ×2, 🥬 salade ×1 »).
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

    // `{0}` is who levelled up, `{1}` the level, `{2}` what it opens (« le Verger 🌳 », « 🍅 tomate »).
    public static readonly string[] LevelUpOpensLines =
    {
        "{0} passe au niveau {1} du potager ! Au programme : {2}.",
        "Niveau {1} pour {0} ! Ça ouvre {2}. Je suis presque fière.",
    };

    // The same when the level opens nothing.
    public static readonly string[] LevelUpLines =
    {
        "{0} passe au niveau {1} du potager !",
        "Niveau {1} pour {0}. Les mains sont de plus en plus vertes.",
    };

    /// <summary>The harvested crops as « 🥕 carotte ×2, 🥬 salade ×1 », a crop once however many plots gave it.</summary>
    public static string Harvested(IEnumerable<HarvestLine> lines) =>
        string.Join(", ", lines
            .GroupBy(l => l.ProductKey)
            .Select(g => (Product: GardenCatalog.Product(g.Key), Units: g.Sum(l => l.Units)))
            .Where(x => x.Product is not null)
            .Select(x => $"{ProductLabel(x.Product!)} ×{x.Units}"));

    /// <summary>A person's name as shown inside a line: hostile text is escaped.</summary>
    public static string Safe(string name) => Format.Sanitize(name);
}
