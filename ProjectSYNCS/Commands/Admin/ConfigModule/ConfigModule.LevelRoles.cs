using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// The level roles: one mirrored role per level tier, one tier held at a time (Helpers/Xp/LevelRoles).
// Same create / set / clear as the Plynling and quiz roles, through the shared CreateManagedRoleAsync /
// SetManagedRoleAsync, with the tier's level as an option. Every change also starts a whole-guild pass:
// a tier added or removed moves the band of the tier below it. Unlike the other managed roles, a role a
// tier stops using (clear, or set replacing it) comes off everyone (ReleaseNote). Part of /config: the class comment and
// the shared helpers are in ConfigModule.cs.
public partial class ConfigModule
{
    [Group("level-roles", "Les rôles donnés selon le niveau")]
    public class LevelRolesModule : SyncsModuleBase
    {
        // After the tier's own first pass (FirstPassDelay), so the pass gate runs them in that order.
        private static readonly TimeSpan NeighbourPassDelay = TimeSpan.FromSeconds(5);

        private readonly GuildConfigService _config;
        private readonly LevelRoleService _roles;
        private readonly RoleMirror _mirror;
        private readonly ILogger<LevelRolesModule> _logger;

        public LevelRolesModule(GuildConfigService config, LevelRoleService roles, RoleMirror mirror,
            ILogger<LevelRolesModule> logger)
        {
            _config = config;
            _roles = roles;
            _mirror = mirror;
            _logger = logger;
        }

        private ManagedRole Setup(int level) => new(RoleKind.LevelTier(level), $"du niveau {level}", $"Niveau {level}",
            id => _config.SetLevelRoleAsync(Context.Guild.Id, level, id),
            () => _roles.LoadHoldersAsync(Context.Guild.Id, level));

        [SlashCommand("create", "Créer le rôle d'un palier de niveau et le gérer")]
        public async Task CreateAsync(
            [Summary("level", "À partir de quel niveau on l'obtient")]
            [MinValue(1)] [MaxValue(LevelRoles.MaxLevel)] int level,
            [Summary("name", "Le nom du rôle (par défaut : Niveau N)")]
            [MaxLength(InputCaps.RoleName)] string? name = null)
        {
            if (!await BeginAsync(Context)) return;

            var config = await _config.GetAsync(Context.Guild.Id);
            // A fresh role conflicts with nothing but the tier cap.
            if (LevelRoles.CapRefusal(config.LevelRoles, level) is { } refusal)
            {
                await SayAsync(Context, refusal);
                return;
            }

            ulong current = config.LevelRoles.FirstOrDefault(t => t.Level == level).RoleId;
            await CreateManagedRoleAsync(Context, _mirror, _logger, Setup(level), current, name,
                Band(config, level)
                + " Renomme-le ou change sa couleur comme tu veux : moi, je ne fais que le donner et le retirer ദ്ദി◝ ⩊ ◜.ᐟ");
            _roles.StartGuildSync(Context.Guild, NeighbourPassDelay);
        }

        [SlashCommand("set", "Gérer un rôle existant comme rôle d'un palier de niveau")]
        public async Task SetAsync(
            [Summary("level", "À partir de quel niveau on l'obtient")]
            [MinValue(1)] [MaxValue(LevelRoles.MaxLevel)] int level,
            [Summary("role", "Le rôle à donner à partir de ce niveau")] IRole role)
        {
            if (!await BeginAsync(Context)) return;

            var config = await _config.GetAsync(Context.Guild.Id);
            if (LevelRoles.Conflict(config.LevelRoles, level, role.Id,
                    config.PlynlingRoleId, config.QuizRoleId, config.ModeratorRoleId) is { } refusal)
            {
                await SayAsync(Context, refusal);
                return;
            }

            ulong previous = config.LevelRoles.FirstOrDefault(t => t.Level == level).RoleId;
            if (previous == role.Id) previous = 0;
            string replaced = previous != 0 ? ReleaseNote(Context.Guild, level, previous) : "";
            await SetManagedRoleAsync(Context, _mirror, Setup(level), role,
                $"est maintenant le rôle du niveau {level}. {Band(config, level)}{replaced}");
            StartResync(level, previous);
        }

