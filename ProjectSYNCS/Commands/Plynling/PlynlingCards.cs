using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>A Plynling's card, and the server's list of them. The builders are static and Context-free, so a card's size is checkable without a gateway.</summary>
public static class PlynlingCards
{
    // The card with everything it shows besides the Plynling itself — its partner, its owner's pantry,
    // its traits, what events wait — loaded in one place, so a new input is added once, not at every
    // caller (the view command and each care button).
    public static async Task<MessageComponent> BuildCardAsync(PlynlingService plynlings, Plynling plynling, DateTimeOffset now,
        string? lastAction, string? lastActionImage = null) =>
        BuildCard(plynling, now, lastAction, lastActionImage,
            partnerName: (await plynlings.GetPartnerAsync(plynling))?.Name,
            pantry: await plynlings.GetPantryAsync(plynling),
            traits: await plynlings.GetTraitsAsync(plynling),
            pendingEvents: await plynlings.CountPendingEventsAsync(plynling, now),
            bathSoap: await plynlings.GetBathSoapAsync(plynling, now),
            title: await plynlings.GetLatestTitleAsync(plynling));

    // The bars and mood, the RPG's level and Énergie, then — Ping-Qilin's only — when SYNCS last cared for
    // her. One text, never a component each: the card is counted against Components V2's 40.
    private static string StatusText(Plynling plynling, DateTimeOffset now, IReadOnlyList<TraitInfo>? traits) =>
        string.Join("\n", new[]
        {
            PlynlingCardUi.Status(plynling, now),
            PlynlingRpg.CardLine(plynling, traits ?? Array.Empty<TraitInfo>(), now),
            PlynlingCardUi.MascotCareLine(plynling),
        }.OfType<string>());

    private const int ListPageSize = 10;

    /// <summary>
    /// One page of /plynling list: the living, oldest first (ties on id, so the order is
    /// stable across clicks). An embed rather than Components V2 — mentions in an embed never
    /// ping, and a list of names wants no avatars. Static and Context-free, like the card,
    /// so it is checkable without a gateway. A page past the end shows the last one.
    /// </summary>
    public static (Embed Embed, MessageComponent Buttons) BuildList(IReadOnlyList<Plynling> living, int page, DateTimeOffset now)
    {
        (page, var pages) = Paging.Of(living.Count, ListPageSize, page);
        var ordered = living
            .OrderByDescending(p => PlynlingLife.Age(p, now))
            .ThenBy(p => p.Id)
            .Skip(page * ListPageSize)
            .Take(ListPageSize)
            .Select(p =>
            {
                var info = PlynlingCatalog.Info(p.Species);
                var status = PlynlingLife.IsFrozen(p) ? " ❄️" : PlynlingLife.IsAsleep(now) ? " 💤" : "";
                var age = FrenchText.Duration((long)PlynlingLife.Age(p, now).TotalMinutes);
                return $"**{PlynlingCardUi.SafeName(p.Name)}** {p.Gender.Symbol()} · {info.Name} " +
                       $"({PlynlingCardUi.StageLabel(PlynlingLife.Stage(p, now), p.Gender)}) — <@{p.OwnerId}> · {age}{status}";
            })
            .ToList();

        var embed = new EmbedBuilder()
            .WithTitle("🌱 Les Plynlings du serveur")
            .WithColor(new Color(0x62AA58))
            .WithDescription(ordered.Count == 0
                ? "Aucun Plynling vivant pour l'instant. `/plynling adopt` pour commencer !"
                : string.Join("\n", ordered))
            .WithFooter($"Page {page + 1}/{pages} · {FrenchText.Count(living.Count, "Plynling", "Plynlings")}")
            .Build();
        // ◀ ▶ carry *different* verbs (lprev / lnext): with one shared verb, a disabled ◀ on the
        // first page and the ▶ of another page could produce the same id, which Discord rejects.
        var buttons = new ComponentBuilder()
            .WithButton("◀", $"plyn:lprev:{Math.Max(0, page - 1)}", ButtonStyle.Secondary, disabled: page == 0)
            .WithButton("▶", $"plyn:lnext:{Math.Min(pages - 1, page + 1)}", ButtonStyle.Secondary, disabled: page >= pages - 1)
            .Build();
        return (embed, buttons);
    }

    /// <summary>
    /// The top of a Plynling's card: its colour, a wide picture of it in its thème's place (or its grave
    /// there), and the heading under it. One that can't be drawn keeps the small linked picture beside the heading.
    /// Shared by the card and the cosmetics screen's try-on, which passes a changed
    /// <paramref name="outfit"/> — so the preview is the card itself, never a look-alike.
    /// No cosmetic costs a component: the thème is the colour and the place, the accessories and the aura are
    /// drawn, the title rides in the heading's text.
    /// </summary>
    public static ContainerBuilder CardHead(Plynling plynling, DateTimeOffset now, string? partnerName = null, string? title = null,
        Outfit? outfit = null)
    {
        var info = PlynlingCatalog.Info(plynling.Species);
        var worn = outfit ?? Outfit.Of(plynling);
        var heading = new TextDisplayBuilder(PlynlingCardUi.Heading(plynling, now, partnerName, title, worn));
        var container = new ContainerBuilder()
            .WithAccentColor(new Color(worn.Theme?.Accent ?? info.Accent));
        if (PlynlingArt.PlaceOf(plynling, now, worn) is { } place)
            return container
                .AddComponent(new MediaGalleryBuilder().AddItem(place, $"{info.Name} · {worn.Theme?.Name ?? "Clairière"}"))
                .AddComponent(heading);

        var picture = plynling.DiedAt is null
            ? PlynlingArt.SpriteOf(plynling, now, outfit: worn)
            : PlynlingArt.Memorial(plynling.Species, PlynlingCatalog.MemorialTier(plynling));
        return container
            .AddComponent(new SectionBuilder()
                .WithAccessory(new ThumbnailBuilder()
                    .WithMedia(new UnfurledMediaItemProperties(picture))
                    .WithDescription(info.Name))
                .AddComponent(heading));
    }

