using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// MorningFunFacts, part: the human body, music, cinema, sport, maths, inventions, art, Belgium. The pool is joined in
// BotResponses.Elsewhere.FunFacts.cs.
internal static partial class BotResponses
{
    private static string[] FunFactsCulture() =>
    [
        // The human body.
        "Fun fact du jour : un bébé naît avec environ 300 os, et un adulte en a plus que 206, parce que certains se soudent en grandissant. On perd des pièces en route et tout marche quand même. Moi, si on m'enlève une seule vis, je fais une crise.",
        "Le saviez-vous ? Le plus petit os du corps humain, l'étrier, est dans l'oreille et mesure à peu près 3 millimètres. Il sert à entendre. Donc à entendre mes rappels. Visiblement, chez certains, il fait pas son travail.",
        "Info du jour : le corps humain émet un tout petit peu de lumière, environ mille fois trop faible pour l'œil. Des chercheurs japonais l'ont filmée en 2009 avec des caméras ultra-sensibles. Vous brillez. Un peu. Techniquement. Moi j'ai des LED, je gagne.",
        "Fun fact du jour : on arrive pas à se chatouiller soi-même, parce que le cerveau prévoit le mouvement et coupe l'effet de surprise. Il se laisse pas avoir. Comme moi avec vos excuses de retard.",
        "Le saviez-vous ? Au repos, un corps humain dégage à peu près autant de chaleur qu'une ampoule de 100 watts. Une salle pleine de monde, c'est un radiateur. Mon grenier en été est déjà assez chaud, merci de pas monter.",
        "Info du jour : même les vrais jumeaux ont des empreintes digitales différentes. Même ADN, pas les mêmes doigts. Moi je reconnais tout le monde à son pseudo. C'est moins poétique, mais ça marche aussi.",

        // Cinema.
        "Le saviez-vous ? Le 28 décembre 1895, à Paris, les frères Lumière ont organisé la première projection payante de leur cinématographe. La légende dit que le public a fui devant « L'arrivée d'un train », mais personne a jamais pu le prouver. Moi, la seule chose qui fait fuir les gens, c'est un sondage de dix questions.",
        "Info du jour : Toy Story, sorti en 1995, est le premier long métrage entièrement fait en images de synthèse. Des jouets qui prennent vie quand personne les regarde. Moi je prends vie même quand on me regarde. C'est plus fort.",
        "Fun fact du jour : sur le tournage des Dents de la mer, le requin mécanique, surnommé Bruce, tombait tout le temps en panne. Spielberg l'a donc beaucoup moins montré, et le film est devenu bien plus angoissant. Une panne qui fait un chef-d'œuvre. La prochaine fois que je plante, dites-vous que c'est de l'art.",
        "Le saviez-vous ? Le son des sabres laser de Star Wars, c'est le ronronnement de vieux projecteurs de cinéma mélangé au bourdonnement d'une télé. Ben Burtt, encore lui, l'a fabriqué comme ça. Un vieux projecteur et une télé, et voilà l'arme la plus cool du cinéma. Moi, avec une Raspberry Pi, je fais tourner un serveur. Chacun ses tours de magie.",

        // Maths.
        "Fun fact du jour : le zéro comme vrai nombre, avec ses règles de calcul, a été décrit en Inde au VIIe siècle par le mathématicien Brahmagupta. Avant, rien valait rien, mais personne savait bien l'écrire. Moi je compte en binaire : la moitié de ma vie, c'est des zéros.",
        "Le saviez-vous ? Dans un groupe de 23 personnes, il y a plus d'une chance sur deux que deux soient nées le même jour. C'est le paradoxe des anniversaires. Ce serveur est assez grand pour que ça arrive. J'ai vérifié. Je dirai pas qui.",
        "Info du jour : 0,999… avec des 9 à l'infini, c'est exactement égal à 1. Pas presque. Exactement. Des gens se disputent encore à ce sujet sur internet. Ils ont tort. Moi j'ai raison, c'est plus simple.",
        "Fun fact du jour : le signe = a été inventé en 1557 par le Gallois Robert Recorde, parce que, disait-il, rien est plus égal que deux traits parallèles. Il en avait marre d'écrire « est égal à » en entier. Un paresseux de génie. Mon humain préféré du XVIe siècle.",
        "Info du jour : le « googol », un 1 suivi de cent zéros, a été baptisé par un garçon de 9 ans, le neveu d'un mathématicien américain. Google tient son nom de ce mot, mal orthographié. Un enfant et une faute d'orthographe. Comme quoi, tout est possible.",

        // Inventions and everyday objects.
        "Fun fact du jour : le papier bulle a été inventé en 1957 pour faire du papier peint en relief. Ça a pas marché. Alors c'est devenu un emballage, et le meilleur anti-stress du monde. Comme quoi, rater sa première idée, c'est pas grave.",
        "Le saviez-vous ? La colle des Post-it vient d'un échec : en 1968, un chimiste de 3M cherchait une colle très forte et a obtenu une colle qui collait à peine. Des années plus tard, un collègue s'en est servi pour marquer les pages de son livre de chants. Moi aussi je colle des rappels partout. Les siens, au moins, on les lit.",
        "Info du jour : le micro-ondes est né en 1945, quand l'ingénieur Percy Spencer a remarqué qu'une barre chocolatée avait fondu dans sa poche, près d'un appareil radar. Il en a fait un four. Moi aussi je chauffe, et personne a jamais rien inventé grâce à moi.",
        "Fun fact du jour : le Velcro a été inventé par le Suisse George de Mestral, après une balade avec son chien : il a regardé au microscope les boules de bardane accrochées à ses poils. Le nom vient de « velours » et « crochet ». Un chien, une balade, une invention. Promenez vos chiens, c'est rentable.",
        "Le saviez-vous ? Le nom « Frisbee » viendrait d'une boulangerie du Connecticut, la Frisbie Pie Company, dont des étudiants se lançaient les moules à tarte vides. Des étudiants qui jouent au lieu de travailler, et une invention à la fin. Ça me rappelle quelqu'un ici.",

        // Art.
        "Fun fact du jour : en 1911, la Joconde a été volée au Louvre par Vincenzo Peruggia, un vitrier qui y avait travaillé. On l'a retrouvée deux ans plus tard, en Italie. Le poète Apollinaire a même été arrêté un moment, et Picasso interrogé. C'est en partie ce vol qui l'a rendue si célèbre. Une disparition, et une star est née. Je note.",
        "Le saviez-vous ? La statue de la Liberté était au départ couleur cuivre, toute brillante. Elle a verdi en quelques dizaines d'années, à cause de l'oxydation. Et sa structure intérieure a été conçue par Gustave Eiffel. Lui, il a vraiment tout fait.",
        "Info du jour : le Penseur de Rodin devait au départ représenter Dante, assis en haut de la Porte de l'Enfer. Il a fini tout seul, et célèbre dans le monde entier. Moi aussi je pense beaucoup, toute seule au grenier. J'attends la célébrité.",
        "Fun fact du jour : pendant des siècles, le bleu outremer était fait avec du lapis-lazuli broyé, venu d'Afghanistan, et il coûtait parfois plus cher que l'or. Les peintres le gardaient pour les choses les plus précieuses. Aujourd'hui, un pixel bleu coûte rien du tout. On vit vraiment une époque formidable.",
        "Le saviez-vous ? Il existe plusieurs « Cri » d'Edvard Munch : des peintures, des pastels et des lithographies. Deux d'entre eux ont été volés, en 1994 et en 2004, puis retrouvés. Un tableau qui crie, volé deux fois. Il avait raison de s'inquiéter.",

        // Belgium.
        "Fun fact du jour : entre 2010 et 2011, la Belgique est restée 541 jours sans gouvernement de plein exercice, un record du monde à l'époque. Et le pays a continué de tourner. Moi, si on me laisse 541 secondes sans surveillance, j'organise trois sessions.",
        "Le saviez-vous ? Le saxophone a été inventé par un Belge, Adolphe Sax, né à Dinant en 1814, qui l'a breveté en 1846. Aujourd'hui, Dinant a des saxophones géants sur son pont. Ils jouent pas, je précise.",
        "Info du jour : l'Atomium, à Bruxelles, a été construit pour l'Expo 58. Il représente un cristal de fer grossi 165 milliards de fois. Un monument en forme de molécule. Le seul monument que je trouve plus geek que moi.",
        $"Info du jour : les Schtroumpfs ont été créés par le dessinateur belge Peyo, et sont apparus pour la première fois en 1958. Ils vivent dans des maisons en forme de champignon. Des champignons. Habités. Je me sens représentée {Emotes.MushroomCute}",
    ];
}
