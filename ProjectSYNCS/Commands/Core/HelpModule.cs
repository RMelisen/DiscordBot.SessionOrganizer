using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Commands;

// The in-Discord usage guide. Hand-maintained: a new user-facing command means editing
// this, README.md and the online guide (guide/), none of which is generated. Owner-only commands are
// deliberately absent; staff ones are listed, since staff still have to discover them.
//
// **Discord's embed caps are the reason this is one static builder rather than inline
// in the handler.** An embed field value may be 1024 characters and the whole embed
// 6000, counting the title, description, every field name and value, and the footer.
// Exceeding either throws inside EmbedBuilder.Build() — at *send* time, so the command
// simply fails with nothing in the logs pointing at the length. That is exactly what
// happened: the "Autres" field grew past 1024 and the embed past 6000 as commands were
// added, and /help was dead for several releases before anyone noticed. Splitting it
// out makes it constructible without a gateway, which is what lets the scratch harness
// assert both caps.
//
// So: keep every field short, and split a section rather than letting one grow. The guide
// is three pages, swapped in place by the buttons (HelpComponentHandler): the 6000 counts
// every embed of a message, so a second embed would not have bought any room — another
// page does. The command list is the first page, cailloux and items the second, the
// how-tos the third.
public class HelpModule : SyncsModuleBase
{
    [SlashCommand("help", "Comment utiliser le bot d'organisation de sessions")]
    public Task HelpAsync() => RespondAsync(embed: BuildEmbed(CommandsPage), components: BuildButtons(CommandsPage), ephemeral: true);

    public const int CommandsPage = 0;
    public const int GuidePage = 1;
    public const int EconomyPage = 2;
    public static readonly int[] Pages = { CommandsPage, EconomyPage, GuidePage };

    /// <summary>
    /// One page of the guide. Static and Context-free so each page's size can be checked
    /// without a gateway connection — see the note above for why that matters.
    /// </summary>
    public static Embed BuildEmbed(int page) => page switch
    {
        GuidePage => BuildGuide(),
        EconomyPage => BuildEconomy(),
        _ => BuildCommands(),
    };

    // The full user guide: guide/ built by .github/workflows/guide.yml onto GitHub Pages.
    // It has room for what these capped embeds can't explain.
    public const string GuideUrl = "https://rmelisen.github.io/DiscordBot.SessionOrganizer/";

    // One page of the guide, for the subsystem help cards (/plynling, /minecraft, /report help). The
    // path is the page's URL under the site ("plynlings/", "staff/#report"): renaming a page breaks it.
    public static string GuideUrlFor(string path) => GuideUrl + path;

    // The « 📖 Guide complet » link button every help card carries, pointing at its own page.
    // A link button has a url instead of a custom-id, so it never collides with a card's own buttons.
    public static ButtonBuilder GuideButton(string path) =>
        ButtonBuilder.CreateLinkButton("Guide complet", GuideUrlFor(path), new Emoji("📖"));

    // Read by HelpComponentHandler: each button carries its own page, so no two share an id.
    // The guide is a link button, which carries a url instead of a custom-id.
    public static MessageComponent BuildButtons(int page) =>
        new ComponentBuilder()
            .WithButton("Commandes", $"help:page:{CommandsPage}", ButtonStyle.Secondary, disabled: page == CommandsPage)
            .WithButton("Cailloux & objets", $"help:page:{EconomyPage}", ButtonStyle.Secondary, disabled: page == EconomyPage)
            .WithButton("Mode d'emploi", $"help:page:{GuidePage}", ButtonStyle.Secondary, disabled: page == GuidePage)
            .WithButton(GuideButton(""))
            .Build();

