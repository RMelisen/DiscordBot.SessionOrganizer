using Discord;
using ProjectSYNCS.Helpers;
using static ProjectSYNCS.Helpers.FrenchText;

namespace ProjectSYNCS.Commands;

// /report incidents: what went wrong, for Papa's digest and on demand. Names nobody.
public static partial class ReportCards
{
    public static Embed BuildIncidents(Compared<IncidentReportData> c, ReportWindow w)
    {
        var d = c.Current;
        var p = c.Previous;
        var pace = w.Pace(c.FirstDay);
        var embed = Start("🔧 Les incidents", w);
        if (c.FirstDay is null)
            return embed.WithDescription("Rien de compté pour l'instant (comptage depuis la 7.56.0).").WithFooter(Footer(w)).Build();

        embed.WithDescription(
            $"En échec : **{Number(d.Failed)}**{TextChart.Trend(d.Failed, p?.Failed, pace)}" +
            $" · trop lentes : **{Number(d.Late)}**{TextChart.Trend(d.Late, p?.Late, pace)}" +
            $" · erreurs au journal : **{Number(d.LogErrors)}**{TextChart.Trend(d.LogErrors, p?.LogErrors, pace)}" +
            PartialNote(w, c.FirstDay));

        embed.AddField("Commandes, boutons et formulaires", Cap(
            $"Commandes : **{Number(d.Slash)}** · boutons et menus : **{Number(d.Buttons)}** · formulaires : **{Number(d.Modals)}**" +
            Lines(d.TopFailed)));
        embed.AddField("Réponses trop lentes", Cap(
            $"Sans réponse après 3 s : **{Number(d.Late)}**" + Lines(d.TopLate)));
        embed.AddField("Le journal", Cap(
            $"Erreurs : **{Number(d.LogErrors)}** · avertissements : **{Number(d.LogWarnings)}**" + Lines(d.TopLogs)));
        embed.AddField("Base de données", $"Base occupée (SQLITE_BUSY) : **{Number(d.SqliteBusy)}**");

        var restarts = d.Restarts.Sum(r => r.Count);
        embed.AddField("Connexion et redémarrages",
            $"Connexions perdues : **{Number(d.Disconnects)}**{TextChart.Trend(d.Disconnects, p?.Disconnects, pace)}\n" +
            $"Redémarrages : **{Number(restarts)}**" +
            (restarts > 0 ? $" ({string.Join(", ", d.Restarts.Select(r => $"{StopLabel(r.Stop)} : {r.Count}"))})" : ""));

        return embed.WithFooter(Footer(w, "Le journal compte des lignes : une panne peut en écrire plusieurs. Comptage depuis la 7.56.0.")).Build();
    }

    private static string Lines(IReadOnlyList<IncidentLine> lines) =>
        string.Concat(lines.Select(l => $"\n`{l.Key}` ×{Number(l.Count)}"));

    // A restart under how the run before it stopped (StopKind's name, stored).
    private static string StopLabel(string stop) => stop switch
    {
        nameof(StopKind.Clean) => "propres",
        nameof(StopKind.PowerCut) => "coupures de courant",
        nameof(StopKind.Crash) => "plantages",
        _ => "inconnus",
    };
}
