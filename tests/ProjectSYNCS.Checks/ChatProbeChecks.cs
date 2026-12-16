using System.Reflection;
using static Check;

// 79. What is said to her, from the December 2026 probe: a few hundred replies, tags and name calls run
// through MessageCues and the reply path, every misfire fixed and pinned here. Most were kind words she
// roasted (« t'es trop forte »), insults she missed (« t'es conne », « ta gueule ») and plain small talk
// she answered with a comeback (« wsh cv », « je dois partir », « vu »).
public static class ChatProbeChecks
{
    private static readonly Type chatter = asm.GetType("ProjectSYNCS.Services.ChatterService")!;
    private static readonly MethodInfo isMean =
        chatter.GetMethod("IsMean", BindingFlags.NonPublic | BindingFlags.Static, new[] { typeof(string) })!;
    private static readonly MethodInfo isBarePraise = cues.GetMethod("IsBarePraise", BindingFlags.Public | BindingFlags.Static)!;

    private static bool Greets(string s)
    {
        var m = analyze.Invoke(null, new object[] { s })!;
        return (bool)m.GetType().GetProperty("IsGreeting")!.GetValue(m)!;
    }

    public static void Run()
    {
        // Moods. Said to her, a weak adjective counts in full (« t'es trop forte » is not a boss), a
        // superlative is not a negation (« la plus belle »), a negated compliment is a dig (« t'es pas
        // drôle »), and the crude insults the notes always listed are really read.
        foreach (var (text, expected) in new[]
        {
            ("t'es trop forte", "Nice"), ("tu es la plus belle", "Nice"), ("t'es la best", "Nice"), ("t'es une star", "Nice"),
            ("t'es un amour", "Nice"), ("t'es mon bot préféré", "Nice"), ("t'es pas si nulle", "Nice"),
            ("t'es bien plus sympa que l'autre bot", "Nice"), ("je suis trop fier de toi", "Nice"), ("tu déchires", "Nice"),
            ("tu assures", "Nice"), ("t'as géré", "Nice"), ("<3", "Nice"), ("masterclass", "Nice"), ("you are the best", "Nice"),
            ("t'es au top", "Nice"), ("ma préférée", "Nice"),

            ("t'es conne", "Mean"), ("t'es vraiment trop bête", "Mean"), ("t'es la pire", "Mean"), ("t'es une poubelle", "Mean"),
            ("t'es une merde", "Mean"), ("t'es pas drôle", "Mean"), ("t'es plus drôle du tout", "Mean"), ("ta gueule", "Mean"),
            ("vos gueules", "Mean"), ("nique ta mère", "Mean"), ("espèce de conne", "Mean"), ("connard", "Mean"),
            ("salope", "Mean"), ("fdp", "Mean"), ("tu me saoules", "Mean"), ("tu m'énerves", "Mean"), ("personne t'aime", "Mean"),
            ("bot de merde", "Mean"), ("fais pas ta maligne", "Mean"), ("shut up stupid bot", "Mean"),
            ("t'es une sale bête", "Mean"), ("t'es nulle et t'es lente", "Mean"),

            // Ordinary chat stays neutral: reactions and the wall of shame read this mood on every message.
            ("c'est con qu'on ait perdu", "None"), ("le pire c'est qu'il avait raison", "None"),
            ("ma connexion est lente ce soir", "None"), ("c'est un peu pute ce boss", "None"), ("en plus il pleut", "None"),
            ("tes potes viennent ce soir ?", "None"), ("t'es contente ?", "None"), ("t'es de mauvaise humeur ?", "None"),
            ("t'es cassée ?", "None"), ("t'es pas obligée de répondre", "None"), ("pas trop bien", "None"),
            ("pas bien joué", "None"), ("c'est pas n'importe quoi ce jeu", "None"), ("il est au top 10 du classement", "None"),
            ("tu es fière de toi ?", "None"), ("le plus lent des persos", "None"), ("t'es plus en vocal ?", "None"),
            ("t'es ouf ou quoi", "None"), ("le méchant boss du niveau 3", "None"), ("grosse game hier soir", "None"),
        })
        {
            var got = Mood(text);
            if (got != expected) Fail($"Analyze(\"{text}\") = {got}, expected {expected}");
        }

        // « wesh » greets as the whole message (give or take her name), not as an interjection.
        foreach (var (text, expected) in new[]
        {
            ("wesh", true), ("wsh syncs", true), ("me revoilà", true), ("wesh alors", false), ("wsh t'es sérieux", false),
            ("wesh je te dis que c'est faux", false),
        })
            if (Greets(text) != expected) Fail($"Analyze(\"{text}\").IsGreeting = {!expected}, expected {expected}");

        // Intents.
        foreach (var (text, expected) in new[]
        {
            // A hello before « ça va », and no « ? » needed once greeted or ending « ou quoi ».
            ("slt cv ?", "HowAreYou"), ("wesh bien ?", "HowAreYou"), ("wsh cv", "HowAreYou"), ("salut ça va", "HowAreYou"),
            ("ça va ou quoi", "HowAreYou"), ("salut ça va bien merci", "None"),
            ("je dois partir", "Goodbye"), ("bon je te laisse", "Goodbye"), ("nuit", "Goodnight"), ("je pars dormir", "Goodnight"),
            ("jvais au lit", "Goodnight"), ("dodo pour moi", "Goodnight"),
            // Taking a jab back, short and closing only.
            ("je rigolais", "Apology"), ("c'était pour rire", "Apology"), ("je plaisantais mdr", "Apology"),
            ("tu me pardonnes ?", "Apology"),
            ("arrête", "ShutUp"), ("arrête syncs", "ShutUp"), ("lâche-moi", "ShutUp"), ("fous-moi la paix", "ShutUp"),
            ("va-t'en", "ShutUp"), ("calme-toi", "ShutUp"), ("personne t'a parlé", "ShutUp"),
            ("tellement", "YouAreRight"), ("same", "YouAreRight"), ("bien sûr", "YouAreRight"),
            ("absolument pas", "YouAreWrong"), ("carrément pas", "YouAreWrong"), ("t'as rien compris", "YouAreWrong"),
            ("t'es complètement à côté", "YouAreWrong"),
            ("bonne question", "Maybe"), ("va savoir", "Maybe"),
            ("t'as crash ?", "AreYouThere"), ("tu bugs ?", "AreYouThere"), ("t'es cassée ?", "AreYouThere"), ("youhou", "AreYouThere"),
            ("hello ?", "AreYouThere"), ("y a personne ?", "AreYouThere"),
            ("on est amis ?", "DoYouLoveMe"), ("on est potes ?", "DoYouLoveMe"), ("tu veux être mon amie ?", "DoYouLoveMe"),
            ("je m'appelle comment ?", "RememberMe"),
            ("t'es vénère ?", "AreYouUpset"), ("t'es en rogne ?", "AreYouUpset"), ("t'es pas contente ?", "AreYouUpset"),
            ("ton créateur c'est qui ?", "WhoAreYou"), ("pourquoi tu t'appelles syncs ?", "WhoAreYou"),
            ("ça veut dire quoi syncs ?", "WhoAreYou"), ("syncs ça veut dire quoi ?", "WhoAreYou"),
            ("tu faisais quoi ?", "WhatAreYouDoing"), ("t'étais où ?", "WhatAreYouDoing"),
            ("t'as fait quoi aujourd'hui ?", "WhatAreYouDoing"),
            ("t'as un petit ami ?", "Crush"), ("tu as une copine ?", "Crush"), ("tu veux être ma copine ?", "Love"),
            ("jsuis en train de m'ennuyer", "Bored"), ("occupe-moi", "Bored"), ("divertis-moi", "Bored"),
            ("sors-nous une blague", "Joke"), ("balance une blague", "Joke"),
            ("aide", "Help"), ("au secours", "Help"), ("comment tu marches ?", "Help"), ("merci pour ton aide", "Thanks"),
            ("mrci", "Thanks"),
            ("j'suis mort", "Laughter"), ("chui morte", "Laughter"), ("pété de rire", "Laughter"),
            // Feeling down: said closing (« je suis pas bien placé » is not), or as the whole answer.
            ("je suis pas bien", "Down"), ("je me sens pas bien", "Down"), ("bof pas trop bien", "Down"), ("pas bien", "Down"),
            ("ça va mal", "Down"), ("gros seum", "Down"), ("je suis au fond du trou", "Down"), ("je suis épuisée", "Down"),
            ("j'ai envie de mourir", "Down"), ("la vie est nulle", "Down"),
            // One word asked is a question, unless it is a low-effort word.
            ("pourquoi ?", "Question"), ("vraiment ?", "Question"), ("ok ?", "LowEffort"),
            ("preuve ?", "Disbelief"), ("sources ?", "Disbelief"), ("prouve-le", "Disbelief"), ("mon cul", "Disbelief"),
            ("tu joues avec nous ?", "Invite"), ("viens on joue", "Invite"), ("t'utilises chatgpt ?", "AreYouABot"),
            ("vu", "LowEffort"), ("noté", "LowEffort"), ("compris", "LowEffort"), ("je vois", "LowEffort"),
            ("tant pis", "LowEffort"), ("ah mince", "LowEffort"), ("intéressant", "LowEffort"), ("c'est ouf", "LowEffort"),
            ("ah ouais chaud", "LowEffort"),
        })
        {
            var got = readIntent.Invoke(null, new object[] { text })!.ToString();
            if (got != expected) Fail($"ReadIntent(\"{text}\") = {got}, expected {expected}");
        }

        // What must not take these readings.
        foreach (var (text, not) in new[]
        {
            ("je rigolais avec Luca hier soir", "Apology"), ("je retire mes sous de la banque", "Apology"),
            ("au secours ce lag", "Help"), ("je suis pas bien placé", "Down"), ("il faut que je parte à 22h", "Goodbye"),
            ("syncs, c'est quoi ta version ?", "WhoAreYou"), ("syncs, c'est quoi le jeu de ce soir ?", "WhoAreYou"),
            ("tellement drôle", "YouAreRight"), ("je te laisse gérer", "Goodbye"),
        })
        {
            var got = readIntent.Invoke(null, new object[] { text })!.ToString();
            if (got == not) Fail($"ReadIntent(\"{text}\") = {got}, should not be");
        }

        // Asking whether she hates them, or whether they are ugly, is a worry: answered, not roasted.
        foreach (var (text, expected) in new[]
        {
            ("tu me hais ?", false), ("tu me détestes ?", false), ("je suis moche ?", false), ("t'es conne", true),
            ("ta gueule", true),
        })
            if ((bool)isMean.Invoke(null, new object[] { text })! != expected)
                Fail($"ChatterService.IsMean(\"{text}\") = {!expected}, expected {expected}");

        // A bare word of praise, said to her under a line that asked nothing, thanks her instead of a
        // roast; the mood stays neutral (« stylé » alone, pinned None in ChatPoolChecks).
        foreach (var (text, expected) in new[]
        {
            ("stylé", true), ("trop stylé", true), ("super", true), ("la classe", true), ("pas mal", true), ("ok cool", true),
            ("wow", true), ("top syncs", true), ("c'est cool", true),
            ("super nul", false), ("cool cool cool cool cool", false), ("stylé le glitch", false), ("c'est cool ce jeu", false),
        })
            if ((bool)isBarePraise.Invoke(null, new object[] { text })! != expected)
                Fail($"MessageCues.IsBarePraise(\"{text}\") = {!expected}, expected {expected}");
    }
}
