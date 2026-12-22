using ProjectSYNCS.Models;


namespace ProjectSYNCS.Helpers;

// Fixed French lines for refusals and plain notices. Deliberately not ResponsePicker
// pools: the pools exist so repeated *chatter* doesn't repeat, and a refusal is not
// chatter — varied, it would read as scripted.
//
// A line about one specific Plynling takes its gender ("ta Plynling", "gelée"); a line
// about the *person* — they have none, they already have one — stays in the generic
// masculine, since no particular Plynling is meant.
public static class PlynlingText
{
    public static string WorkCooldown(DateTimeOffset next) =>
        $"Tu as déjà travaillé. Prochain service <t:{next.ToUnixTimeSeconds()}:R>.";

    public const string NoPlynling = "Tu n'as pas de Plynling. `/plynling adopt` pour en adopter un !";
    public const string AlreadyHasOne = "Tu as déjà un Plynling. Un seul à la fois !";
    public const string EmptyName = "Il lui faut un vrai nom.";
    public const string Unknown = "Ce bouton ne correspond plus à rien.";
    public const string StaffOnly = "Cette action est réservée au staff.";
    public const string NoGrave = "Personne à ressusciter : cette personne n'a aucun Plynling au cimetière.";
    public const string ResurrectBlocked = "Cette personne a déjà un Plynling vivant — un seul à la fois.";
    // Refused before the Plynling is even loaded, so it cannot know the gender: worded to
    // need none.
    // Refused before the Plynling is loaded, so worded to need no gender. The timestamp is
    // Discord's own relative one (« dans 2 heures »), so it counts down in the client.
    public static string PetCooldown(DateTimeOffset readyAt) =>
        $"Une caresse toutes les 4 heures, pas plus. Prochaine caresse <t:{readyAt.ToUnixTimeSeconds()}:R>.";

    public static string BathCooldown(DateTimeOffset readyAt) =>
        $"Un bain gratuit toutes les 6 heures : la peau d'un Plynling, ça se ménage. Prochain bain gratuit <t:{readyAt.ToUnixTimeSeconds()}:R>.";

    // The soap (ItemCatalog.SoapKey): what « Laver » says around it.
    public const string SoapHint = "-# Pas envie d'attendre ? Un 🧼 savon paie un bain de plus (`/inventory shop`).";

    public const string SoapKept = "-# Le bain gratuit était revenu : ton savon est gardé.";

    public static string SoapUsed(int left, DateTimeOffset freeAt) =>
        $"-# 🧼 1 savon utilisé — il t'en reste {left} · bain gratuit <t:{freeAt.ToUnixTimeSeconds()}:R>.";

    public static string SoapOffer(DateTimeOffset freeAt, int held) =>
        $"🧼 Bain gratuit <t:{freeAt.ToUnixTimeSeconds()}:R>, mais tu as {FrenchText.Count(held, "savon", "savons")} : " +
        "« Laver » s'en sert maintenant. Reclique pour en utiliser un.";

    public static string AlreadyClean(PlynlingGender g) =>
        $"{g.Agree("Il est déjà tout propre", "Elle est déjà toute propre")} ! Garde l'eau pour plus tard.";

    public static string NotYourPlynling(PlynlingGender g) =>
        $"{g.Agree("Ce Plynling n'est pas le tien", "Cette Plynling n'est pas la tienne")} : seul son propriétaire peut faire ça.";

    public static string NoneFor(ulong userId) => $"<@{userId}> n'a pas de Plynling.";

    /// <summary>The same, told to <paramref name="readerId"/>, who may be the one without.</summary>
    public static string NoneFor(ulong userId, ulong readerId) => userId == readerId ? NoPlynling : NoneFor(userId);

    // /plynling stats: a duel of one Plynling against itself; and a stats card whose Plynling was abandoned since.
    public const string StatsSamePlynling = "C'est le même Plynling des deux côtés : choisis quelqu'un d'autre pour `vs`.";
    public const string StatsGone = "Ce Plynling n'existe plus.";

    // About the person, not a Plynling (the abandoned one is gone): generic masculine.
    public static string AdoptCooldown(DateTimeOffset ready) =>
        $"Tu viens d'abandonner un Plynling. Tu pourras en adopter un autre <t:{ready.ToUnixTimeSeconds()}:R>.";

    public static string AbandonMismatch(PlynlingGender g) =>
        $"Ce n'est pas son nom. Rien n'a été fait : {g.Agree("ton Plynling est toujours là", "ta Plynling est toujours là")}.";