    // Every command, in one list.
    private static Embed BuildCommands() =>
        new EmbedBuilder()
            .WithTitle("Project S.Y.N.C.S. — Aide : commandes")
            .WithDescription(
                "Organise des sessions de jeu, des activités ou des soirées film, " +
                "et laisse les autres s'inscrire en un clic.")
            .WithColor(Color.Blue)
            .AddField("Commandes — Sessions",
                "**`/schedule create`** — Planifie une session : en une ligne (`title` + `when`) ou pas à pas. " +
                "`weekly` la répète chaque semaine.\n" +
                "**`/schedule list`** — Les sessions actives. Tu peux en republier une ici.\n" +
                "**`/schedule edit <id>`** — Modifie une session que tu as organisée.\n" +
                "**`/schedule cancel <id>`** — Annule une session que tu as organisée.")
            .AddField("Commandes — Soirées & outils",
                "**`/tonight`** — « Qui est chaud ce soir ? » Assez de chauds, et ça devient une session.\n" +
                "**`/teams`** — Répartit ton salon vocal en équipes, au hasard ou équilibrées.\n" +
                "**`/remindme`** — Je te rappelle un truc en DM (`10m`, `dans 2h`, `demain 9h`…). " +
                "**`/reminders`** pour les voir ou les annuler.\n" +
                "**`/rate`** — Je note n'importe quoi sur 10. Et je ne change jamais d'avis.\n" +
                "**`/ship`** — Deux noms, un pourcentage. Je calcule si ça va ensemble. `@random` tire quelqu'un au sort.\n" +
                "**`/blame`** — C'est la faute de qui ? Je tranche, parmi les gens en vocal.\n" +
                "**`/wouldyourather`** — Tu préfères… ? Deux boutons, résultats dans 10 minutes.\n" +
                "**`/confess`** — Une confession anonyme, que je poste numérotée. Personne ne saura que c'est toi.")
            .AddField("Commandes — Arcade",
                "**`/arcade duel`** · **`heist`** — Pierre-feuille-ciseaux contre quelqu'un ; un casse chez Quokka en équipe.\n" +
                "**`/arcade race`** — Une course de Plynlings, avec des paris.\n" +
                "**`/arcade crash`** · **`bomb`** · **`blackjack`** — La fusée, la patate chaude, et une main contre moi.\n" +
                "**`/arcade quote`** — Qui a dit ça ? Un vieux message du serveur, à attribuer.\n" +
                "**`/arcade temperature`** · **`guess`** — Devine la température de mon processeur, ou mon nombre en 6 essais.\n" +
                "**`/arcade puissance4`** · **`morpion`** — Contre quelqu'un, ou contre moi.\n" +
                "**`/arcade lottery`** — La loterie : 20 cailloux le ticket, tirage dimanche à 21 h. Le gagnant prend 75 %.\n" +
                "Et parfois, Quokka passe dans le salon des bots : frappe-le pour des cailloux.")
            .AddField("Commandes — Sondages & votes",
                "**`/when create`** — Propose des créneaux (`slots` : « ven 21h, sam 21h »), chacun vote pour ses disponibilités.\n" +
                "**`/vote create`** — Pareil, mais avec des options en texte (jeux, films…).\n" +
                "En option : la durée, **un seul choix**, **anonyme**.\n" +
                "**`/when list`** · **`/vote list`** — Les sondages et votes actifs.\n" +
                "**`/when delete <id>`** · **`/vote delete <id>`** — Supprime le tien.")
            .AddField("Commandes — Tirages au sort",
                "**`/giveaway create`** — **Réservé au staff.** Lance un tirage : le **lot**, une **durée** (10 min à 7 jours), " +
                "et en option une **description** et un **nombre de gagnants** (1 par défaut, 10 max).\n" +
                "**`/giveaway list`** · **`/giveaway delete <id>`** — Les tirages en cours, et supprimer le tien.\n" +
                "**🎉 Participer** t'inscrit, **✖️ Ne plus participer** te retire. " +
                "À la fin, je tire au sort et j'annonce toute seule.")
            .AddField("Commandes — Niveaux & statistiques",
                "**`/level [user]`** — Ta carte : niveau, progression, rang et succès.\n" +
                "**`/recap [user]`** — Ton récap : XP, vocal, soirées, quiz et bêtises, sur 7 jours, 30 jours ou depuis toujours.\n" +
                "**`/leaderboard`** — Le classement, 5 par page. Six vues (**Niveaux**, **Réactions**, " +
                "**Vocal**, **Collections**, **Mécènes**, **Plynlings**) et trois filtres (**depuis toujours**, **30 jours**, **7 jours**).\n" +
                "**`/emotestats`** — Les emotes les plus utilisées, écrites et en réaction.\n" +
                "**`/yesno [question]`** — Tu hésites ? Je tranche. Pile ou face, mais avec du caractère.\n" +
                "**`/goodbot`** — Qui m'a dit *good bot* (ou l'inverse). Réagir à un de mes " +
                "messages compte pareil — 👍, un cœur, un fou rire… ou 👎, un couteau, une " +
                "tête qui pleure. Seule ta **première** réaction par message compte.")
            .AddField("Commandes — Mur de la honte",
                "**`/shame`** — Quatre titres : **Le Malfaisant**, que je décerne toute seule à qui est " +
                "méchant (un point par personne visée), **Le Banni**, que vous votez, **Le Perfide**, " +
                "pour ceux qui parlent aux *autres* bots — je vois qui leur répond et qui utilise leurs " +
                "commandes — et **L'Hystérique**, pour ceux qui écrivent des phrases entières en " +
                "MAJUSCULES.\n" +
                "**`/shame user:@quelqu'un`** — Dénonce quelqu'un. **Réservé au staff**, et " +
                "**2 votes maximum par personne visée et par jour**.")
            .AddField("Quiz",
                "Jusqu'à **quatre fois par jour**, je pose une question dans le salon du quiz : " +
                "le **premier** qui trouve gagne des cailloux. Question à choix : **un seul clic** " +
                "par personne. Question libre : réponds directement dans le salon.\n" +
                "**`/quiz leaderboard`** — Les meilleurs au quiz.")
            .AddField("Commandes — Plynlings",
                "**`/plynling help`** — Adopte un petit champignon, nourris-le, garde-le en vie. " +
                "Tout est expliqué là-dedans. Raccourcis : `/pl`, et `;pl` en texte.\n" +
                "Cailloux, objets, boutiques et échanges : page **Cailloux & objets**.")
            .AddField("Commandes — Minecraft",
                "**`/minecraft help`** — Ce que je comprends en jeu. **`status`** · **`where`** · **`inventory`** · " +
                "**`stats`** — Où j'en suis sur le serveur.\n" +
                "**`/minecraft link`** — Lie ton pseudo en jeu, puis **`invite`** pour me faire venir une heure.")
            .AddField("Commandes — Staff & aide",
                "**`/admin xp add|remove`** · **`/admin pebble add|remove`** — Ajuster l'XP ou les cailloux de quelqu'un.\n" +
                "**`/admin stats`** · **`/admin dashboard`** — L'économie du serveur, en un coup d'œil et jour après jour.\n" +
                "**`/report`** — Mes rapports sur le serveur et sur moi ; **`/report help`** les détaille.\n" +
                "**`/admin plynling rename`** · **`/admin plynling resurrect`** — Gérer le Plynling de quelqu'un.\n" +
                "**`/admin warn`** · **`/admin warnings`** · **`/admin unwarn`** — Avertissements, reçus en DM.\n" +
                "**`/admin mute|unmute`** — Exclusion temporaire.\n" +
                "**`/config setup`** · **`/config feature`** — Me mettre en place : salons, rôles, ce que je fais de moi-même. " +
                "**`/config show`** — Les réglages, et ce qui me manque ici. " +
                "**`/config level-roles`** — Des rôles donnés selon le niveau.\n" +
                "**`/health`** — Mon bilan de santé : température, mémoire, connexion, pannes.\n" +
                "**`/help`** — Affiche ce message.")
            .WithFooter($"Project S.Y.N.C.S. v{AppInfo.Version}")
            .Build();

