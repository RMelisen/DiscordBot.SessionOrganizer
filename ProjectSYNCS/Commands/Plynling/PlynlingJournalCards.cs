using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /plynling journal — one Components V2 card: who it is, what it has done, its badges and its
// latest moments. Static and Context-free, so it is checkable without a gateway. Sent and
// redrawn with AllowedMentions.None: a moment may name someone (a friend who fed it).
public static class PlynlingJournalCards
{
    public const int MomentsPerPage = 6;

    /// <summary>
    /// The card's whole text, split out so it can be checked as a string. Moments come newest
    /// first; a page past the end shows the last one.
    /// </summary>
    public static string JournalText(Plynling p, IReadOnlyList<PlynlingBadge> badges,
        IReadOnlyList<PlynlingJournalEntry> moments, int page, DateTimeOffset now,
        IReadOnlyList<(PlynlingRelation Relation, Plynling Other)>? relations = null, BadgeFacts? facts = null)
    {
        var info = PlynlingCatalog.Info(p.Species);
        var name = PlynlingCardUi.SafeName(p.Name);
        var g = p.Gender;
        var age = FrenchText.Duration((long)PlynlingLife.Age(p, now).TotalMinutes);

        var header = $"## 📖 Journal de {name}\n" +
                     $"{g.Symbol()} {info.Name} · {PlynlingCardUi.StageLabel(PlynlingLife.Stage(p, now), g)} · " +
                     $"{g.Agree("âgé", "âgée")} de {age}" + (p.DiedAt is null ? "" : $" · 🪦 {g.Agree("mort", "morte")}") + "\n" +
                     $"🍄 {FrenchText.Count(p.Meals, "repas", "repas")} · 🤲 {FrenchText.Count(p.Pets, "caresse", "caresses")} · " +
                     $"🎲 {FrenchText.Count(p.Plays, "partie", "parties")} ({FrenchText.Count(p.PlaysWon, "gagnée", "gagnées")}) · " +
                     $"🏡 {FrenchText.Count(p.Visits, "visite", "visites")}" + RelationsLine(relations);

        var badgeText = BadgeText(p, badges, facts);

        (page, var pages) = Paging.Of(moments.Count, MomentsPerPage, page);
        var shown = moments.Skip(page * MomentsPerPage).Take(MomentsPerPage)
            .Select(m => $"<t:{m.At.ToUnixTimeSeconds()}:d> · {PlynlingJournalUi.Line(m.Kind, m.Detail, name, g)}")
            .ToList();
        var momentText = "**Moments**\n" + (shown.Count == 0 ? "*Rien encore.*" : string.Join("\n", shown)) +
                         $"\n-# Page {page + 1}/{pages}";

        return header + "\n\n" + badgeText + "\n\n" + momentText;
    }

    /// <summary>The card with all it shows loaded, for the command and its pages.</summary>
    public static async Task<MessageComponent> BuildJournalAsync(PlynlingService plynlings, Plynling plynling, int page, DateTimeOffset now)
    {
        var (badges, moments) = await plynlings.GetJournalAsync(plynling.Id);
        var relations = await plynlings.GetRelationsAsync(plynling.Id);
        // Progress toward the next tiers, for the living only: a grave's ladders are done.
        var facts = plynling.DiedAt is null ? await plynlings.BadgeFactsAsync(plynling, now) : null;
        return BuildJournal(plynling, badges, moments, page, now, relations, facts);
    }

    /// <summary>
    /// Its badges, in catalog order whatever order they were earned in: each palier it has reached once,
    /// at its highest tier, with its progress toward the next when the facts are known (« 34/50 »), then its
    /// moments. The count is of every stored badge, tiers one by one.
    /// </summary>
    public static string BadgeText(Plynling p, IReadOnlyList<PlynlingBadge> badges, BadgeFacts? facts)
    {
        var g = p.Gender;
        var earned = badges.Select(b => b.Key).ToHashSet();
        var count = PlynlingBadges.All.Count(b => earned.Contains(b.Key));
        var paliers = PlynlingBadges.Paliers
            .Select(x => (Palier: x, Reached: x.Reached(earned), Next: x.Next(earned)))
            .Where(x => x.Reached is not null)
            .Select(x => $"{x.Reached!.Icon} {x.Palier.Name(g)}"
                         + (facts is not null && x.Next is { } next ? $" {x.Palier.Value(p, facts)}/{next.Threshold}" : ""))
            .ToList();
        var moments = PlynlingBadges.Moments.Where(b => earned.Contains(b.Key)).Select(b => $"{b.Icon} {b.Name(g)}").ToList();
        var lines = new List<string> { $"**Badges** · {count}/{PlynlingBadges.All.Count}" };
        if (paliers.Count == 0 && moments.Count == 0) lines.Add("*Aucun badge pour l'instant.*");
        if (paliers.Count > 0) lines.Add(string.Join(" · ", paliers));
        if (moments.Count > 0) lines.Add(string.Join(" · ", moments));
        return string.Join("\n", lines);
    }