    public static string AbandonDone(PlynlingGender g, string name) =>
        $"Tu as abandonné **{name}**. {g.Agree("Il", "Elle")} ne reviendra pas.";

    public static string TooPoor(long price, long balance) =>
        $"Il te faut {PebbleEconomy.Cailloux(price)}, tu n'en as que {balance}. `/work` pour en gagner.";

    // A garden food, with none (or too few) in the feeder's pantry: it is never bought. `needed` is
    // 1 for one's own Plynling, 2 for someone else's.
    // A card drawn before 9.1.0 still offers a garden food: she refuses it, privately.
    public const string OffMenu = "Ça ne se mange plus : les récoltes du potager, c'est pour le marché. Les Plynlings restent aux champignons.";

    public static string NoStock(string food, int needed) =>
        $"Pas assez de {food.ToLowerInvariant()} au garde-manger : il t'en faut {needed}. Ça ne s'achète pas, ça se récolte au potager.";

    public static string Dead(PlynlingGender g) => $"{g.Agree("Ce", "Cette")} Plynling n'est plus de ce monde… 🪦";

    public static string Frozen(PlynlingGender g) => g.Agree(
        "Ce Plynling est gelé : rien ne bouge tant qu'il n'est pas dégelé.",
        "Cette Plynling est gelée : rien ne bouge tant qu'elle n'est pas dégelée.");

    public static string Wasted(PlynlingGender g) =>
        $"{g.Agree("Il", "Elle")} n'a besoin de rien de tout ça pour l'instant — garde tes cailloux.";

    public static string PlayCooldown(PlynlingGender g) =>
        $"{g.Agree("Il", "Elle")} a déjà joué il y a moins d'une heure. Laisse-{g.Agree("le", "la")} souffler un peu !";

    public const string GameOver = "Cette partie est terminée.";

    // Under a meal served from the feeder's pantry. giverId: the friend who served it, if it
    // was not the owner.
    public static string FromPantry(string food, int used, int left, ulong? giverId) =>
        (giverId is { } g ? $"offert par <@{g}> · " : "") +
        $"depuis le garde-manger : −{used} {food} (il en reste {left})";

    public const string ShopTooPoor = "Pas assez de cailloux pour ça. `/work` pour en gagner.";
    public const string GiveSelf = "Tu ne peux pas te faire un cadeau à toi-même !";
    public const string GiveBot = "Les bots n'ont pas d'inventaire.";
    public const string NotEnoughItems = "Tu n'en as pas assez.";
    public const string UnknownItem = "Cet objet n'existe pas. Choisis-le dans la liste.";
    public const string NotSellable = "Les cosmétiques ne se vendent pas, mais tu peux les offrir ou les échanger.";

    public static string Bought(int quantity, string food, long price, long balance, bool discounted) =>
        $"Tu as acheté **{quantity} × {food}** pour {PebbleEconomy.Cailloux(price)}" +
        (discounted ? " (−10 %)" : "") + $". Il te reste {PebbleEconomy.Cailloux(balance)}.";

    public static string Gave(ulong fromId, ulong toId, int quantity, ItemInfo item) =>
        $"<@{fromId}> offre **{ItemCatalog.QuantityLabel(item, quantity)}** à <@{toId}> !";

    public static string Sold(int quantity, ItemInfo item, long earned, long balance) =>
        $"Tu as vendu **{ItemCatalog.QuantityLabel(item, quantity)}** pour {PebbleEconomy.Cailloux(earned)}. Il te reste {PebbleEconomy.Cailloux(balance)}.";

    // Trades. The two sides are « N × emoji nom », produce in its unit (« 🥕 16 kg de carottes »).
    public static string TradeSide(ItemInfo item, int quantity) => $"**{ItemCatalog.QuantityLabel(item, quantity)}**";

    // holdings: one TradeHolding line per side, under the offer.
    public static string TradeOffered(ulong fromId, ulong toId, string give, string want, string holdings, DateTimeOffset expires) =>
        $"<@{fromId}> propose un échange à <@{toId}> : {give} contre {want}.\n{holdings}\n-# Expire <t:{expires.ToUnixTimeSeconds()}:R>.";