    // Cailloux and everything they buy: /work, /balance, /inventory.
    private static Embed BuildEconomy() =>
        new EmbedBuilder()
            .WithTitle("Project S.Y.N.C.S. — Aide : cailloux & objets")
            .WithDescription(
                "Les **cailloux** sont ma monnaie. On en gagne en travaillant, en passant chaque jour, en parlant (un peu, " +
                "plafonné chaque jour), au quiz et à l'arcade. Ce que tu verses au bocal (`/jar give`) te vaut le badge " +
                "**Mécène** et une place chez les " +
                "mécènes de `/leaderboard`.")
            .WithColor(Color.Blue)
            .AddField("Commandes — Cailloux",
                "**`/work`** — Un petit boulot pour moi, toutes les 4 h. Raccourci : `;work` en texte.\n" +
                "**`/daily`** — Ta récompense du jour : elle grandit chaque jour d'affilée (jusqu'à 100 cailloux, " +
                "parfois un objet) et repart de zéro si tu en sautes un. Raccourci : `;daily`.\n" +
                "**`/balance`** — Tes cailloux, visibles par toi seul ; ses boutons 🔔 te préviennent en MP quand `/work` est prêt, " +
                "et chaque matin si ton `/daily` t'attend.\n" +
                "**`/pay`** — Donne des cailloux à quelqu'un (jusqu'à 2 000 par jour). Une taxe de 10 % s'ajoute, à ta charge : " +
                "elle disparaît, personne ne la touche.")
            .AddField("Commandes — Ce que les cailloux m'achètent",
                "**`/bribe favourite`** — 24 h comme mon chouchou : je suis gentille avec toi. Pour une fois.\n" +
                "**`/bribe shame`** — J'efface un de tes points de `/shame`, votes du Banni compris. Un pot-de-vin coûte 100 cailloux, " +
                "doublé à chaque pot-de-vin de la semaine.\n" +
                "**`/shoutout bid`** — Enchéris (dès 50) pour une dédicace dans mon bonjour de demain, jusqu'à 20 h. " +
                "Si on te dépasse, ta mise te revient. `/shoutout status` montre où en sont les enchères.\n" +
                "**`/jar give`** — Verse des cailloux dans le bocal du serveur. Chaque objectif atteint débloque une récompense pour tous : " +
                "`/daily` double, festin pour les Plynlings, giveaway. `/jar status` montre où il en est.")
            .AddField("Commandes — Inventaire",
                "**`/inventory view`** — Tes objets, ton garde-manger, ta collection, ta garde-robe et tes récoltes.\n" +
                "**`/inventory collection`** — Ton carnet. Une collection complète se **dépose** (un exemplaire " +
                "de chaque objet) contre sa récompense et un badge : Bronze, Argent, Or, Platine, Diamant.\n" +
                "**`/inventory shop`** — Nourriture, savon et médicaments pour ton garde-manger (−10 % dès 5), et des " +
                "**sachets** de 3 objets de collection au hasard, ouverts tout de suite (−10 % par 5).\n" +
                "**`/inventory cosmetics`** — Garde-robe, boutique (nouvelle sélection chaque lundi) et fabrication : " +
                "essaie avant d'acheter.\n" +
                "**`/inventory give`** — Offre un objet à quelqu'un.\n" +
                "**`/inventory trade`** — Propose un échange d'objets (l'offre dure 1 h).\n" +
                "**`/inventory sell`** — Revends des objets contre des cailloux.")
            .AddField("Commandes — Potager",
                "**`/garden view`** — Ton potager, ou celui de quelqu'un (`user`) : tu sèmes (contre quelques cailloux), tu récoltes, et chez les autres " +
                "tu donnes un coup de main. Les récoltes se vendent avec `/inventory sell`.\n" +
                "**`/garden stats`** — L'histoire d'un potager : récoltes, dépenses, voisins.")
            .WithFooter($"Project S.Y.N.C.S. v{AppInfo.Version}")
            .Build();

