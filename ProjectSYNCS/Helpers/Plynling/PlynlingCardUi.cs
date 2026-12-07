using Discord;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Helpers;

// The text on a Plynling card — pure string work, like LevelCardUi, so it is checkable
// without a gateway. The module assembles the components around it.
public static class PlynlingCardUi
{
    // Names are chosen by users and shown publicly: markdown and mention syntax are
    // neutralised here, and every send is AllowedMentions.None on top.
    public static string SafeName(string name) => Format.Sanitize(name);

    // The abandon confirmation: the typed name must be the Plynling's, ignoring case, the
    // spaces around it and how many spaces sit between its words — but not a missing space.
    public static bool NamesMatch(string typed, string name) =>
        string.Equals(Normalize(typed), Normalize(name), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string s) =>
        string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static string Percent(double value) => $"{(int)Math.Round(value * 100)} %";

    public static string Bar(double value) => LevelCardUi.ProgressBar((long)Math.Round(value * 1000), 1000);

    // A title that follows a name or a verb loses its capital article (« La Nez-en-l'air » → « la Nez-en-l'air »);
    // one that stands alone keeps it.
    public static string LowerArticle(string title)
    {
        foreach (var article in new[] { "Les ", "Le ", "La ", "L'" })
            if (title.StartsWith(article, StringComparison.Ordinal))
                return char.ToLowerInvariant(title[0]) + title[1..];
        return title;
    }