    /// <summary>
    /// The card: picture (the sprite for its mood, or its memorial once dead), heading,
    /// bars, an optional line in her voice, and — only while alive and not frozen — a
    /// "Caresser" and "Laver" buttons and a "Nourrir…" select.
    /// </summary>
    /// <remarks>
    /// Static and Context-free so its component budget is checkable without a gateway.
    /// Every control uses its own verb (<c>plyn:pet</c>, <c>plyn:bath</c> or <c>plyn:soap</c>, <c>plyn:heal</c>, <c>plyn:feed</c>, <c>plyn:traits</c>, <c>plyn:events</c>): duplicated
    /// custom ids are rejected outright by Discord, disabled components included.
    /// Nourrir is offered to everyone and refused in the handler for anyone but the
    /// owner — the real check is in code, as with every gate here.
    /// </remarks>
    public static MessageComponent BuildCard(
        Plynling plynling, DateTimeOffset now, string? lastAction, string? lastActionImage = null, string? partnerName = null,
        IReadOnlyDictionary<PlynlingFood, int>? pantry = null, IReadOnlyList<TraitInfo>? traits = null, int pendingEvents = 0,
        int bathSoap = 0, string? title = null)
    {
        var alive = plynling.DiedAt is null;
        var container = CardHead(plynling, now, partnerName, title);
        container
            .AddComponent(new SeparatorBuilder())
            .AddComponent(new TextDisplayBuilder(StatusText(plynling, now, traits)));
        // Its personality under the status: the title, the trait emojis, then its stress level and its
        // modifiers' icons (PlynlingPersonality) — one component, as before.
        var personality = PlynlingPersonality.CardLine(traits ?? Array.Empty<TraitInfo>(), plynling.Gender);
        var stateLine = alive ? PlynlingPersonality.StateLine(plynling, now) : null;
        var line = string.Join(" · ", new[] { personality, stateLine }.OfType<string>());
        if (line.Length > 0)
            container.AddComponent(new TextDisplayBuilder(line));
        if (!string.IsNullOrWhiteSpace(lastAction))
        {
            // After a meal the food's own sprite sits beside her line — the one place the
            // food art appears, since a select menu cannot carry images.
            container.AddComponent(lastActionImage is null
                ? new TextDisplayBuilder(lastAction)
                : new SectionBuilder()
                    .WithAccessory(new ThumbnailBuilder().WithMedia(new UnfurledMediaItemProperties(lastActionImage)))
                    .AddComponent(new TextDisplayBuilder(lastAction)));
        }

        var builder = new ComponentBuilderV2().AddComponent(container);
        if (alive && plynling.FrozenAt is null)
        {
            // No petting or washing a sleeping Plynling — the buttons go, feeding stays. Laver is
            // offered to everyone like the rest of the card and refused in the handler for anyone
            // but the owner.
            // « Soigner » joins them only while it is sick. While the free bath waits and the owner
            // holds soap (bathSoap), Laver becomes the soap button — its own verb, plyn:soap, and a
            // label that says it uses one, so a plain « Laver » never spends soap.
            if (!PlynlingLife.IsAsleep(now))
            {
                var row = new ActionRowBuilder()
                    .WithButton("Caresser", $"plyn:pet:{plynling.Id}", ButtonStyle.Primary);
                if (bathSoap > 0)
                    row.WithButton($"Laver · utilise 1 savon (×{bathSoap})", $"plyn:soap:{plynling.Id}", ButtonStyle.Secondary, new Emoji("🧼"));
                else
                    row.WithButton("Laver", $"plyn:bath:{plynling.Id}", ButtonStyle.Secondary);
                if (PlynlingLife.IsSick(plynling))
                    row.WithButton("Soigner", $"plyn:heal:{plynling.Id}", ButtonStyle.Success);
                builder.AddComponent(row);
            }

            var menu = new SelectMenuBuilder()
                .WithCustomId($"plyn:feed:{plynling.Id}")
                .WithPlaceholder("Nourrir…");
            foreach (var food in PlynlingCatalog.MenuFoods)
                menu.AddOption(PlynlingCardUi.FoodOptionLabel(food, pantry?.GetValueOrDefault(food.Food) ?? 0), food.Food.ToString(),
                    PlynlingCardUi.FoodOptionDescription(food),
                    // Its picture once the bot's emojis are up; no icon rather than 🍄 ×4 before that.
                    Emote.TryParse(ItemCatalog.ByKey(ItemCatalog.FoodKey(food.Food))!.Emoji, out var foodPicture) ? foodPicture : null);
            builder.AddComponent(new ActionRowBuilder().WithSelectMenu(menu));
        }
        // Its own row, the card's last: the care row is hidden at night and holds three buttons when
        // sick. Shown frozen too, for « Personnalité » (anyone). « Événement » only while one waits and
        // never frozen (pendingEvents is 0 then) — offered to everyone like « Laver », refused in the
        // handler for anyone but the owner.
        if (alive)
        {
            var personalityRow = new ActionRowBuilder()
                .WithButton("Personnalité", $"plyn:traits:{plynling.Id}", ButtonStyle.Secondary);
            if (pendingEvents > 0)
                personalityRow.WithButton($"Événement ({pendingEvents})", $"plyn:events:{plynling.Id}", ButtonStyle.Primary, new Emoji("✨"));
            builder.AddComponent(personalityRow);
        }
        return builder.Build();
    }
}