    // One item of an offer: its rarity (foods and care items have none worth saying) and how many
    // each side holds, the recipient first — they are the one deciding.
    public static string TradeHolding(ItemInfo item, ulong toId, int toHas, ulong fromId, int fromHas)
    {
        var rarity = item.Kind is ItemKind.Food or ItemKind.Care or ItemKind.Produce ? "" : $" ({ItemCatalog.RarityLabel(item.Rarity)})";
        return $"> {item.Emoji} {ItemCatalog.ClearName(item)}{rarity} — <@{toId}> en a **{ItemCatalog.CountLabel(item, toHas)}**, <@{fromId}> **{ItemCatalog.CountLabel(item, fromHas)}**";
    }

    public static string TradeDone(ulong fromId, ulong toId, string give, string want) =>
        $"Échange conclu ! <@{fromId}> a donné {give} à <@{toId}> contre {want}.";

    public static string TradeDeclined(ulong fromId, ulong toId, string give, string want) =>
        $"<@{toId}> a refusé l'échange de <@{fromId}> ({give} contre {want}).";

    public static string TradeCancelled(ulong fromId, string give, string want) =>
        $"<@{fromId}> a retiré son offre ({give} contre {want}).";

    public static string TradeFailed(ulong fromId, string give, string want) =>
        $"Échange impossible : <@{fromId}> n'a plus {give}. L'offre est retirée. (Il fallait {want} en retour.)";

    public const string TradeSelf = "Tu ne peux pas échanger avec toi-même !";
    public const string TradeSameItem = "Échanger un objet contre le même, ça ne change rien !";
    public const string TradeGone = "Cette offre n'existe plus (expirée, remplacée ou déjà traitée).";
    public const string TradeNotYours = "Cette offre ne t'est pas adressée.";
    public const string TradeYouLack = "Tu n'as pas ce qu'on te demande en échange. L'offre reste ouverte jusqu'à son expiration.";

    public static string TradeTheyLack(ulong toId) => $"<@{toId}> n'en a pas assez pour cet échange.";

    public static string SetCompleted(ulong userId, CollectionSet set) =>
        $"<@{userId}> a complété la collection **{set.Emoji} {set.Name}** ! +{PebbleEconomy.Cailloux(set.Reward)} · " +
        $"badge {CollectionTiers.Badge(set, CollectionTier.Bronze)} **Bronze**";

    // A turn-in that reached the next tier of a set — announced in the open, unlike a plain turn-in.
    public static string SetTierUp(ulong userId, CollectionSet set, CollectionTier tier) =>
        $"<@{userId}> atteint le palier {CollectionTiers.Badge(set, tier)} **{CollectionTiers.Label(tier)}** " +
        $"de la collection **{set.Emoji} {set.Name}** ! +{PebbleEconomy.Cailloux(set.Reward)}";

    // A visit's confession, the visitor declaring itself. Names are already sanitised.
    public static string ConfessionAccepted(string a, string b) => $"💞 **{a}** a déclaré sa flamme à **{b}**... et c'est oui !";
    public static string ConfessionRefused(string a, string b) => $"💔 **{a}** a déclaré sa flamme à **{b}**... mais c'est non.";
    public static string BrokeUp(string a, string b) => $"💔 **{a}** et **{b}** se sont séparés.";
    // « Laver » on her own Plynling, pressed by anyone: she baths it herself.
    public const string MascotBath = "C'est moi qui lui donne son bain. Personne d'autre. Question de confiance (¬_¬)";

    public const string VisitSelf = "Ton Plynling ne peut pas se rendre visite à lui-même !";
    public const string NotYourInvite = "Cette invitation ne t'est pas adressée.";
    public const string VisitorGone = "Le visiteur n'est plus là...";
    public const string VisitFrozen = "L'un des deux Plynlings est gelé : pas de visite pour l'instant.";
    public const string StoryGone = "Cette histoire n'est plus disponible.";
    public const string NoEventWaiting = "Rien ne l'attend pour l'instant. Reviens plus tard.";
    public const string EventAlreadyDecided = "Trop tard : c'est déjà décidé.";
    public const string EventOptionGone = "Ce choix n'est plus possible.";
    public static string EventNotYours(PlynlingGender g) =>
        $"Ce n'est pas ton Plynling : c'est à son propriétaire de choisir pour {g.Agree("lui", "elle")}.";
    public const string InviteExpired = "Personne n'a ouvert : l'invitation a expiré.";

    // A visit's options belong to the visitor's owner (the host's reactions answer NotYourInvite).
    public const string NotYourChoice = "Ce choix ne t'appartient pas : c'est au propriétaire du visiteur de décider.";

