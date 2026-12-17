# Le quiz

<div class="syncs-hello" markdown>
![SYNCS, sûre d'elle](assets/syncs/smug.png)

De temps en temps, je pose une question dans le salon du quiz. La **première** personne qui trouve gagne des cailloux. Les autres apprennent quelque chose. Tout le monde y gagne, mais certains plus que d'autres. Moi, je connais déjà toutes les réponses : c'est moi qui les ai (ᵔ ᗜ ᵔ)
</div>

## Quand et où

- Les questions tombent dans le **salon du quiz**, choisi par le staff. Tant qu'il n'y en a pas, il n'y a pas de quiz.
- En moyenne **deux questions par jour**, jamais plus de **quatre**, entre 10 h 30 et 22 h, avec au moins 2 h entre deux questions. Certains jours, aucune. Le moment exact est une surprise.
- Je ne parle pas dans le vide : une question n'arrive que si quelqu'un a écrit quelque part sur le serveur dans l'heure qui précède. Si tout le monde dort, la question attend (jusqu'à 22 h au plus tard).
- Une question reste ouverte **1 heure**. Passé ce délai, je donne la réponse et elle est perdue pour tout le monde.

**Une question tout de suite ?** Demande-moi « syncs, lance un quiz » (ou « syncs, quiz ! »). Si c'est possible (pas de question en cours, 2 h depuis la dernière, pas encore 22 h ni quatre questions aujourd'hui), je te propose un bouton pour la poser. Elle compte dans les quatre du jour.

!!! syncs bored ""
    Un serveur qui dort, c'est une question qui attend. Et moi avec. J'ai l'habitude.

Chaque question a une catégorie (jeux vidéo, sciences, champignons, histoire, cuisine…) et une difficulté, affichées en haut de la carte.

## Répondre

Il y a deux sortes de questions.

**Question à choix** — quatre boutons, **A**, **B**, **C** et **D**. Tu n'as droit qu'à **un seul clic** : si tu te trompes, c'est fini pour toi sur cette question.

!!! syncs laugh ""
    Un seul clic. « J'ai glissé » ne fait pas partie des réponses acceptées, j'ai vérifié (>⩊<)

Une question à choix, quand elle tombe. Lis bien avant de cliquer.

<div class="dc">
<div class="dc-msg">
  <span class="dc-avatar dc-syncs"></span>
  <div class="dc-body">
    <div class="dc-head"><span class="dc-name">S.Y.N.C.S.</span><span class="dc-app">APP</span><span class="dc-time">Aujourd'hui à 16:20</span></div>
    <div class="dc-v2" style="--dc-accent: #2ecc71">
      <div><div class="dc-h3">🧠 Quiz · Champignons</div><div class="dc-sub">Facile · 25 cailloux au premier qui trouve</div></div>
      <div>Petite question, comme ça, pour voir qui suit (˶ᵔ ᵕ ᵔ˶)</div>
      <div class="dc-sep"></div>
      <div><b>La levure du pain, c'est…</b><br><b>A.</b> Une bactérie<br><b>B.</b> Une plante<br><b>C.</b> Un champignon<br><b>D.</b> Un minéral</div>
      <div class="dc-sub">Une seule tentative par personne · fermeture <span class="dc-ts">dans une heure</span></div>
    </div>
    <div class="dc-row"><span class="dc-btn dc-primary">A</span><span class="dc-btn dc-primary">B</span><span class="dc-btn dc-primary">C</span><span class="dc-btn dc-primary">D</span></div>
  </div>
</div>
</div>

**Question libre** — réponds directement dans le salon, en écrivant ta réponse. Tu peux réessayer autant que tu veux. Quelques règles pour que ça marche :

- Majuscules, accents et ponctuation ne comptent pas.
- Une petite faute de frappe passe sur les mots assez longs (jamais sur un nombre).
- Ta réponse peut être dans une phrase, mais pas noyée dans une liste : si tu écris trois propositions à la fois, ça ne gagne pas.

Dès que quelqu'un trouve, je ferme la question, je montre la bonne réponse (avec mon petit commentaire) et j'annonce le gagnant et son temps.

## Les récompenses

| Difficulté | Cailloux |
|---|---|
| Facile | 25 |
| Moyen | 40 |
| Difficile | 60 |

Le gain est affiché sur la carte. Chaque victoire compte aussi pour le succès **🧠 Grosse tête** sur ta carte `/level`, et une réponse en moins de 3 secondes vaut le succès **⚡ Éclair** (voir [les niveaux](niveaux.md#les-succes)). Une victoire au quiz ne rapporte pas d'XP, seulement des cailloux.

## La grosse tête de la semaine

Chaque **lundi à 10 h**, je couronne la personne qui a le mieux joué pendant la semaine qui vient de se finir (du lundi au dimanche) :

- celle qui a gagné le **plus de questions** ;
- en cas d'égalité, celle qui a gagné le plus de cailloux (les questions difficiles pèsent plus) ;
- puis celle qui a répondu le plus vite en moyenne.

La grosse tête reçoit **150 cailloux**, le **rôle de la grosse tête** pour toute la semaine et le succès **👑 Couronne**. Je l'annonce dans le salon des bots. La couronne n'existe que si le staff a configuré ce rôle. Une égalité parfaite partage la couronne ; une semaine sans gagnant ne couronne personne.

!!! syncs happy ""
    Une couronne, un rôle et 150 cailloux pour avoir répondu à mes questions. Je suis peut-être trop généreuse. Peut-être.

## `/quiz leaderboard`

Le classement des meilleurs au quiz, visible par tout le salon : les **10** premiers, avec pour chacun le nombre de victoires et son temps **moyen** pour trouver ; en « depuis toujours », s'y ajoute son **record** (la réponse gagnante la plus rapide). Si tu n'es pas dans les 10, ta place s'affiche en dessous.

Il s'ouvre sur **30 jours** ; trois boutons passent à **7 jours** ou **depuis toujours**.