    public static MessageComponent BuildJournal(Plynling p, IReadOnlyList<PlynlingBadge> badges,
        IReadOnlyList<PlynlingJournalEntry> moments, int page, DateTimeOffset now,
        IReadOnlyList<(PlynlingRelation Relation, Plynling Other)>? relations = null, BadgeFacts? facts = null)
    {
        var info = PlynlingCatalog.Info(p.Species);
        (page, var pages) = Paging.Of(moments.Count, MomentsPerPage, page);
        var picture = p.DiedAt is null
            ? PlynlingArt.SpriteOf(p, now)
            : PlynlingArt.Memorial(p.Species, PlynlingCatalog.MemorialTier(p));

        return new ComponentBuilderV2()
            .AddComponent(new ContainerBuilder()
                .WithAccentColor(new Color(info.Accent))
                .AddComponent(new SectionBuilder()
                    .WithAccessory(new ThumbnailBuilder().WithMedia(new UnfurledMediaItemProperties(picture)).WithDescription(info.Name))
                    .AddComponent(new TextDisplayBuilder(JournalText(p, badges, moments, page, now, relations, facts)))))
            // One verb per button: with one, a disabled ◀ on page 0 and a ⏮ could share an id. ⏮ and ⏭
            // jump to the newest and the oldest page — a full journal runs to dozens of pages.
            .AddComponent(new ActionRowBuilder()
                .WithButton("⏮", $"plyn:jfirst:{p.Id}:0", ButtonStyle.Secondary, disabled: page == 0)
                .WithButton("◀", $"plyn:jprev:{p.Id}:{Math.Max(0, page - 1)}", ButtonStyle.Secondary, disabled: page == 0)
                .WithButton("▶", $"plyn:jnext:{p.Id}:{Math.Min(pages - 1, page + 1)}", ButtonStyle.Secondary, disabled: page >= pages - 1)
                .WithButton("⏭", $"plyn:jlast:{p.Id}:{pages - 1}", ButtonStyle.Secondary, disabled: page >= pages - 1))
            .Build();
    }

    // Under the stats: its living partner and its best friends, if any. A partner who died is
    // remembered in the moments, not shown as « en couple ».
    private static string RelationsLine(IReadOnlyList<(PlynlingRelation Relation, Plynling Other)>? relations)
    {
        if (relations is null || relations.Count == 0) return "";
        var parts = new List<string>();
        var partner = relations.FirstOrDefault(r => r.Relation.Bond == PlynlingBond.Lovers && r.Other.DiedAt is null);
        if (partner.Other is not null) parts.Add($"💞 En couple avec **{PlynlingCardUi.SafeName(partner.Other.Name)}**");
        var best = relations.Where(r => r.Relation.Bond == PlynlingBond.BestFriends && r.Other.DiedAt is null)
            .OrderByDescending(r => r.Relation.Affinity).Select(r => $"**{PlynlingCardUi.SafeName(r.Other.Name)}**").ToList();
        if (best.Count > 0) parts.Add($"💛 Meilleurs amis : {string.Join(", ", best)}");
        return parts.Count == 0 ? "" : "\n" + string.Join(" · ", parts);
    }

    public const int RelationsListed = 20;

    /// <summary>
    /// /plynling relations: the living ones it has met by default, the dead ones on the « 🪦 » tab,
    /// highest affinity first (a couple sliding toward +40 can sit below a best friend), then
    /// closest bond. An embed, so the owners' mentions never ping. At most
    /// <see cref="RelationsListed"/>, then how many more.
    /// </summary>
    public static (Embed Embed, MessageComponent Buttons) BuildRelations(Plynling p,
        IReadOnlyList<(PlynlingRelation Relation, Plynling Other)> relations, bool dead = false)
    {
        var name = PlynlingCardUi.SafeName(p.Name);
        var ordered = relations
            .Where(r => (r.Other.DiedAt is not null) == dead)
            .OrderByDescending(r => r.Relation.Affinity)
            .ThenBy(r => PlynlingBonds.Closeness(r.Relation.Bond))
            .ThenBy(r => r.Other.Id)
            .ToList();
        var lines = ordered.Take(RelationsListed).Select(r =>
            $"{PlynlingBonds.Emoji(r.Relation.Bond)} **{PlynlingCardUi.SafeName(r.Other.Name)}** {r.Other.Gender.Symbol()} " +
            $"(à <@{r.Other.OwnerId}>) — {PlynlingBonds.Role(r.Relation.Bond, r.Other.Gender)}").ToList();
        if (ordered.Count > RelationsListed) lines.Add($"*… et {ordered.Count - RelationsListed} autres*");

        var empty = relations.Count == 0
            ? $"**{name}** n'a encore rencontré personne. `/plynling visit` pour lui faire des amis !"
            : dead ? "*Aucune de ses relations n'est morte.*"
            : "*Aucune de ses relations n'est encore en vie.*";
        var embed = new EmbedBuilder()
            .WithTitle(dead ? $"🪦 Les relations disparues de {name}" : $"💞 Les relations de {name}")
            .WithColor(new Color(PlynlingCatalog.Info(p.Species).Accent))
            .WithDescription(lines.Count == 0 ? empty : string.Join("\n", lines))
            .Build();
        return (embed, RelationsTabs(p, relations, dead));
    }

    // The living and the dead, the shown tab blurple and disabled. None when it has never lost anyone: a
    // « 🪦 » tab that can only be empty is noise.
    private static MessageComponent RelationsTabs(Plynling p, IReadOnlyList<(PlynlingRelation Relation, Plynling Other)> relations, bool dead)
    {
        var lost = relations.Count(r => r.Other.DiedAt is not null);
        if (lost == 0 && !dead) return new ComponentBuilder().Build();
        return new ComponentBuilder()
            .WithButton($"Vivants ({relations.Count - lost})", $"plyn:rel:{p.Id}:alive",
                dead ? ButtonStyle.Secondary : ButtonStyle.Primary, disabled: !dead)
            .WithButton($"Disparus ({lost})", $"plyn:rel:{p.Id}:dead",
                dead ? ButtonStyle.Primary : ButtonStyle.Secondary, disabled: dead)
            .Build();
    }
}