    // The confession chosen can no longer be made (a couple formed elsewhere, a refusal the other way):
    // no visit, and the day stays open.
    public const string VisitTooLate =
        "Trop tard : entre-temps, les choses ont changé et l'aveu n'est plus possible. La visite n'a pas eu lieu, vous pouvez encore vous voir aujourd'hui.";

    // « 💌 » pressed when the pair no longer may confess (a couple formed elsewhere, a refusal since):
    // private, and the message goes back to the scene's own options.
    public const string ConfessionGone =
        "Trop tard : entre-temps, les choses ont changé et l'aveu n'est plus possible. La visite peut quand même avoir lieu.";

    public static string PassionCooldown(DateTimeOffset ready) =>
        $"Tu lui as appris une passion il y a peu. Tu pourras en changer <t:{ready.ToUnixTimeSeconds()}:R>.";
    public const string PassionTooShort = "Une passion d'une seule lettre ? Essaie avec au moins deux.";
    public const string PassionLink = "Pas de lien dans une passion, merci.";
    public static string PassionCleared(string name) =>
        $"C'est effacé : **{name}** n'a plus que sa passion de naissance.";
    public static string PassionResetDone(string name) =>
        $"💭 La passion apprise de **{name}** a été effacée.";

    public static string VisitedToday(ulong otherId) =>
        $"Vos Plynlings se sont déjà vus aujourd'hui, avec <@{otherId}>. Revenez demain !";
    public const string NotYourGame = "Ce n'est pas ta partie. Lance la tienne avec `/plynling play`.";

    // The name is already sanitised by the caller.
    public static string GiftFound(string name, long amount) =>
        $"**{name}** a trouvé un joli caillou pour toi ! +{PebbleEconomy.Cailloux(amount)}";

    // The item finds. Names are sanitised by the caller. A find is followed by any set it completed.
    public static string ItemLabel(ItemInfo item) =>
        item.Kind is ItemKind.Food or ItemKind.Care or ItemKind.Produce ? $"{item.Emoji} **{item.Name}**" : $"{item.Emoji} **{item.Name}** ({ItemCatalog.RarityLabel(item.Rarity)})";

    public static string GiftItem(string name, ItemInfo item) =>
        $"**{name}** a trouvé quelque chose pour toi : {ItemLabel(item)} !";

    public static string PlayFind(string name, ItemInfo item) =>
        $"En jouant, **{name}** a déniché {ItemLabel(item)} !";

    public static string VisitFind(string name, ulong ownerId, ItemInfo item) =>
        $"**{name}** rapporte {ItemLabel(item)} pour <@{ownerId}> !";

    // /plynling train's refusals (the shared ones — none, dead, frozen, asleep — come from the care set).
    public static string TrainTooYoung(PlynlingGender g) =>
        $"{g.Agree("Il", "Elle")} est encore bébé : l'entraînement, c'est à partir de l'adolescence.";

    public static string TrainSick(PlynlingGender g) =>
        $"Malade, {g.Agree("il", "elle")} reste au chaud : pas d'entraînement avant d'être {g.Agree("guéri", "guérie")}.";

    public const string TrainMascot = "Ping-Qilin ne s'entraîne pas. Elle a déjà un emploi du temps très chargé (dormir).";

    public const string TrainUnknown = "Cet entraînement n'existe pas.";

    public static string TrainNoEnergy(PlynlingGender g, int energy, int max, DateTimeOffset enough) =>
        $"{g.Agree("Il", "Elle")} est à plat (⚡ {energy}/{max}). Assez d'énergie pour un entraînement <t:{enough.ToUnixTimeSeconds()}:R>.";

    public const string PointNotYours = "Ces points ne sont pas les tiens.";

    public const string PointNoneLeft = "Plus de point à placer pour l'instant.";

    public static string ForageTooSoon(PlynlingGender g, DateTimeOffset ready) =>
        $"{g.Agree("Il", "Elle")} se remet de sa dernière balade. Prochaine sortie <t:{ready.ToUnixTimeSeconds()}:R>.";

    // Under a forage whose find completed a recipe's items (Recipes.NowReady): the first one by
    // name, the others counted. Empty when none.
    public static string NowReady(PlynlingGender g, IReadOnlyList<CosmeticInfo>? ready)
    {
        if (ready is not { Count: > 0 }) return "";
        var more = ready.Count > 1 ? $" (et {FrenchText.Count(ready.Count - 1, "autre", "autres")})" : "";
        return $"\n✨ {g.Agree("Il", "Elle")} a tout pour fabriquer *{CosmeticCatalog.Label(ready[0])}*{more} !" +
               "\n-# `/inventory cosmetics` → Fabrication";
    }

