using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// The single channels: game, bots, level-up, main, quiz, confessions, free games. Part of /config: the class comment and the shared helpers are in ConfigModule.cs.
public partial class ConfigModule
{
    /// <summary>One channel she uses. Each subgroup below only says what it is and what she answers.</summary>
    public abstract class ChannelModule(GuildConfigService config, ChannelSlot slot) : SyncsModuleBase
    {
        // Refused where she can't post: every use would fail later, with nobody told.
        protected async Task PointAsync(IGuildChannel channel, string done)
        {
            if (!await BeginAsync(Context)) return;
            if (!CanSendIn(Context.Guild, channel))
            {
                await SayAsync(Context, CannotSend(channel));
                return;
            }
            await config.SetChannelAsync(Context.Guild.Id, slot, channel.Id);
            await SayAsync(Context, done);
        }

        protected async Task ForgetAsync(string done)
        {
            if (!await BeginAsync(Context)) return;
            await config.SetChannelAsync(Context.Guild.Id, slot, 0);
            await SayAsync(Context, done);
        }
    }

    [Group("game-channel", "Le salon où les Plynlings sont annoncés")]
    public class GameChannelModule(GuildConfigService config) : ChannelModule(config, ChannelSlot.Game)
    {
        [SlashCommand("set", "Choisir le salon des annonces Plynling (morts, retours, histoires)")]
        public Task SetAsync(
            [Summary("channel", "Le salon de jeu")]
            [ChannelTypes(ChannelType.Text, ChannelType.News)] IGuildChannel channel) => PointAsync(channel,
            $"Les Plynlings seront annoncés dans <#{channel.Id}>. Morts, retours, histoires : tout passe par là maintenant {Emotes.Sparkle}");

        [SlashCommand("clear", "Revenir au salon de jeu par défaut")]
        public Task ClearAsync() => ForgetAsync(
            Context.Guild.GetChannel(PlynlingAnnouncer.DefaultGameChannelId) is not null
                ? $"Retour au salon par défaut, <#{PlynlingAnnouncer.DefaultGameChannelId}> (ᵕ • ᴗ •)"
                : "Plus de salon de jeu ici : les Plynlings de ce serveur ne seront plus annoncés (ᵕ • ᴗ •)");
    }

    [Group("bots-channel", "Le salon où elle poste ce qui compte peu (Quokka, la nuit)")]
    public class BotsChannelModule(GuildConfigService config) : ChannelModule(config, ChannelSlot.Bots)
    {
        [SlashCommand("set", "Choisir le salon des bots : ses annonces sans importance : Quokka, la nuit")]
        public Task SetAsync(
            [Summary("channel", "Le salon des bots")]
            [ChannelTypes(ChannelType.Text, ChannelType.News)] IGuildChannel channel) => PointAsync(channel,
            $"Mes annonces sans importance iront dans <#{channel.Id}>. Quokka aussi, quand il passera {Emotes.Sparkle}");

        [SlashCommand("clear", "Revenir au salon des bots par défaut")]
        public Task ClearAsync() => ForgetAsync(
            Context.Guild.GetChannel(BotsChannel.DefaultId) is not null
                ? $"Retour au salon par défaut, <#{BotsChannel.DefaultId}> (ᵕ • ᴗ •)"
                : "Plus de salon des bots ici : ses annonces passeront par le salon de jeu (ᵕ • ᴗ •)");
    }

    [Group("levelup-channel", "Le salon des cartes de passage de niveau")]
    public class LevelUpChannelModule(GuildConfigService config) : ChannelModule(config, ChannelSlot.LevelUp)
    {
        [SlashCommand("set", "Choisir le salon où tombent les cartes de niveau")]
        public Task SetAsync(
            [Summary("channel", "Le salon des niveaux")]
            [ChannelTypes(ChannelType.Text, ChannelType.News)] IGuildChannel channel) => PointAsync(channel,
            $"Les cartes de niveau iront dans <#{channel.Id}> {Emotes.Sparkle}");

        [SlashCommand("clear", "Revenir au salon des bots pour les cartes de niveau")]
        public Task ClearAsync() => ForgetAsync(
            "Les cartes de niveau retournent dans le salon des bots (ᵕ • ᴗ •)");
    }