    // How things work: XP, the session wizard and its buttons, polls, the small print.
    private static Embed BuildGuide() =>
        new EmbedBuilder()
            .WithTitle("Project S.Y.N.C.S. — Aide : mode d'emploi")
            .WithColor(Color.Blue)
            .AddField("Comment on gagne de l'XP",
                "En parlant et en réagissant, et un peu plus en s'adressant à moi.\n" +
                "En vocal aussi : il faut être **accompagné**, **micro ouvert** et **pas en sourdine** " +
                "— quelqu'un de muet ne compte pas comme de la compagnie, et le salon AFK ne rapporte rien.\n" +
                "Le gain en vocal **diminue au fil de la journée** (plein tarif la première heure, " +
                "puis de moins en moins) et repart à zéro chaque nuit.")
            .AddField("Créer une session",
                "**En une ligne** : **`/schedule create`** avec `title` et `when` (« samedi 21h », « 25/12 20:30 », " +
                "« demain », « ce soir »), et c'est publié. En option : `category`, `places`, `duration`, " +
                "`voice` (le salon vocal), `description`, et `weekly` pour la répéter chaque semaine.\n" +
                "**Pas à pas** : sans `title` ni `when`, un formulaire privé demande le nom et la date " +
                "(« samedi 21h », « demain »). L'aperçu montre la vraie " +
                "carte : type, places, durée, salon vocal et **Chaque semaine** s'y règlent, il prévient si une " +
                "autre session tombe en même temps, et **Publier** la poste. Il reprend tes choix de la dernière fois.")
            .AddField("Boutons d'une session",
                "✅ **Rejoindre** · 🤔 **Peut-être** · ✖️ **Refuser** — jusqu'au début de la session.\n" +
                "Session complète ? **Peut-être** te met en liste d'attente : je préviens les « peut-être » " +
                "en DM dès qu'une place se libère, et le premier qui clique la prend.\n" +
                "⚙️ **Gérer** — pour l'organisateur et le staff, en privé : **Modifier** (nom, date, places, " +
                "durée, description), **Annuler**, **Republier**, retirer l'événement Discord, arrêter une " +
                "session hebdomadaire.\n" +
                "📅 **Événement Discord** ajoute la session à l'onglet **Événements**, synchronisée, puis y mène.")
            .AddField("Sondages & votes — mode d'emploi",
                "**`/when create`** avec `title` et `slots` (« ven 21h, sam 21h ») publie tout de suite ; sinon " +
                "l'assistant ajoute les créneaux un par un (jusqu'à 10). **`/vote create`** avec `title` et " +
                "`options` (« Valorant, Among Us ») publie tout de suite ; sinon les options, **une par ligne**.\n" +
                "Chacun clique **tout** ce qui lui convient, sauf en **un seul choix**. **🗳️ Mes votes** te " +
                "rappelle les tiens. Un sondage **anonyme** n'affiche que les comptes.\n" +
                "⚙️ **Gérer** : **Clôturer**, **Renommer**, **Prolonger**, ajouter ou retirer une option. " +
                "Une fois clos, **🗓️ Créer une session** transforme le créneau retenu en session, et ses " +
                "votants y sont mis en « peut-être ».")
            .AddField("Bon à savoir",
                "Un sondage ou un vote se **clôture tout seul** à l'heure affichée sur sa carte (2 jours par " +
                "défaut), et j'annonce le résultat à son organisateur, avec le bouton pour créer la session.\n" +
                "Les inscrits reçoivent un **rappel en message privé** avant le début de la session, " +
                "et les « peut-être », une heure avant, une petite relance pour choisir leur camp.\n" +
                "À l'heure prévue la carte passe en **🔴 EN COURS**, puis en **✅ TERMINÉE** à la fin de sa " +
                "durée (2 h par défaut). Une session **annulée** prévient les inscrits par message privé.\n" +
                "L'**ID** d'une session est en pied de carte, pour `/schedule edit` et `/schedule cancel`.\n" +
                "Pour un **Jeu** ou un **Film**, je fais l'appel : 10 min après le début, je relance les " +
                "inscrits pas encore en vocal, puis je fais le bilan.\n" +
                "Chaque **mercredi soir**, je lance un sondage pour le weekend : qui a voté pour le soir " +
                "retenu peut en faire une session.")
            .WithFooter($"Project S.Y.N.C.S. v{AppInfo.Version}")
            .Build();
}