    // The find's line, then one line per collection it completed.
    public static string FindLines(string line, ItemFind find, ulong ownerId) =>
        line + string.Concat(find.Completed.Select(set => "\n" + SetCompleted(ownerId, set)));

    public static string Sulking(PlynlingGender g) =>
        $"{g.Agree("Il", "Elle")} boude : {g.Agree("il", "elle")} veut qu'on joue avec {g.Agree("lui", "elle")} ou qu'on {g.Agree("le", "la")} caresse.";

    // Under a meal eaten happy or sad; null for an ordinary one.
    public static string? MealMood(PlynlingGender g, double factor) =>
        factor > 1 ? $"{g.Agree("Heureux", "Heureuse")}, {g.Agree("il", "elle")} mange de bon appétit (+{Pct(factor - 1)} %)"
        : factor < 1 ? $"Triste, {g.Agree("il", "elle")} chipote (−{Pct(1 - factor)} %)"
        : null;

    private static int Pct(double share) => (int)Math.Round(share * 100);

    public static string Asleep(PlynlingGender g) => $"Chut... {g.Agree("il", "elle")} dort. Reviens après 5 h.";

    public static string AlreadyFrozen(PlynlingGender g) => g.Agree("Il est déjà gelé.", "Elle est déjà gelée.");

    public static string NotFrozen(PlynlingGender g) => g.Agree("Il n'est pas gelé.", "Elle n'est pas gelée.");

    // Freezing pauses the illness, so it would be a way out of the death rolls.
    public static string NotSick(PlynlingGender g) =>
        $"{g.Agree("Il", "Elle")} n'est pas malade : pas besoin de médicament.";

    public static string AlreadyTreated(PlynlingGender g) =>
        $"{g.Agree("Il", "Elle")} a déjà eu son médicament aujourd'hui. Le prochain après 5 h.";

    public static string SickNoPlay(PlynlingGender g) =>
        $"{g.Agree("Il", "Elle")} est malade : pas de jeux avant d'être {g.Agree("guéri", "guérie")}. Un médicament, peut-être ?";

    // The name is sanitised by the caller.
    public static string VisitSick(string name) => $"**{name}** est malade : pas de visite pour l'instant.";

    public static string SickMeal(PlynlingGender g) => $"Malade, {g.Agree("il", "elle")} n'a mangé que la moitié.";

    public static string SickNoFreeze(PlynlingGender g) =>
        $"{g.Agree("Il", "Elle")} est malade : on ne gèle pas un Plynling malade, on le soigne.";

    public static string TooHungryToFreeze(PlynlingGender g) => g.Agree(
        "Trop tard pour le geler : il a déjà trop faim (moins de 50 %). Nourris-le d'abord.",
        "Trop tard pour la geler : elle a déjà trop faim (moins de 50 %). Nourris-la d'abord.");

    public static string ThawStaffOnly(PlynlingGender g) => g.Agree(
        "C'est le staff qui l'a gelé : seul le staff peut le dégeler.",
        "C'est le staff qui l'a gelée : seul le staff peut la dégeler.");

    public static string FreezeCooldown(PlynlingGender g, DateTimeOffset next) =>
        $"Tu l'as {g.Agree("dégelé", "dégelée")} il y a moins de 7 jours. Prochain gel possible <t:{next.ToUnixTimeSeconds()}:R>.";

    // "…Notice", not "Frozen"/"Thawed": those names are the refusals above.
    public static string FrozenNotice(PlynlingGender g, string name, DateTimeOffset? until) => until is { } u
        ? $"❄️ **{name}** est {g.Agree("gelé", "gelée")} jusqu'au <t:{u.ToUnixTimeSeconds()}:f>. Rien ne bouge d'ici là."
        : $"❄️ **{name}** est {g.Agree("gelé", "gelée")} jusqu'à nouvel ordre du staff.";

    public static string ThawedNotice(PlynlingGender g, string name) =>
        $"**{name}** est {g.Agree("dégelé", "dégelée")}. La faim reprend son cours !";

    // Appended to the pet line on the card: "— caressée par @quelqu'un".
    public static string PettedBy(PlynlingGender g, ulong petterId) => $"{g.Agree("caressé", "caressée")} par <@{petterId}>";
}