    [Group("main-channel", "Le salon où elle dit bonjour et vit la nuit")]
    public class MainChannelModule(GuildConfigService config) : ChannelModule(config, ChannelSlot.Main)
    {
        [SlashCommand("set", "Choisir son salon principal : bonjour du matin, ligne de 3 h, réveil")]
        public Task SetAsync(
            [Summary("channel", "Le salon principal")]
            [ChannelTypes(ChannelType.Text, ChannelType.News)] IGuildChannel channel) => PointAsync(channel,
            $"J'emménage dans <#{channel.Id}>. Bonjour du matin, nuits blanches, tout se passera là-bas ദ്ദി◝ ⩊ ◜.ᐟ");

        [SlashCommand("clear", "Revenir au salon principal par défaut (ou n'en avoir aucun)")]
        public Task ClearAsync() => ForgetAsync(HomeGuild.Is(Context.Guild.Id)
            ? $"Je rentre à la maison, dans <#{MorningGreetingService.DefaultChannelId}> {Emotes.Sparkle}"
            : "Plus de salon principal ici : pas de bonjour du matin, pas de vie ambiante, pas de sondage du week-end (ᵕ • ᴗ •)");
    }

    [Group("quiz-channel", "Le salon où elle pose ses questions de quiz")]
    public class QuizChannelModule(GuildConfigService config) : ChannelModule(config, ChannelSlot.Quiz)
    {
        [SlashCommand("set", "Choisir le salon du quiz (jusqu'à quatre questions par jour)")]
        public Task SetAsync(
            [Summary("channel", "Le salon du quiz")]
            [ChannelTypes(ChannelType.Text, ChannelType.News)] IGuildChannel channel) => PointAsync(channel,
            $"Le quiz se passera dans <#{channel.Id}>. Jusqu'à quatre questions par jour, quand il y a du monde sur le serveur. Révisez ദ്ദി◝ ⩊ ◜.ᐟ");

        [SlashCommand("clear", "Arrêter le quiz sur ce serveur")]
        public Task ClearAsync() => ForgetAsync(
            "Plus de quiz ici. Une question déjà posée ira quand même jusqu'au bout. Je garde mes cailloux (ᵕ • ᴗ •)");
    }

    [Group("confess-channel", "Le salon où tombent les confessions anonymes (/confess)")]
    public class ConfessChannelModule(GuildConfigService config) : ChannelModule(config, ChannelSlot.Confess)
    {
        [SlashCommand("set", "Choisir le salon des confessions et ouvrir /confess")]
        public Task SetAsync(
            [Summary("channel", "Le salon des confessions")]
            [ChannelTypes(ChannelType.Text, ChannelType.News)] IGuildChannel channel) => PointAsync(channel,
            $"Les confessions tomberont dans <#{channel.Id}>. Anonymes. Enfin, pour vous (¬_¬)");

        [SlashCommand("clear", "Fermer /confess sur ce serveur")]
        public Task ClearAsync() => ForgetAsync(
            "Plus de confessions ici. Les anciennes restent où elles sont, et leurs secrets avec.");
    }

    [Group("freegames-channel", "Le salon où elle annonce les jeux Steam gratuits à garder")]
    public class FreeGamesChannelModule(GuildConfigService config) : ChannelModule(config, ChannelSlot.FreeGames)
    {
        [SlashCommand("set", "Choisir le salon des jeux Steam gratuits")]
        public Task SetAsync(
            [Summary("channel", "Le salon des jeux gratuits")]
            [ChannelTypes(ChannelType.Text, ChannelType.News)] IGuildChannel channel) => PointAsync(channel,
            $"Dès qu'un jeu Steam devient gratuit à garder, je le poste dans <#{channel.Id}>. De rien d'avance {Emotes.Sparkle}");

        [SlashCommand("clear", "Ne plus annoncer les jeux Steam gratuits ici")]
        public Task ClearAsync() => ForgetAsync(
            "D'accord. Je garderai les bons plans pour moi. Tant pis pour vous (¬_¬)");
    }
}