        [SlashCommand("list", "Voir les paliers de niveau et leurs rôles")]
        public async Task ListAsync()
        {
            if (!await BeginAsync(Context)) return;

            var config = await _config.GetAsync(Context.Guild.Id);
            await SayAsync(Context, ConfigCards.LevelRolesList(config.LevelRoles, LevelRoleProblems(Context.Guild, config)));
        }

        [SlashCommand("clear", "Ne plus gérer le rôle d'un palier de niveau")]
        public async Task ClearAsync(
            [Summary("level", "Le palier à retirer")]
            [MinValue(1)] [MaxValue(LevelRoles.MaxLevel)] int level)
        {
            if (!await BeginAsync(Context)) return;

            var config = await _config.GetAsync(Context.Guild.Id);
            ulong roleId = config.LevelRoles.FirstOrDefault(t => t.Level == level).RoleId;
            if (roleId == 0 || !await _config.RemoveLevelRoleAsync(Context.Guild.Id, level))
            {
                await SayAsync(Context, $"Il n'y a pas de palier au niveau {level}. `/config level-roles list` les montre tous (ᵕ • ᴗ •)");
                return;
            }

            // The tiers without this one: its members fall back into the band below.
            var rest = config.LevelRoles.Where(t => t.Level != level).ToList();
            string fallBack = LevelRoles.Below(rest, level) is { } below
                ? $" Ceux qui l'avaient retrouvent <@&{below.RoleId}> (niveau {below.Level})."
                : "";
            await SayAsync(Context, $"Plus de palier au niveau {level}.{ReleaseNote(Context.Guild, level, roleId)}{fallBack} (ᵕ • ᴗ •)");
            StartResync(level, roleId);
        }

        // A role a tier stops using comes off everyone, or it would sit beside the tier they now
        // belong to and break « one at a time ». This says so, or why she can't.
        private static string ReleaseNote(SocketGuild guild, int level, ulong roleId)
        {
            var role = guild.GetRole(roleId);
            if (role is null) return "";   // deleted in Discord: nobody holds it any more
            if (RoleMirror.Problem(guild, role, adopting: false, RoleKind.LevelTier(level)) is { } problem)
                return $" Je ne peux pas retirer <@&{roleId}> moi-même : {problem}";
            string who = role.Members.Count() switch
            {
                0 => $"Personne n'a <@&{roleId}>",
                1 => $"Je retire <@&{roleId}> à la personne qui l'a",
                int n => $"Je retire <@&{roleId}> aux {n} membres qui l'ont",
            };
            return $" {who} : le rôle lui-même reste dans Discord, supprime-le si tu n'en veux plus.";
        }

        // After the reply: the dropped role off everyone first, then the whole guild, whose bands moved.
        // One background task, so the order holds.
        private void StartResync(int level, ulong released)
        {
            var guild = Context.Guild;
            _mirror.StartMirror(NeighbourPassDelay, async () =>
            {
                if (released != 0)
                    await _mirror.ReleaseAsync(guild, RoleKind.LevelTier(level), released, "Palier de niveau retiré");
                await _roles.SyncGuildAsync(guild);
            });
        }

        // « Je le donne du niveau 10 au niveau 19 : au 20, il cède la place. En l'obtenant, on perd
        // @Niveau 5. » — the band a tier at this level covers, among the other tiers.
        private static string Band(GuildConfig config, int level)
        {
            var others = config.LevelRoles.Where(t => t.Level != level).ToList();
            var next = others.Where(t => t.Level > level).Select(t => (int?)t.Level).Min();
            string band = next is { } n
                ? $"Je le donne du niveau {level} au niveau {n - 1} : au {n}, il cède la place au palier suivant."
                : $"Je le donne à partir du niveau {level}.";
            return LevelRoles.Below(others, level) is { } below
                ? band + $" En l'obtenant, on perd <@&{below.RoleId}>."
                : band;
        }
    }
}
