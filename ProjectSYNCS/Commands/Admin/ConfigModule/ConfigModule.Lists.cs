using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// The lists, additive to the code: channels without XP, /shame voters, idle channels. Part of /config: the class comment and the shared helpers are in ConfigModule.cs.
public partial class ConfigModule
{
    // One change to a list. What the code lists itself is refused both ways (`refusal`, null when it doesn't):
    // stored too, it would be a second source of truth that could be "removed" without changing anything; and it is
    // a floor no command lowers, said plainly so it doesn't read as the command failing.
    private static async Task ChangeListAsync(SocketInteractionContext context, string? refusal, Func<Task<bool>> change,
        string done, string nothing)
    {
        if (!await BeginAsync(context)) return;
        await SayAsync(context, refusal ?? (await change() ? done : nothing));
    }

    private static string AlreadyListed(string mention) => $"{mention} était déjà dans la liste (ᵕ • ᴗ •)";

    private static string NotListed(string mention) => $"{mention} n'était pas dans la liste (ᵕ • ᴗ •)";

    [Group("excluded-channels", "Les salons où rien ne compte (ni XP, ni mur de la honte)")]
    public class ExcludedChannelsModule(GuildConfigService config) : SyncsModuleBase
    {
        [SlashCommand("add", "Exclure un salon : plus d'XP, et il ne compte plus pour le mur")]
        public Task AddAsync([Summary("channel", "Le salon à exclure")] IGuildChannel channel) => ChangeListAsync(Context,
            XpTracker.HardcodedExcludedChannels.Contains(channel.Id)
                ? $"<#{channel.Id}> est déjà exclu par défaut, dans le code. Rien à faire {Emotes.Sparkle}" : null,
            () => config.AddExcludedChannelAsync(Context.Guild.Id, channel.Id),
            $"<#{channel.Id}> est maintenant exclu. Plus d'XP, et il ne compte plus pour le mur ദ്ദി◝ ⩊ ◜.ᐟ",
            AlreadyListed($"<#{channel.Id}>"));

        [SlashCommand("remove", "Réinclure un salon ajouté ici")]
        public Task RemoveAsync([Summary("channel", "Le salon à réinclure")] IGuildChannel channel) => ChangeListAsync(Context,
            XpTracker.HardcodedExcludedChannels.Contains(channel.Id)
                ? $"<#{channel.Id}> est exclu par défaut dans le code : je ne peux pas le réinclure d'ici {Emotes.Staring}" : null,
            () => config.RemoveExcludedChannelAsync(Context.Guild.Id, channel.Id),
            $"<#{channel.Id}> compte de nouveau. L'XP y est à nouveau gagnable {Emotes.Sparkle}",
            NotListed($"<#{channel.Id}>"));
    }

    [Group("shame-voters", "Les personnes autorisées à voter avec /shame")]
    public class ShameVotersModule(GuildConfigService config) : SyncsModuleBase
    {
        [SlashCommand("add", "Autoriser quelqu'un à voter avec /shame")]
        public Task AddAsync([Summary("user", "La personne à qui confier le vote")] IUser user) => ChangeListAsync(Context,
            user.IsBot ? "Un bot qui vote ? Le seul bot qui juge ici, c'est moi (ᵕ • ᴗ •)"
            : InCode(user) ? $"<@{user.Id}> vote déjà, c'est écrit dans mon code. Rien à faire {Emotes.Sparkle}" : null,
            () => config.AddShameVoterAsync(Context.Guild.Id, user.Id),
            $"<@{user.Id}> peut maintenant voter avec `/shame`. Je garde un œil sur ses votes, évidemment ദ്ദി◝ ⩊ ◜.ᐟ",
            AlreadyListed($"<@{user.Id}>"));

        [SlashCommand("remove", "Retirer le vote /shame à quelqu'un ajouté ici")]
        public Task RemoveAsync([Summary("user", "La personne à qui retirer le vote")] IUser user) => ChangeListAsync(Context,
            InCode(user) ? $"<@{user.Id}> vote par défaut, c'est dans mon code : je ne peux pas lui retirer ça d'ici {Emotes.Staring}" : null,
            () => config.RemoveShameVoterAsync(Context.Guild.Id, user.Id),
            $"<@{user.Id}> ne vote plus. Le staff et le rôle modérateur votent toujours, hein (ᵕ • ᴗ •)",
            NotListed($"<@{user.Id}>"));

        private bool InCode(IUser user) => ShameModule.HardcodedExtraVotersFor(Context.Guild.Id).Contains(user.Id);
    }

    [Group("idle-channels", "Les salons qui doivent tous se taire avant qu'elle parle dans le vide")]
    public class IdleChannelsModule(GuildConfigService config) : SyncsModuleBase
    {
        [SlashCommand("add", "Ajouter un salon : s'il parle, elle ne parle pas dans le vide")]
        public Task AddAsync(
            [Summary("channel", "Le salon à surveiller")]
            [ChannelTypes(ChannelType.Text, ChannelType.News, ChannelType.Forum)] IGuildChannel channel) => ChangeListAsync(Context,
            AmbientService.HardcodedIdleChannels.Contains(channel.Id)
                ? $"<#{channel.Id}> est déjà surveillé par défaut, dans le code. Rien à faire {Emotes.Sparkle}" : null,
            () => config.AddIdleChannelAsync(Context.Guild.Id, channel.Id),
            $"<#{channel.Id}> est surveillé. Tant qu'on y parle, je me tais ദ്ദി◝ ⩊ ◜.ᐟ",
            AlreadyListed($"<#{channel.Id}>"));

        [SlashCommand("remove", "Retirer un salon ajouté ici")]
        public Task RemoveAsync(
            [Summary("channel", "Le salon à ne plus surveiller")]
            [ChannelTypes(ChannelType.Text, ChannelType.News, ChannelType.Forum)] IGuildChannel channel) => ChangeListAsync(Context,
            AmbientService.HardcodedIdleChannels.Contains(channel.Id)
                ? $"<#{channel.Id}> est surveillé par défaut dans le code : je ne peux pas l'oublier d'ici {Emotes.Staring}" : null,
            () => config.RemoveIdleChannelAsync(Context.Guild.Id, channel.Id),
            $"<#{channel.Id}> n'est plus surveillé. Ce qui s'y dit ne m'empêchera plus de parler {Emotes.Sparkle}",
            NotListed($"<#{channel.Id}>"));
    }
}
