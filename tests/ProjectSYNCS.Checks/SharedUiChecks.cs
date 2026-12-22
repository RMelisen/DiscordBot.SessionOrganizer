using Discord;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Interactions.Autocomplete;
using ProjectSYNCS.Services;
using static Check;

// 83. What cards and commands share: a list's pages and their arrows, the ranking embed, Discord's limits
// on suggestions and on an embed's field, how a posted message is edited.
public static class SharedUiChecks
{
    public static void Run()
    {
        Pages();
        Rankings();
        Suggested();
        Cuts();
        Edits();
    }

    private static void Pages()
    {
        // The page asked for comes from a custom-id: any number lands on a page that exists.
        foreach (var (items, asked, page, pages) in new[] { (0, 0, 0, 1), (10, 3, 0, 1), (11, 1, 1, 2), (25, 99, 2, 3), (25, -4, 0, 3) })
            if (Paging.Of(items, 10, asked) != (page, pages)) Fail($"paging: {items} items, page {asked} asked: {Paging.Of(items, 10, asked)}");

        // Greyed out at the ends, and never two buttons with one id, a greyed one included.
        foreach (var (page, pages, first, last) in new[] { (0, 1, true, true), (0, 3, true, false), (1, 3, false, false), (2, 3, false, true) })
        {
            var arrows = new ActionRowBuilder().WithArrows(page, pages, n => $"x:{n}").Build().Components.OfType<ButtonComponent>().ToList();
            if (arrows.Count != 2 || arrows[0].CustomId != $"x:{page - 1}" || arrows[1].CustomId != $"x:{page + 1}"
                || arrows[0].IsDisabled != first || arrows[1].IsDisabled != last)
                Fail($"arrows: page {page} of {pages}: {string.Join(", ", arrows.Select(a => $"{a.CustomId} {(a.IsDisabled ? "off" : "on")}"))}");
        }
    }

    private static void Rankings()
    {
        // 45 people with the longest ids: the ranks go on from page to page.
        var ranking = new Ranking("Titre", Color.Teal, Enumerable.Range(1, 45).Select(i => $"<@{ulong.MaxValue}> — {i}").ToList(), "Personne.", "45 en tout");
        var (embed, buttons) = RankingModule.Build("x", ranking, StatsPeriod.Week, 9);
        if (embed.Description?.Split('\n') is not { Length: 5 } rows || !rows[0].StartsWith("**41.** ") || embed.Footer?.Text != "Page 3/3 — 45 en tout")
            Fail($"ranking: last page « {embed.Description} », footer « {embed.Footer?.Text} »");
        if (RankingModule.Build("x", ranking, StatsPeriod.Week, 0).Embed.Description?.Length is not (> 0 and <= EmbedBuilder.MaxDescriptionLength))
            Fail("ranking: a full page's description");
        var ids = buttons.Components.OfType<ActionRowComponent>().SelectMany(r => r.Components).OfType<ButtonComponent>().Select(b => b.CustomId).ToList();
        if (ids.Count != 5 || ids.Distinct().Count() != 5 || !ids.Contains("x:win:Month:0") || !ids.Contains("x:view:Week:1"))
            Fail($"ranking: buttons {string.Join(", ", ids)}");
        if (RankingModule.Build("x", ranking with { Rows = Array.Empty<string>() }, StatsPeriod.Week, 0).Embed.Description != "Personne.")
            Fail("ranking: the empty board");
    }

    private static void Suggested()
    {
        var shown = Suggestions.Of(Enumerable.Range(1, 30).Select(i => (new string('é', 80 + i), (object)$"v{i}"))).Suggestions;
        if (shown is not { Count: 25 } || shown.Any(s => s.Name.Length > 100) || shown.Last().Name[^1] != '…' || (string)shown.First().Value != "v1")
            Fail($"suggestions: {shown?.Count} shown, longest {shown?.Max(s => s.Name.Length)}");
        if (!Suggestions.Fits("", "Pizza") || !Suggestions.Fits("ZZ", "x", "Pizza") || Suggestions.Fits("pates", "Pizza")) Fail("suggestions: what fits the text typed");
    }

    private static void Cuts()
    {
        // Cut on a line, so no name or number is left in half; one long line is cut where it must be.
        var lines = string.Join("\n", Enumerable.Range(1, 40).Select(i => $"ligne {i:D2}"));
        var cut = FieldChunks.Cut(lines, 100);
        if (cut.Length > 100 || !cut.EndsWith("\n…") || cut.Split('\n')[..^1].Any(l => l.Length != 8)) Fail($"cut: « {cut} »");
        if (FieldChunks.Cut("court", 100) != "court") Fail("cut: a short text is changed");
        if (FieldChunks.Cut(new string('x', 300), 100) is not { Length: > 50 and <= 100 } one || !one.EndsWith('…')) Fail("cut: one long line");
    }

    private static void Edits()
    {
        var embed = new EmbedBuilder().WithTitle("x").Build();
        var button = new ComponentBuilder().WithButton("x", "x").Build();

        // Rewritten: what isn't given stays, the buttons go unless there are new ones, nobody is pinged.
        var text = new MessageProperties();
        text.Rewrite("texte");
        if (text.Content.GetValueOrDefault() != "texte" || text.Embed.IsSpecified || text.Components.GetValueOrDefault() is not { Components.Count: 0 }
            || text.AllowedMentions.GetValueOrDefault() != AllowedMentions.None)
            Fail("edit: a text alone");
        var card = new MessageProperties();
        card.Rewrite(embed: embed, buttons: button);
        if (card.Content.IsSpecified || card.Embed.GetValueOrDefault() != embed || card.Components.GetValueOrDefault() != button) Fail("edit: an embed and its buttons");

        // A V2 card refuses an edit without its flag, and holds no text and no embed.
        var v2 = new MessageProperties();
        v2.Show(button);
        if (v2.Flags.GetValueOrDefault() != MessageFlags.ComponentsV2 || v2.Content.GetValueOrDefault() != "" || v2.Embeds.GetValueOrDefault() is not { Length: 0 }
            || v2.Components.GetValueOrDefault() != button || v2.AllowedMentions.GetValueOrDefault() != AllowedMentions.None)
            Fail("edit: a V2 card");
    }
}
