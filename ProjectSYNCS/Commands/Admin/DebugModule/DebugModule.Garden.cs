using System.Text;
using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /debug garden: the owner's tools to test le potager without waiting days — the raw numbers behind
// a garden card, ripening, a garden level, forgetting today's helps, a fresh start. Owner only, on
// a server, ephemeral. None of it is a player action: no garden XP from a ripened crop until it is
// harvested, no metrics, no badge (GardenService, "The owner's test tools").
public partial class DebugModule
{
    [Group("garden", "Le potager : outils de test (mûrir, niveau, coups de main, remise à zéro)")]
    public class GardenToolsModule : SyncsModuleBase
    {
        private readonly GardenService _garden;

        public GardenToolsModule(GardenService garden)
        {
            _garden = garden;
        }

        [SlashCommand("show", "Les chiffres bruts d'un potager : XP, parcelles, dates, coups de main")]
        public async Task ShowAsync([Summary("user", "Le potager de qui (par défaut : le tien)")] IUser? user = null)
        {
            if (!await GateAsync()) return;
            await DeferAsync(ephemeral: true);
            var target = user ?? Context.User;
            var now = DateTimeOffset.UtcNow;
            var view = await _garden.PeekAsync(Context.Guild!.Id, target.Id, now);
            var given = await _garden.HelpsGivenOnAsync(Context.Guild!.Id, target.Id, now);
            await FollowupAsync(Describe(view, BotResponses.DisplayNameFor(target), given, now), ephemeral: true, allowedMentions: AllowedMentions.None);
        }

        [SlashCommand("ripen", "Rendre mûres tout de suite toutes les cultures en terre d'un potager")]
        public async Task RipenAsync([Summary("user", "Le potager de qui (par défaut : le tien)")] IUser? user = null)
        {
            if (!await GateAsync()) return;
            await DeferAsync(ephemeral: true);
            var n = await _garden.DebugRipenAsync(Context.Guild!.Id, (user ?? Context.User).Id, DateTimeOffset.UtcNow);
            await FollowupAsync(n == 0 ? "🔧 Rien ne poussait : rien à faire mûrir." : $"🔧 {n} culture(s) mûre(s). Rouvre la carte (ou clique « Tout récolter ») pour récolter.",
                ephemeral: true);
        }

        [SlashCommand("level", "Mettre un potager au début d'un niveau (son XP est remplacée)")]
        public async Task LevelAsync(
            [Summary("level", "Le niveau voulu")][MinValue(1), MaxValue(GardenRules.MaxLevel)] int level,
            [Summary("user", "Le potager de qui (par défaut : le tien)")] IUser? user = null)
        {
            if (!await GateAsync()) return;
            await DeferAsync(ephemeral: true);
            var before = await _garden.DebugSetLevelAsync(Context.Guild!.Id, (user ?? Context.User).Id, level);
            await FollowupAsync($"🔧 Niveau {GardenRules.LevelFor(before)} ({before} XP) → niveau {level} ({GardenRules.XpFor(level)} XP).", ephemeral: true);
        }

        [SlashCommand("helps", "Oublier les coups de main donnés aujourd'hui (pour retester la règle du jour et le plafond d'XP)")]
        public async Task HelpsAsync([Summary("user", "Qui a aidé (par défaut : toi)")] IUser? user = null)
        {
            if (!await GateAsync()) return;
            await DeferAsync(ephemeral: true);
            var n = await _garden.DebugForgetHelpsTodayAsync(Context.Guild!.Id, (user ?? Context.User).Id, DateTimeOffset.UtcNow);
            await FollowupAsync($"🔧 {n} coup(s) de main d'aujourd'hui oublié(s). Les cultures gardent leur temps gagné et leur compteur (3 au plus).",
                ephemeral: true);
        }