    // partnerName: its living partner, if it has one (one at most), already known by the caller.
    // epithet: its latest story title (« la Nez-en-l'air »), shown after the name.
    // outfit: what it wears, by default what is stored on it; the cosmetics screen's try-on passes a
    // changed copy, so a preview never writes to the Plynling.
    public static string Heading(Plynling p, DateTimeOffset now, string? partnerName = null, string? epithet = null, Outfit? outfit = null)
    {
        var info = PlynlingCatalog.Info(p.Species);
        var age = LevelCardUi.Duration((long)PlynlingLife.Age(p, now).TotalMinutes);
        var worn = outfit ?? Outfit.Of(p);
        // The gender sign sits on the species line, not in the heading: a "## " line renders
        // ♂/♀ at heading size, far too big beside the name.
        var title = worn.Title is { } t ? $"*« {CosmeticCatalog.TitleFor(t, p.Gender)} »*\n" : "";
        // « Porte A », « Porte A et B », « Porte A, B et C ».
        var items = worn.Items.Select(i => $"{i.Item.Emoji} {i.Item.Name}").ToList();
        var accessory = items.Count == 0 ? ""
            : "\nPorte " + (items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " et " + items[^1]);
        // « Entouré de bulles », « Entouré d'éclairs »: de elides before a vowel.
        var auraName = worn.Aura?.Name.ToLower(System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
        accessory += worn.Aura is { } au && auraName is not null
            ? $"\n{au.Emoji} {p.Gender.Agree("Entouré", "Entourée")} {(AccessoryNotices.StartsWithVowelSound(auraName) ? "d'" : "de ")}{auraName}"
            : "";
        return $"## {SafeName(p.Name)}{(epithet is null ? "" : ", " + LowerArticle(epithet))}\n" + title +
               $"{p.Gender.Symbol()} {info.Name}\n" +
               $"À <@{p.OwnerId}> · {StageLabel(PlynlingLife.Stage(p, now), p.Gender)} · {p.Gender.Agree("âgé", "âgée")} de {age}" +
               accessory +
               "\n" + PassionsLine(p) +
               (partnerName is null ? "" : $"\n💞 En couple avec **{SafeName(partnerName)}**");
    }

    // Its passions, innate then taught, on one line of the heading — no extra component.
    public static string PassionsLine(Plynling p)
    {
        var passions = PlynlingPassions.Of(p);
        return $"**{(passions.Count > 1 ? "Passions" : "Passion")}** : " + string.Join(" · ", passions.Select(x => x.Display()));
    }

    // Ping-Qilin's card: when SYNCS last fed and petted her (PlynlingLife.Tend), on a line of the status text —
    // no extra component. Null for anyone else, for a grave, and before her first top-up. Baths are not shown.
    public static string? MascotCareLine(Plynling p)
    {
        if (!PlynlingMascot.Is(p) || p.DiedAt is not null) return null;
        static string Ago(DateTimeOffset at) => $"<t:{at.ToUnixTimeSeconds()}:R>";
        return (p.LastTendMealAt, p.LastTendPetAt) switch
        {
            ({ } meal, { } pet) => $"🤍 Repas de SYNCS {Ago(meal)} · Câlin {Ago(pet)}",
            ({ } meal, null) => $"🤍 Repas de SYNCS {Ago(meal)}",
            (null, { } pet) => $"🤍 Câlin de SYNCS {Ago(pet)}",
            _ => null,
        };
    }

    public static string Status(Plynling p, DateTimeOffset now)
    {
        if (p.DiedAt is { } died)
        {
            var lived = PlynlingLife.Age(p, now);
            var memorial = PlynlingCatalog.MemorialName(PlynlingCatalog.MemorialTier(p));
            var cause = p.DeathCause == DeathCause.Illness ? " de maladie" : "";
            return $"🪦 {p.Gender.Agree("Mort", "Morte")}{cause} <t:{died.ToUnixTimeSeconds()}:R>, après {LevelCardUi.Duration((long)lived.TotalMinutes)} de vie. " +
                   $"{p.Gender.Agree("Il", "Elle")} repose sous {memorial}.";
        }

        var hunger = PlynlingLife.HungerAt(p, now);
        var happiness = PlynlingLife.HappinessAt(p, now);
        var hygiene = PlynlingLife.HygieneAt(p, now);
        // Only a freeze is shown beside the hunger bar. A living Plynling's card deliberately
        // carries no "mourra de faim dans …" countdown — the owner removed it; the bar and the
        // mood already say how hungry it is. The absolute :f form is the one that takes "jusqu'au".
        var clock = p.FrozenAt is null
            ? PlynlingLife.IsAsleep(now) ? $" · 💤 {p.Gender.Agree("Endormi", "Endormie")} jusqu'à 5 h" : ""
            : p.FreezeUntil is { } until
                ? $" · ❄️ {p.Gender.Agree("Gelé", "Gelée")} jusqu'au <t:{until.ToUnixTimeSeconds()}:f>"
                : $" · ❄️ {p.Gender.Agree("Gelé", "Gelée")} par le staff";

        // The mood gets its own line: it covers hunger as well as happiness, so beside the
        // happiness bar a starving Plynling would read "Bonheur 20 % · affamé".
        // « sale » rides on the mood line rather than replacing the mood: it is a state on top of
        // it (the dirt is an overlay on the face, not a face of its own). Hidden under the ice.
        var dirty = p.FrozenAt is null && PlynlingLife.IsDirty(p, now) ? " · sale" : "";
        return $"{Gauge("Faim", hunger)}{clock}\n" +
               $"{Gauge("Bonheur", happiness)}\n" +
               $"{Gauge("Hygiène", hygiene)}\n" +
               $"`{"Humeur".PadRight(GaugeLabelWidth)}{MoodLabel(PlynlingLife.Mood(p, now), p.Gender)}{dirty}`";
    }

    // The label sits inside the bar's code span, padded to one width: Discord's text is
    // proportional, so bold labels of different lengths pushed each bar to a different column.
    // In monospace they all start, and end, at the same place — and so do the percentages. The
    // mood line uses the same span and padding, so the mood starts where the bars do.
    private const int GaugeLabelWidth = 8;

    private static string Gauge(string label, double value) =>
        $"`{label.PadRight(GaugeLabelWidth)}{Bar(value)}` {Percent(value)}";

    public static string MoodLabel(PlynlingMood mood, PlynlingGender gender) => mood switch
    {
        PlynlingMood.Happy => gender.Agree("heureux", "heureuse"),
        PlynlingMood.Sad => "triste",
        PlynlingMood.Hungry => gender.Agree("affamé", "affamée"),
        PlynlingMood.Starving => gender.Agree("mourant de faim", "mourante de faim"),
        PlynlingMood.Frozen => gender.Agree("gelé", "gelée"),
        PlynlingMood.Sleeping => gender.Agree("endormi", "endormie"),
        PlynlingMood.Angry => gender.Agree("fâché", "fâchée"),
        PlynlingMood.Sick => "malade",
        _ => gender.Agree("content", "contente"),
    };

    public static string StageLabel(PlynlingStage stage, PlynlingGender gender) => stage switch
    {
        PlynlingStage.Baby => "bébé",
        PlynlingStage.Teen => "ado",
        PlynlingStage.Elder => gender.Agree("ancien", "ancienne"),
        _ => "adulte",
    };

    public static string FoodEffect(FoodInfo food)
    {
        var parts = new List<string>();
        if (food.Hunger > 0) parts.Add($"+{(int)Math.Round(food.Hunger * 100)} % de faim");
        if (food.Happiness > 0) parts.Add($"+{(int)Math.Round(food.Happiness * 100)} % de bonheur");
        return string.Join(", ", parts);
    }

    // A « Nourrir » option's label: the owner's stock of it when there is any — one is all a
    // meal takes from their own pantry — else the owner's price.
    // A garden food is never priced: with none in stock it says where it comes from.
    public static string FoodOptionLabel(FoodInfo food, int inStock) => inStock > 0
        ? $"{food.Name} — {inStock} en stock"
        : food.PantryOnly ? $"{food.Name} — garde-manger seulement"
        : $"{food.Name} — {PebbleEconomy.Cailloux(food.Price)}";

    // A « Nourrir » option's second line: what it does, and what it costs someone who is not
    // the owner (the label already shows the owner's price). Discord caps it at 100.
    public static string FoodOptionDescription(FoodInfo food) => food.PantryOnly
        ? $"{FoodEffect(food)} · 2 du garde-manger pour un autre"
        : $"{FoodEffect(food)} · {PebbleEconomy.Cailloux(PlynlingLife.FeedPrice(food, isOwner: false))} pour un autre";

    public static string GraveyardTitle(ulong owner, GraveSortLabel sort) =>
        (owner == 0 ? "## 🪦 Cimetière des Plynlings" : $"## 🪦 Les tombes de <@{owner}>") +
        $"\n-# Tri : {sort.Text}";

    public static string EmptyGraveyard(ulong owner) => owner == 0
        ? "Le cimetière est vide. Pour l'instant."
        : $"<@{owner}> n'a encore perdu aucun Plynling. Bravo… pour l'instant.";

    public static string GraveLine(Plynling p, DateTimeOffset now)
    {
        var lived = LevelCardUi.Duration((long)PlynlingLife.Age(p, now).TotalMinutes);
        return $"{GraveFirstLine(p, CosmeticSlots.Worn(p, CosmeticSlot.Grave))}\n" +
               $"*a vécu {lived}* · {p.Gender.Agree("mort", "morte")} <t:{p.DiedAt!.Value.ToUnixTimeSeconds()}:R>";
    }

    // A grave's first line, wrapped in its cadre. Also the cosmetics screen's cadre preview on a
    // living Plynling, which has no death date for GraveLine's second line.
    public static string GraveFirstLine(Plynling p, CosmeticInfo? frame)
    {
        var info = PlynlingCatalog.Info(p.Species);
        var (left, right) = frame is null ? ("", "") : ($"{frame.GraveLeft} ", $" {frame.GraveRight}");
        return $"{left}**{SafeName(p.Name)}** {p.Gender.Symbol()} · {info.Name} — à <@{p.OwnerId}>{right}";
    }
}

// A graveyard sort's French wording: the title's "Tri : …" text and the button label.
public readonly record struct GraveSortLabel(string Text, string Button);
