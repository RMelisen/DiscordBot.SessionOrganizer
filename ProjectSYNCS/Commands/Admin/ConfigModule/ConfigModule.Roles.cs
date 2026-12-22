using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// The roles: the moderator role, and the two she mirrors (Plynling, Grosse tête). Part of /config: the class comment and the shared helpers are in ConfigModule.cs.
public partial class ConfigModule
{
    [Group("moderator-role", "Le rôle autorisé à voter avec /shame")]
    public class ModeratorRoleModule : SyncsModuleBase
    {
        private readonly GuildConfigService _config;

        public ModeratorRoleModule(GuildConfigService config)
        {
            _config = config;
        }

        [SlashCommand("set", "Définir le rôle qui peut voter avec /shame")]
        public async Task SetAsync(
            [Summary("role", "Le rôle des modérateurs")] IRole role)
        {
            if (!await BeginAsync(Context)) return;

            await _config.SetModeratorRoleAsync(Context.Guild.Id, role.Id);

            await SayAsync(Context,
                $"<@&{role.Id}> peut maintenant voter avec `/shame`. "
                + "Le staff et la liste du code gardent leur accès, forcément ദ്ദി◝ ⩊ ◜.ᐟ");
        }

        [SlashCommand("clear", "Retirer le rôle modérateur configuré")]
        public async Task ClearAsync()
        {
            if (!await BeginAsync(Context)) return;

            await _config.SetModeratorRoleAsync(Context.Guild.Id, 0);

            await SayAsync(Context,
                "Plus de rôle modérateur configuré. Seuls le staff et les votants de la liste peuvent voter (ᵕ • ᴗ •)");
        }
    }

    /// <summary>One role she gives and takes herself. Each subgroup below only says which.</summary>
    public abstract class MirroredRoleModule(GuildConfigService config, RoleMirror mirror, ILogger logger) : SyncsModuleBase
    {
        protected GuildConfigService Config { get; } = config;

        private protected abstract ManagedRole Setup { get; }

        protected async Task MakeAsync(string? name)
        {
            if (!await BeginAsync(Context)) return;
            await CreateManagedRoleAsync(Context, mirror, logger, Setup, await Config.GetAsync(Context.Guild.Id), name);
        }

        protected async Task AdoptAsync(IRole role)
        {
            if (!await BeginAsync(Context)) return;
            await SetManagedRoleAsync(Context, mirror, Setup, role, conflict: LevelTierOwning(await Config.GetAsync(Context.Guild.Id), role.Id));
        }

        // Stops managing it, and touches nobody.
        protected async Task DropAsync(string done)
        {
            if (!await BeginAsync(Context)) return;
            await Setup.Store(0);
            await SayAsync(Context, done);
        }
    }

    /// <summary>The role of everyone with a living Plynling.</summary>
    internal static ManagedRole PlynlingRole(GuildConfigService config, PlynlingRoleService roles, ulong guildId) =>
        new(RoleKind.Plynling, "Plynling", PlynlingRoleService.DefaultName, RenameFreely, c => c.PlynlingRoleId,
            id => config.SetPlynlingRoleAsync(guildId, id), () => roles.LoadHoldersAsync(guildId));

    /// <summary>
    /// The role of last week's quiz champion. The first pass gives it to the one reigning now, silently: Monday
    /// announces as usual.
    /// </summary>
    internal static ManagedRole QuizRole(GuildConfigService config, QuizCrownService crown, ulong guildId) =>
        new(RoleKind.QuizCrown, "Grosse tête", QuizCrownService.DefaultName,
            "Chaque lundi à 10 h, je le donne à la meilleure tête du quiz de la semaine passée ദ്ദി◝ ⩊ ◜.ᐟ", c => c.QuizRoleId,
            id => config.SetQuizRoleAsync(guildId, id), () => crown.LoadHoldersAsync(guildId));

    [Group("plynling-role", "Le rôle de tous les maîtres d'un Plynling vivant")]
    public class PlynlingRoleModule(GuildConfigService config, PlynlingRoleService roles, RoleMirror mirror, ILogger<PlynlingRoleModule> logger)
        : MirroredRoleModule(config, mirror, logger)
    {
        private protected override ManagedRole Setup => PlynlingRole(Config, roles, Context.Guild.Id);

        [SlashCommand("create", "Créer le rôle des maîtres de Plynlings et le gérer")]
        public Task CreateAsync(
            [Summary("name", "Le nom du rôle (par défaut : Maîtres de Plynlings)")]
            [MaxLength(InputCaps.RoleName)] string? name = null) => MakeAsync(name);

        [SlashCommand("set", "Gérer un rôle existant comme rôle Plynling")]
        public Task SetAsync([Summary("role", "Le rôle à donner aux maîtres de Plynlings")] IRole role) => AdoptAsync(role);

        [SlashCommand("clear", "Ne plus gérer de rôle Plynling")]
        public Task ClearAsync() => DropAsync(
            "Je ne gère plus de rôle Plynling. Le rôle et ses membres restent tels quels : "
            + "supprime-le dans Discord si tu n'en veux plus (ᵕ • ᴗ •)");
    }

    [Group("quiz-role", "Le rôle de la grosse tête du quiz de la semaine")]
    public class QuizRoleModule(GuildConfigService config, QuizCrownService crown, RoleMirror mirror, ILogger<QuizRoleModule> logger)
        : MirroredRoleModule(config, mirror, logger)
    {
        private protected override ManagedRole Setup => QuizRole(Config, crown, Context.Guild.Id);

        [SlashCommand("create", "Créer le rôle de la grosse tête de la semaine et le gérer")]
        public Task CreateAsync(
            [Summary("name", "Le nom du rôle (par défaut : Grosse tête de la semaine)")]
            [MaxLength(InputCaps.RoleName)] string? name = null) => MakeAsync(name);

        [SlashCommand("set", "Gérer un rôle existant comme rôle de la grosse tête")]
        public Task SetAsync([Summary("role", "Le rôle à donner à la grosse tête de la semaine")] IRole role) => AdoptAsync(role);

        [SlashCommand("clear", "Ne plus gérer de rôle de la grosse tête")]
        public Task ClearAsync() => DropAsync(
            "Plus de grosse tête : je ne couronne plus personne. Le rôle et ses membres restent tels quels : "
            + "supprime-le dans Discord si tu n'en veux plus (ᵕ • ᴗ •)");
    }
}