        [SlashCommand("reset", "Effacer un potager (profil, parcelles, coups de main reçus) pour repartir de zéro")]
        public async Task ResetAsync(
            [Summary("confirm", "Oui, effacer ce potager")] bool confirm,
            [Summary("user", "Le potager de qui (par défaut : le tien)")] IUser? user = null)
        {
            if (!await GateAsync()) return;
            if (!confirm)
            {
                await RespondAsync("🔧 Rien d'effacé : mets `confirm` à True.", ephemeral: true);
                return;
            }
            await DeferAsync(ephemeral: true);
            var n = await _garden.DebugResetAsync(Context.Guild!.Id, (user ?? Context.User).Id);
            await FollowupAsync($"🔧 Potager effacé ({n} parcelle(s)). Récoltes en inventaire, cailloux et badge restent. Le prochain `/garden view` le recommence.",
                ephemeral: true);
        }

        private async Task<bool> GateAsync()
        {
            if (Context.User.Id != AvailabilityService.OwnerId)
            {
                await RespondAsync("Seul Rodhengard peut utiliser cette commande.", ephemeral: true);
                return false;
            }
            if (Context.Guild is null)
            {
                await RespondAsync("Sur un serveur, pas en message privé.", ephemeral: true);
                return false;
            }
            return true;
        }

        // The raw garden, under Discord's 2000: the profile, then one line per plot (a long garden is cut).
        public static string Describe(GardenView? view, string ownerName, int helpsGivenToday, DateTimeOffset now)
        {
            var cap = $"aujourd'hui {helpsGivenToday} coup(s) de main donné(s), {Math.Min(helpsGivenToday, GardenRules.HelpXpPerDay)}/{GardenRules.HelpXpPerDay} avec XP";
            if (view is null) return $"🔧 {GardenText.Safe(ownerName)} n'a pas de potager. {Upper(cap)}.";

            var p = view.Profile;
            var level = GardenRules.LevelFor(p.Xp);
            var next = level < GardenRules.MaxLevel ? $", niveau {level + 1} à {GardenRules.XpFor(level + 1)}" : ", niveau max";
            var sb = new StringBuilder()
                .AppendLine($"🔧 **Potager de {GardenText.Safe(ownerName)}** · niveau {level} ({p.Xp} XP{next})")
                .AppendLine($"{p.Harvests} récolte(s) · {p.HelpsGiven} coup(s) de main donné(s) en tout · {cap}");
            var shown = 0;
            foreach (var plot in view.Plots)
            {
                var line = PlotLine(plot, view, now);
                if (sb.Length + line.Length > 1900)
                {
                    sb.Append($"… et {view.Plots.Count - shown} parcelle(s) de plus.");
                    break;
                }
                sb.AppendLine(line);
                shown++;
            }
            return sb.ToString().TrimEnd();
        }

        private static string PlotLine(Models.GardenPlot plot, GardenView view, DateTimeOffset now)
        {
            var type = GardenCatalog.Type(plot.TypeKey);
            var head = $"`#{plot.Id}` {(type is null ? plot.TypeKey : GardenText.PlotName(type, plot.Slot))} · taille {plot.Size} · semis {plot.Sowing}";
            if (plot.CropKey is null) return head + " · libre";
            var crop = GardenCatalog.Product(plot.CropKey) is { } p ? GardenText.Amount(p, plot.Units) : $"{plot.CropKey} ×{plot.Units}";
            var sown = plot.SownAt is { } s ? $"<t:{s.ToUnixTimeSeconds()}:R>" : "?";
            var ready = plot.ReadyAt is { } r ? $"<t:{r.ToUnixTimeSeconds()}:R>{(GardenRules.IsReady(r, now) ? " (mûr)" : "")}" : "?";
            var helpers = view.HelpersByPlot.TryGetValue(plot.Id, out var h) && h.Count > 0 ? " " + string.Join(" ", h.Select(id => $"<@{id}>")) : "";
            return $"{head} · {crop} · semé {sown} · prêt {ready} · aides {plot.Helps}/{GardenRules.MaxHelps}{helpers}";
        }

        private static string Upper(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    }
}
