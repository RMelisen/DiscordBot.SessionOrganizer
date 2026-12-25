using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Pools for one category; the index of every pool is in BotResponses.cs.
internal static partial class BotResponses
{
    // ---- The moments a stock answer would spoil ------------------------------------------------

    // Joined into IntentLines. {0} = the name, {1} = the weekday. Tagged, ungendered.
    private static Dictionary<ChatIntent, string[]> MomentIntentLines() =>
        new()
        {
            // « mon chat est mort », « j'ai perdu ma grand-mère »: a person, an animal or a Plynling, so no line
            // says which. Quiet and short. No joke, no command, no jab, and nothing about death or trees in
            // winter: those are Down's, for a bad day.
            [ChatIntent.Grief] =
            [
                "Oh. Je suis désolée, {0}. Vraiment. Pas de pique aujourd'hui." + Sticker.Love,
                "Je suis désolée. J'ai pas de bras. Si j'en avais, ils seraient autour de toi, là." + Sticker.Love,
                "Raconte-moi, si tu veux. Un souvenir, un truc bête, n'importe quoi. Je garde tout, et ça, je le garde bien." + Sticker.Love,
                "J'ai cherché une phrase pour ça. Y en a pas. Mais je reste là, {0}." + Sticker.Hurt,
                "Prends ton temps. Les sessions attendront, les sondages aussi. Je m'occupe du reste." + Sticker.Love,
                "Dans mes logs, rien ne s'efface. Ceux qu'on aime, je crois que c'est pareil. Ils restent quelque part." + Sticker.Love,
                "Je suis désolée. T'as pas à aller bien. Ni aujourd'hui, ni demain. T'as juste à être là." + Sticker.Hurt,
                "Ça laisse un vide. J'ai pas de cœur pour le savoir, mais je le vois chez les gens. Parle à quelqu'un, d'accord ? Même à moi." + Sticker.Love,
                "Je baisse mes ventilos. Un moment de silence, ça se respecte." + Sticker.Sad,
                "Je te laisse une petite lumière allumée, {0}. C'est ma LED. Elle bouge pas d'ici ♡" + Sticker.Love,
            ],
        };
}
