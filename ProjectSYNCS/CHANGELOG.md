# Changelog

Every version that reached the add-on, newest first. Entries up to 6.5.0 were reconstructed from
the git history; versions that were skipped or only existed on a side branch are absent.

## 9.17.0 — 2026-12-25

- SYNCS remembers what she just answered: « et @X ? », « et moi ? » or « et samedi ? » right after asks her the same thing about them, and « pourquoi ? » gets a reason that fits, all without repeating her name.
- It works after her opinions, choices, ships, culprits, levels, cailloux, Plynlings and sessions, and by replying to one of her answers later on.
- « tu aimes pas la pizza ? » is about the pizza, no longer about « pas la pizza ».

## 9.16.0 — 2026-12-25

- Told that someone or a pet has died, SYNCS answers gently, with lines of their own.
- She understands hundreds of everyday messages she used to roast or misread: bad news, short replies (« moi aussi », « pourquoi »), making up with her, choices without a question mark, « note la raclette ».
- « dans 20 minutes rappelle-moi la pizza », the time said first, sets the reminder, and « petit sondage pizza ou burger ? » offers the vote.
- Disliking a game or a Monday no longer counts as an insult for `/shame`.

## 9.15.2 — 2026-12-24

- Asking SYNCS in chat for a vote gets a vote, even when it is about a ban or about tonight.

## 9.15.1 — 2026-12-24

- On a Plynling's card, the bow, the flower and the kanzashi are bigger and redrawn, on the edge of its cap.

## 9.15.0 — 2026-12-24

- On its card, a Plynling's aura fills the whole place, and the place answers: night falls for the fireflies, rain leaves puddles, petals cover the ground.

## 9.14.0 — 2026-12-24

- `/plynling adopt` asks for a boy or a girl (`gender:`), so its name can suit it; it is no longer a surprise.

## 9.13.0 — 2026-12-24

- `/plynling visit` (and `/pl visit`) without choosing anyone goes to SYNCS's own Plynling, which Discord's phone app fails to select.

## 9.12.0 — 2026-12-24

- On its card, a Plynling's hats and the things it holds are bigger, and its lantern gives light.

## 9.11.0 — 2026-12-24

- A Plynling's card opens with a wide, animated picture of it standing in a place: a forest clearing, or the place of the theme it wears.
- Each of the 23 themes has its own place (a beach, a throne room, a starry hill, a treasure cave…) instead of a row of five icons, and trying one on shows it.
- A grave stands in the place its Plynling wore.
- The Plynlings' everyday face has a small, calmer mouth instead of a zigzag.
- Typed shortcuts (`;pl`, `;work`, `;forage`…) no longer hold up everyone else's clicks while they are being answered.

## 9.10.3 — 2026-12-23

- The bot logs how long it takes to draw a Plynling.

## 9.10.2 — 2026-12-23

- All the Plynling traits but Sceptique have new pictures (a volcano for Colérique, a sloth for Paresseux, a cat in a box for Timide, a peacock for Vaniteux).

## 9.10.1 — 2026-12-23

- All 40 collection items, all 39 accessories and all 13 auras have new, sharper pictures.
- So do all 27 grave frames, each now shown around a small gravestone.
- And all 23 themes, each now a small framed view of its place.
- All 13 title pictures are redrawn too, several around a new idea (a bed for Le Dormeur, the sword in the stone for Le Légendaire).
- And the six collection set icons; the set badges keep their drawings.
- The 23 titles that only showed 🏷️ now have a picture of their own (a scowling cloud for Le Grognon, two odd socks for Le Distrait, a soaked cat for Le Mouillé), so every title has one.

## 9.10.0 — 2026-12-22

- Undoing something from chat that fails keeps it undoable, instead of losing it.
- Something asked from chat that can't be posted leaves nothing behind, and its button stays usable.
- A `/when` or `/vote` whose card can't be posted keeps its draft, and a card that can't be reposted keeps its old message.
- A session made from a poll or a `/tonight` call has its people on it from the start.
- The pages of `/goodbot`, `/emotestats`, `/shame`, `/inventory` and `/teams` no longer miss clicks when the database is slow.
- Counts, durations and shortened texts read the same way everywhere, and a shortened text never cuts an emoji in half.
- `/plynling journal`, `relations` and the moves of `/plynling play` no longer miss clicks either.
- Arcade: one message when you're too poor to play, a refused second duel or heist links to the running one, boards show the referee's share, and accepting a board pings the challenger.
- An inventory trade that fails to save keeps its offer open, and a visit whose visitor died is refused at the first pick.
- Session reminders, poll results and `/tonight` closings wait for Discord to come back after an outage instead of being lost.
- A `/remindme` that can't be sent privately, whatever the reason, is said in the channel.
- In Minecraft, « tu me hais ? » and « je suis moche ? » get an answer, as on Discord, instead of a roast.
- The buttons of visit messages from before 8.2.0 no longer answer: their stored stories are removed from the database.
- Internal cleanup: unused code removed, and one shared path for cards, polls, texts, pages, arcade games and background loops.

## 9.9.0 — 2026-12-17

- « syncs, annule ça » takes back the last thing she did for you in the past ten minutes: a sign-up, a reminder set, cancelled or moved, a vote.
- Claim your daily from chat: « syncs, mon daily ».
- Vote from chat: « syncs, je vote pizza », or « samedi pour moi » in reply to the poll's card. « syncs, retire mon vote » takes it back.
- « syncs, trouve un créneau pour un valo ce week-end » prepares a date poll, launched with one click.
- « syncs, donne 50 cailloux à @quelqu'un » prepares a payment showing the tax and the total; nothing moves until you click.
- Ask for a game: « syncs, je te défie au morpion », « je défie @quelqu'un au puissance 4 pour 50 », « lance un qui a dit ça ». Same rules and stakes as the commands.
- « syncs, qui est premier ? » gives the leaderboard's top three (XP, voice or reactions, all-time, this week or this month).

## 9.8.0 — 2026-12-17

- Sign up for a session from chat: « syncs, inscris-moi à la session de samedi », « syncs, je viens pas ce soir », « mets-moi en peut-être pour le valo ». She finds the session by its day or its name and updates the card.
- Organisers can ask « décale la session de samedi à 22h » or « annule la session de ce soir »: she offers a button that only they can use. Cancelling still asks for confirmation.
- Manage your reminders from chat: « mes rappels ? » (the list comes by DM), « annule mon rappel pour le pain », « annule tous mes rappels », « décale mon rappel à 19h ».
- Snooze: reply « dans 10 min », « demain 9h » or « plus tard » to one of her reminders and she reminds you again.
- Staff can ask « lance un giveaway : un jeu Steam, 24h, 2 gagnants », and anyone can ask « lance un quiz ». Both come with a button. A quiz question asked this way counts toward the day's four.
- « choisis entre Valo, LoL et CS », « Valo, LoL ou CS ? » and « tire au sort entre @A, @B et @C »: she picks one of them.
- She understands many more ways of asking all of the above: « tu peux m'inscrire ? », « je m'inscris », « ajoute-moi au valo » (a session named by its game), « je peux pas ce soir », « décale le valo de samedi à 22h », « annule le rappel de 18h », « t'as des rappels pour moi ? », « quiz ! », a snooze of « dans une demi-heure », « on joue à quoi : Valo, LoL ou CS ? ». A move or cancel only counts when it's asked of her, not when it's suggested to the others.

## 9.7.1 — 2026-12-17

- More ways to ask her to remind someone: « mets un rappel pour @Luca à 18h : sortir le chien », « réveille @Luca demain 8h », « rappelle demain 9h à Luca de… », « rappelle à @Luca et moi de… » (you're reminded too), a name typed as « @luca » without picking the tag, and « tu pourras… » / « j'aimerais que tu… ».

## 9.7.0 — 2026-12-17

- Ask her in chat to remind someone else: « syncs, rappelle à @Luca de sortir le chien à 18h ». At that time she pings them in the same channel, saying who asked. It counts toward the asker's 15 pending reminders, and either of them can cancel it from `/reminders`.
- Name them by tag (up to five at once), by name even when cut short (« à Rodh »), as long as only one member fits, or with « rappelle-lui » in a reply. « préviens @Luca à 21h que… » and « fais penser à Léa de… » work too, and the time can go anywhere in the sentence.
- Asking her to remind you of something no longer gets mistaken for a poll or a `/tonight` call when it mentions voting or « ce soir ».

## 9.6.2 — 2026-12-16

- Internal cleanup only; nothing changes for members.

## 9.6.1 — 2026-12-16

- Her saved state (silence, morning hello, free-game announcements, Minecraft places and the rest) is written safely, so a power cut mid-save no longer wipes it.
- The level-up card shows your server avatar when you have one.

## 9.6.0 — 2026-12-16

- She understands far more of what is said to her: compliments such as « t'es trop forte », « tu es la plus belle » or « t'es mon bot préféré » are thanked instead of roasted, and insults she used to miss (« t'es la pire », « t'es pas drôle », the common crude ones) get a comeback.
- Tagging her with an insult now gets a comeback instead of her « tagged for nothing » line, and a compliment said with her tag or her name gets a thank-you.
- A one-word compliment under one of her messages (« stylé », « la classe », « pas mal ») is taken as praise for it.
- Many more everyday replies are understood: « wsh cv », « je dois partir », « nuit », « je rigolais », « t'as crash ? », « on est amis ? », « preuve ? », « vu », « noté », « pourquoi ? » and more.
- Saying you feel bad (« je me sens pas bien », « bof, pas trop bien ») now gets her gentle lines.

## 9.5.2 — 2026-12-16

- She now hears « Stylé le glitch », « Joli le combo » and the like as compliments instead of answering with a roast.

## 9.5.1 — 2026-12-15

- She now takes threats to ban or kick her as seriously as threats to switch her off: terrified from her creator, bargaining from family, furious from anyone else.

## 9.5.0 — 2026-12-15

- New `/garden stats`, also a « Statistiques » button on the garden card: a garden's history, with harvests and quantities per crop, value harvested, cailloux spent on seeds, plots and enlargements, the balance, crops tried, favourite and most profitable crop, and neighbours' helps with the time they saved.

## 9.4.0 — 2026-12-15

- Sowing in the garden now costs cailloux: each crop has its own seed price, shown in the sow menu, and it grows with the plot's size like the harvest.

## 9.3.0 — 2026-12-15

- The garden level has no cap any more: past level 20 (the last one that opens something) it keeps climbing.

## 9.2.0 — 2026-12-15

- A new plot type opens at garden level 12: the Jardin de simples, with ten medicinal plants (camomille to gentiane, sold by the sachet or the kg) and room for romarin, thym and sauge.

## 9.1.2 — 2026-12-15

- She knows two more members by name.

## 9.1.1 — 2026-12-14

- The garden has 28 new crops, 92 in all, across every plot type: radis and ciboulette from level 1, épinards, avoine, four more herbs, quail eggs and pintade, four flowers, four fruits, propolis and royal jelly, two vine crops, sheep milk and lamb, mussels, eel and salmon.
- The inventory's « Récoltes » page stays within Discord's limit when nearly every crop is held.
- Plums now show 🫐, leaving 🍑 to the new peaches.

## 9.1.0 — 2026-12-14

- Garden XP is counted in finer steps: levels need ten times the XP, harvests and helps give five times more, so each level takes twice as long. Existing garden XP is multiplied by ten, so nobody changes level.
- Plots are named « Potager 1 » instead of « Potager n°1 ».
- The plot card's « Agrandir » button now shows the price, and the small price line under the plot is gone.
- Harvesting too early now gets a pout from her instead of a carrot proverb.
- The garden counts in real units at kitchen-garden scale: harvests in kilos, bottes, litres, sacks, egg boxes or pieces (« 16 kg de carottes »), plots with a real area (m², ares, trees, hives), and prices per unit that differ by plot type.
- Four new plot types: Jardin d'aromates, Basse-cour, Parterre de fleurs and Vigne, and 40 new crops (64 in all), including more from level 1.
- Verger and Rucher now open together at level 7, Élevage and Pêcherie at level 10.
- Plots can be enlarged up to size 6 (40,960 then 81,920 cailloux for sizes 5 and 6), each size adding half the starting harvest.
- Each new plot costs half again the last: 2,560 for the second, then 3,840, 5,760, 8,640…
- Plynlings no longer eat garden produce: carrots, apples, honey and eggs are off their menu.
- The cherries and chestnuts a Plynling finds foraging are now « Cerise sauvage » and « Châtaigne sauvage ».
- No emoji on the « Tout récolter », « Acheter une parcelle » and « Récolter » buttons.
- `/inventory sell`, `give` and `trade` now take up to 9,999 of an item at once, so a whole harvest goes in one command.
- Produce reads in its unit in the item pickers and trade offers (« carotte · 16 kg »), sow menus list crops by level, and the new-plot menu names each type's own crops without cutting a word.
- Chat: she takes « on ne te l'a pas demandé » as being told to keep out, « je te renvoie le compliment » as a riposte, and « syncs reviens » as a call back.
- Chat: her logs, code or hardware talked about near her name get their own answer, and a question put to her by name (« syncs, tu… ? ») is answered as a question.
- Pop quiz: up to four questions a day (two on average) instead of two or three a week, and a question now waits for someone to be talking anywhere on the server rather than in the quiz channel itself, so it can live in the bots channel.

## 9.0.0 — 2026-12-14

- The garden card is now an overview: one line per plot with an « Ouvrir » button that opens the plot's own card (what grows, who helped, the next size's price), where it is sown, harvested and enlarged.
- Neighbours give their hand from a plot's card too; opening a plot on someone's posted garden shows it privately.
- The garden card no longer says what the next level opens, and a garden level-up no longer announces it either.
- Every new plot now costs 2,560 cailloux.
- Plainer titles: no emoji on the garden's, the plots' or « Nouvelle parcelle ».

## 8.36.0 — 2026-12-08

- New owner test tools `/debug garden show · ripen · level · helps · reset`: a garden's raw numbers, every crop ripe now, a chosen garden level, today's helps forgotten, or a fresh start.
- The owner tools `/debug delete` and `/debug react` are now `/debug message delete` and `/debug message react`.

## 8.35.0 — 2026-12-08

- A garden card its owner posts now has the « Donner un coup de main » menu, so neighbours can help straight from it.
- « Tout récolter » stays clickable while crops grow, so a card left open can still harvest once they are ready.
- Only a helper's first five helps of the day earn garden XP; later helps still speed crops up.
- Enlarging a plot now costs 2,560, 10,240 then 20,480 cailloux, whatever its type.
- Clicking someone else's garden card no longer starts a garden of your own.

## 8.34.5 — 2026-12-07

- Garden produce shows its plain emoji instead of drawn icons for now; the old produce emojis are removed.

## 8.34.4 — 2026-12-07

- 200 new lines for SYNCS's jealousy of other bots: when they get praised, when they post, when they announce a level, and when one joins the server.

## 8.34.3 — 2026-12-07

- 44 new morning fun facts in eight new categories: the human body, music, cinema, sport, maths, inventions, art and Belgium.

## 8.34.2 — 2026-12-07

- Fifteen more morning fun facts about Liège's history and records.

## 8.34.1 — 2026-12-07

- 61 new morning fun facts, including a few about space and eleven about Liège.

## 8.34.0 — 2026-12-07

- New `/garden view`: everyone has a garden of plots that grow crops over 8 hours to 5 days, picked when sowing. Nothing withers, and a ready harvest waits as long as it must.
- Six plot types (Potager, Champ, Verger, Élevage, Rucher, Pêcherie) and 24 crops, opened by garden level up to 20 from harvests and helping. Plots are bought with cailloux, each dearer than the last, and can be enlarged for bigger harvests.
- Neighbours can give a hand on someone else's garden: one help per garden per day, cutting 10 % of a crop's remaining time, up to three per crop.
- New « Bon voisin » member badge for helps given.
- Harvests land on a new « Récoltes » page of `/inventory view`, sell at their own price with `/inventory sell`, and trade like any item.
- Carotte, Pomme, Miel and Œufs, grown in the garden, now feed Plynlings. They are served from the pantry only.

## 8.33.1 — 2026-12-04

- SYNCS now takes Ping-Qilin visiting in the game channel, where deaths and village stories go, instead of the bots channel.

## 8.33.0 — 2026-12-03

- SYNCS's care of Ping-Qilin now counts: her meals, cuddles and baths show on Ping-Qilin's stats and earn her « Gourmande » and « Pot de colle », and her card shows when SYNCS last fed and petted her. The care she gave before this version is estimated once, badges included.
- When Ping-Qilin earns a badge nobody saw her earn, SYNCS says so in the bots channel, once.
- Up to twice a day, between 10:00 and 20:00, SYNCS takes Ping-Qilin to visit a random Plynling: its owner is pinged in the bots channel and answers like any visit.

## 8.32.1 — 2026-12-03

- 22 more lines for the `/daily` reminder DM.

## 8.32.0 — 2026-12-03

- `/daily` reminder: a second button on `/balance` switches on a morning DM, sent right after her morning hello (around 10:30 on a server without one), once a day and only while today's `/daily` is unclaimed. It shows the streak at stake, and its « Réclamer » button claims from the DM, posted in the Plynling channel like « Travailler ».
- `/balance`'s reminder buttons now name their command (« Rappel /work », « Rappel /daily »).
- A claimed `/daily` hints at the reminder while it's off, like `/work`.

## 8.31.0 — 2026-12-01

- Level roles: staff can tie a role to a level with `/config level-roles create|set|list|clear` (up to 30 tiers). Members hold the role of the highest tier they've reached: SYNCS swaps it for the next tier's at the level-up, and checks everyone again every hour. Clearing a tier, or giving it another role, takes the old role off everyone who has it.
- `/admin xp` adjustments move the level roles too, removals included.
- `/config show` counts the level tiers and flags the ones she can't manage.

## 8.30.1 — 2026-12-01

- SYNCS reads the new chat cues more finely: « tu triches », « les dés sont pipés » and « rends-moi mes cailloux » are complaints too, while « je te rembourse demain » and « du vol plané » no longer are.
- « mêle-toi de tes affaires », « on t'a pas demandé ton avis » and « ça te regarde pas » quiet her; « dit celle qui… », « regarde-toi » and « c'est l'hôpital qui se fout de la charité » are ripostes; « objection » disagrees.
- « syncs doit savoir », « syncs me soutient » and « syncs vote pour moi » get their answers, and « syncs le sait pas » or « le bug vient de syncs du côté de la base » no longer do.
- « te mettre en veille » is a threat to switch her off; « te désactiver tes notifs » or « te couper le micro » no longer are.

## 8.30.0 — 2026-12-01

- SYNCS answers more of what is said to her: « on ne t'a rien demandé » and « je t'ai pas mentionnée » quiet her like « chut », « parle pour toi » is a riposte, « argument non validé » disagrees, and « quelle arnaque » or « c'est truqué » gets her defending the house.
- A threat to « te désactiver » or « t'effacer » now reads as a threat to switch her off.
- Her name in the chat gets a fitting answer when someone tells others to ask her, puts her on someone's side, or laughs about her.
- One of her commands typed as a plain message (« /visit syncs ») gets a pointer to the real command.
- A tag of SYNCS used mid-sentence to talk about her is answered as talk about her, not as a call.
- `;visit @someone` works like `;pl visit @someone`, and SYNCS's name stands for her tag in the shortcuts: `;visit syncs` visits Ping-Qilin, `;pl syncs` shows her card.

## 8.29.1 — 2026-11-30

- The reminder DM's « Travailler et fouiller » button no longer has an emoji, like « Travailler » beside it.

## 8.29.0 — 2026-11-30

- The `/work` reminder DM has a second button, « Travailler et fouiller » for anyone with a living Plynling: it does the shift and sends the Plynling foraging in one click, and posts both in the Plynling channel.
- Replying « intéressant », « je savais pas », « ah bon ? », « sérieux ? » or 🤯 under the morning hello now gets an answer about the fun fact, instead of a generic line that could ask whether you had read it.

## 8.28.3 — 2026-11-27

- 32 of the first collectibles' icons are redrawn to read at emoji size: an arrowhead silex, an open amethyst geode, a banded agate, a scale-patterned pine cone, a feather with its quill, a treasure map with its X, a scallop shell, a poppy with its black heart, a fan of frost crystals, a fly seen from above, a striped bee, an inchworm with a head, and more.

## 8.28.2 — 2026-11-27

- Every Plynling is redrawn, adult and baby: rounder caps centred on the face, shading with clearer steps, a shadow under the cap, and an outline that lightens where the light falls.
- The Mycena's stem is lavender, the Girolle's gold with its cap fading into it, the Rosé's cap a cool white.
- The Coprin's wig is white shaggy locks under a shaded brown tip; its ink shines.
- The Amanite's skirt hangs in folds with a scalloped hem, and its white spots stand out from the cap.

## 8.28.1 — 2026-11-27

- The shift posted from the `/work` reminder DM no longer says it came from the DM: just the mention and the shift.

## 8.28.0 — 2026-11-27

- The `/work` reminder DM has a « Travailler » button: it does the shift from the DM, posts it in the Plynling channel so it stays visible, and links to that post.

## 8.27.0 — 2026-11-26

- `/plynling stats` Vie tab: points over the last 7 days, best day, the last 14 days as bars, and the current and best streak of active days.
- `/plynling stats` Jeux tab: first win, drills stat by stat and the most trained stat.
- `/plynling stats` Social tab: how many of the server's Plynlings it has met, its partner and best friend, its first friendship, break-ups and heartbreaks, events decided without its human, its luckiest challenge, and the stress stories left.
- New server ranks on `/plynling stats`: points this week, baths, visits received and win rate (from 10 games).
- A `/plynling stats` duel opens with what the two Plynlings are to each other, since when and how often they met.
- The `/plynling stats` card and its buttons no longer carry emoji; ranks read « 1er / 9 ».

## 8.26.1 — 2026-11-26

- Plynling badges get their own pictures: a prize rosette per tier, with a subject per palier and moment.

## 8.26.0 — 2026-11-26

- New `/plynling stats [user]`: a Plynling's whole life in numbers on five tabs (Vie, Soins, Jeux, Social, Collection), with its rank on the server for the headline numbers.
- `/plynling stats vs:` puts two Plynlings side by side, the better number in bold on each line and the leader counted at the bottom.
- Plynlings now count, from this version on: what they eat food by food, cailloux spent on their meals, pets from their owner and from others, who cares for them, baths, medicine, sick mornings, hunger alerts, days frozen, each game played and won, gifts, forages and finds, visits made, confessions, and the cailloux they earn their owner.

## 8.25.0 — 2026-11-26

- Plynling badges become tiered ladders, Bronze to Diamant, like the member badges: Longévité, Joueur, Champion, Voyageur, Hôte, Gourmand, Pot de colle, Chouchou du village, Entraînement, Niveau and Athlète. Badges already earned keep their place as tiers; the tiers a Plynling already qualifies for are awarded within the hour.
- Two new one-time badges: « Guéri » (first recovery) and « Coquet » (three accessories worn at once).
- A Plynling now counts the visits it receives, for the « Hôte » ladder (from this version on).
- `/plynling journal` shows each ladder at its highest tier with the progress toward the next one.
- Training and placing a level point can now earn badges, shown under the answer.
- The tombstone score thresholds are retuned for the new badges (180 / 890 / 2 620 / 5 050).

## 8.24.1 — 2026-11-26

- Ping-Qilin's gentleman outfit holds the cane on the left.

## 8.24.0 — 2026-11-26

- Ping-Qilin dresses up: every morning she puts on one of her outfits (thème, titre, accessories and aura from the best cosmetics), a different one each day, with a seasonal look in each season.
- Plynling visits offer « 💌 Lui avouer ses sentiments » more often: on 35 % of an eligible pair's days instead of 25 %.
- The lunettes en cœur now sit over the eyes on every species, adults and babies, instead of a row too high with the eyes peeking out below.

## 8.23.0 — 2026-11-26

- New owner tool `/debug affinity add`: moves two living Plynlings' affinity up or down to test bonds without waiting for visits; a bond it changes is journalled but earns no score or badge. The affinity view is now `/debug affinity show`.

## 8.22.1 — 2026-11-25

- New colours, picked for free in the wardrobe: the tulipe (jaune, violette, blanche), the glace (chocolat, vanille, pistache), the sucette (bleue, verte, arc-en-ciel), the lanterne (rouge, bleue), the bonnet de nuit (rouge, vert), the lunettes en cœur (rouges, violettes), the nœud papillon (noir, rouge, bordeaux), the haut-de-forme's ribbon (noir, bleu, violet) and the kanzashi (rouge, indigo, glycine).
- The éventail comes in glycine too, and the winter set (bonnet, moufles, écharpe) in pink and purple.

## 8.22.0 — 2026-11-25

- Eight cosmetics left the shop and are now crafted. New Ouvrages: the Chapeau-champignon, the Mouches aura, and the Plumes, Bonhomme de neige and Guirlande de fleurs cadres. New Chefs-d'œuvre: Le Gourmet, the Petite couronne and the Étoiles filantes aura. Copies you already own stay yours.
- The Couronne de fleurs cadre is now called Guirlande de fleurs, so it no longer shares a name with the accessory.
- The Fabrication tab's overview gives way to a picked recipe, and an owned recipe is just ticked.

## 8.21.1 — 2026-11-25

- Pixel icons for the cosmetics that still showed an emoji: the Rivière and Sous-bois themes, seven accessories and eleven grave frames, and for every tier of the Mécène badge.

## 8.21.0 — 2026-11-25

- New in the weekly rotation: a bonnet de nuit and a lollipop (commun); a mushroom hat, a little teddy bear, heart-shaped glasses and two auras, Petits cœurs and Gouttes de pluie (peu commun); a pirate eye patch (rare); a floating halo (légendaire).
- They join the Ciel de nuit, Jour de fête, Cœur de la Lisière, Tout doux, Au fil de la Sommeille and Chasse au trésor collections; the halo is a hat and joins none.

## 8.20.0 — 2026-11-25

- New cosmetic collection, Soleil-Levant, all in the weekly rotation: an onigiri, a sugegasa and Le Zen (commun); a kanzashi pin, a folding fan in red, indigo or sakura, the Jardin de bambou thème and the Bambous cadre (peu commun); a chapeau chinois, Le Sensei and the Torii thème (rare); a katana and the Carpes koï aura (épique).
- `/inventory view`'s wardrobe is now two pages (thèmes, titres and auras; accessoires and cadres with the collections), so a full wardrobe keeps its names.

## 8.19.0 — 2026-11-25

- Cosmetics have six rarities: commun, peu commun, rare, the new épique (3 600 cailloux), légendaire and the new mythique, which is never sold.
- Every Chef-d'œuvre is mythique and every Ouvrage peu commun; seasonal and crafted cosmetics no longer read « commun ».
- Seasonal cosmetics cost their rarity: seasonal titles and accessories are now peu commun (1 200), seasonal thèmes, auras and the cadre stay rare (2 400).
- Re-tiered: Aurore boréale, Le Sage, L'Immortel and the Lanternes cadre are épique; the ballon is peu commun.
- Chefs-d'œuvre cost 200, 300 or 400 cailloux by how long their hunt takes.
- The shop shows one rotating aura a week instead of both.
- The shop and the item view name the rarity of seasonal and crafted cosmetics too.
- Cosmetic collections: 14 themed groups (Grand-Froid, Grandes Vacances, Cour royale…); `/inventory view`'s wardrobe page shows how many pieces of each you own.
- Fixed `/inventory view`'s wardrobe page failing for someone owning many cosmetics: a long list continues in a « (suite) » field, and a very large wardrobe shows only the icons.
- Two cosmetics of every kind but auras are always on sale: new basics Ciel (thème), Le Gentil (titre), a cup of coffee (accessoire) and Pâquerettes (cadre).
- New in the weekly rotation: Le Studieux, round glasses and the Mouches aura (commun); a bow tie, Le Distingué, the Roses rouges cadre and the Confettis aura (peu commun); a monocle and the Velours thème (rare); a walking cane and the Éclairs aura (épique); Le Magnifique and the Étoiles filantes aura (légendaire).
- New Chef-d'œuvre: a pocket watch, crafted from Puits treasures.
- The baguette magique is retired: each copy is refunded 2 400 cailloux and taken off any Plynling wearing it.
- The Grand Illusionniste collection is now Gentleman, joined by the bow tie, monocle, cane, pocket watch and more.
- The card says « Entouré d'éclairs », not « de éclairs ».

## 8.18.1 — 2026-11-25

- Cosmetics screen: more room between blocks, and the shop and recipes are listed by type (thème, titre, accessoire, aura, cadre).
- Wardrobe: each slot says in a few words what it does, and the accessory pickers are spaced apart.
- A small green check replaces ✅ for what you own or can craft.
- Long cosmetic lists page with « ◀ » / « ▶ » inside one dropdown instead of splitting into several.

## 8.18.0 — 2026-11-25

- Ready for more than one server: home-only people and in-jokes stay on the home server, and `/shame`'s built-in voters only vote there.
- Silence mode is now per server.
- `/config setup`: a guided setup, page by page (channels, roles, then a summary).
- `/config show` opens with a health check: what she can't do in each channel, and what isn't set yet.
- A hello card when she joins a new server, pointing to the setup and a new guide page on inviting her.
- The welcome rush limit is counted per server.
- `/config feature enable|disable`: the morning hello (and `/shoutout`), her ambient life, the weekend poll, Quokka's visits, the voice spectator and the member welcome can be switched on or off per server. All on at home as before; elsewhere only the welcome until staff turn the rest on (also on a new page of `/config setup`).
- The main and idle channels can be set on any server; `/config show` lists the features and warns when one needs a main channel.

## 8.17.0 — 2026-11-24

- Three seasonal auras in the cosmetics shop, each on sale in its season: Lucioles d'été (summer), Feuilles mortes (autumn) and Flocons (winter), beside Pétales for spring.

## 8.16.2 — 2026-11-24

- The Coprin's falling drop is black ink now, like its melting rim.

## 8.16.1 — 2026-11-24

- Event cards and the end of a visit show Plynlings wearing their accessories and aura.

## 8.16.0 — 2026-11-24

- A Plynling can wear a third accessory. Held items still take one hand each: with both hands full,
  a new one replaces the item in its hand.

## 8.15.0 — 2026-11-24

- A Plynling can wear two accessories at once, from different categories; a clash replaces the other
  item, and the wardrobe says what was replaced or moved.
- Sides: the nœud and flower go on either side of the head, and held items in either hand.
- The colour, place or side picked for an accessory is remembered per Plynling and restored when it is worn again.
- Dressed pictures are now drawn by the bot on the card, the wardrobe, games, journal, visits, posts
  and the Plynlings leaderboard.

## 8.14.1 — 2026-11-24

- The help cards of `/plynling`, `/minecraft` and `/report` now link to their page of the online guide.

## 8.14.0 — 2026-11-24

- `/bribe shame` can now erase a « Le Banni » ban vote too. A vote bought back today frees one of
  today's two vote slots against that person.

## 8.13.3 — 2026-11-24

- The Plynling starvation warning DM now comes 12 hours before death instead of 3 (still at
  23:00 the evening before when it would land at night).

## 8.13.2 — 2026-11-24

- `/help` gains a « 📖 Guide complet » button opening the full user guide online: a French website
  with a page per topic, search, and room to explain how everything works.

## 8.13.1 — 2026-11-24

- On start, the bot deletes its own outdated icon emojis (earlier drawings, retired items), so its
  emoji list holds only the icons in use.

## 8.13.0 — 2026-11-24

- `/quiz leaderboard` now shows each player's average time to a winning answer ("moy.") on every
  period, next to the all-time record.

## 8.12.0 — 2026-11-24

- Plynlings now earn a hidden score from everything they do and everything done for them: meals
  (finer food counts more), pets, baths, games, visits, forage, training and its levels, events seen
  through, collections, cosmetics, badges, growing up, bonds formed (rivals included) and mornings
  started well kept.
- `/leaderboard` gains a **Plynlings** view ranking every Plynling by that score, each shown as
  itself, or under its memorial once gone; the view buttons now sit on two rows.
- A Plynling's memorial now follows how well it was looked after over its life rather than its age
  alone. Plynlings already in the graveyard get a score rebuilt from their history and never a
  plainer memorial than before.

## 8.11.0 — 2026-11-24

- New owner tool `/debug affinity`: a Plynling's raw affinity with each Plynling it has met, its
  hidden compatibility and where that draws the pair.

## 8.10.2 — 2026-11-24

- The « Vivants » / « Disparus » tabs on `/plynling relations` lose their emoji.

## 8.10.1 — 2026-11-24

- `/inventory collection` breathes more: space between sets, a completed set keeps a progress bar
  toward its next turn-in, items no longer in hand show ×0, and « Déposer » only appears when a
  turn-in is possible.

## 8.10.0 — 2026-11-24

- `/plynling play` has four new quick games, all played with buttons: le sac de cailloux (higher or
  lower), mémoire (repeat four mushrooms in order), le dernier caillou (whoever takes the last
  pebble wins) and la chasse au trésor (find the buried acorn with hot and cold hints).
- Plus ou moins moved from `/plynling play` to `/arcade guess`: six tries instead of seven, with an
  optional stake that pays back ×1.4 when the number is found.

## 8.9.1 — 2026-11-24

- `/plynling relations` lists the living ones by default, highest affinity first; a « 🪦 Disparus »
  button shows the dead ones.

## 8.9.0 — 2026-11-24

- A rare easter egg on her commands.
- The Monday « Grosse tête de la semaine » announcement is posted in the bots channel instead of the
  quiz channel.
- SYNCS reacts to chat messages with an emote half as often, and joins in on other people's reactions
  half as often.

## 8.8.0 — 2026-11-23

- The Citrouilles grave frame is gone from the game. Each copy owned is refunded 2 400 cailloux, and
  graves that wore it no longer have a frame.

## 8.7.0 — 2026-11-23

- Plynlings have five body stats from the ado stage on: Force, Agilité, Endurance, Intelligence and Vitesse.
- New `/plynling train`: a quick drill that spends Énergie (refills over 24 h) for XP, and rarely a permanent +1.
- Plynlings level up to 100; each level gives a point their owner places in a body stat. A new level is announced in the channel.
- The Plynling card shows its level and Énergie, and « Personnalité » breaks down the body stats and offers the owner the buttons to place points.

## 8.6.0 — 2026-11-23

- A fifth cosmetic slot, the **aura**: an animated effect drawn around the Plynling on its picture, worn
  together with its accessory. It shows on the card, in the try-on, in games, the journal and announcements.
- Three auras: **Scintillements** (twinkling stars) and **Bulles** (soap bubbles) in the weekly shop, and
  **Pétales** (falling petals), a *Chef-d'œuvre* crafted from spring flowers — craftable from spring.
- The card says what aura a Plynling wears, under its accessory. An aura doesn't show while a Plynling is
  sick or frozen, and the try-on says so.
- The Garde-robe has an « Aura » tab, between Accessoire and Cadre.
- The « Aura dorée » grave frame is now called « Halo doré », so it isn't mistaken for an aura. Owned
  copies keep working.
- 14 new titles: Grognon, Câlin, Distrait, Bavard, Timide, Fripon and Immortel in the weekly shop;
  Frileux (winter) and Bronzé (summer) as seasonal ones; Sommeillant, Mouillé and Puisatier as
  *Ouvrages* from the place each is named after; Mycologue and Entomologiste as *Chefs-d'œuvre*.
- 10 new grave frames: Plumes, Nuages, Coquillages, Bulles de savon, Cœurs and Notes de musique in the
  weekly shop; Citrouilles (autumn) and Bonhomme de neige (winter) as seasonal ones; Mousse and Roseaux
  as *Ouvrages*.
- 4 new accessories, drawn on the Plynling: a straw hat (summer), a bonnet in red, blue or green
  (winter), a little lantern (autumn, which had no accessory) and a flower crown, an *Ouvrage* made in
  spring.
- The Fabrication tab has one list for the *Ouvrages* and one for the *Chefs-d'œuvre*, and a Garde-robe
  slot holding more than 24 items is split into two lists.

## 8.5.1 — 2026-11-23

- The Mycène, the Girolle and the Coprin no longer have sparkles around them, a leftover from when
  some species were rarer than others.

## 8.5.0 — 2026-11-23

- Accessories are now drawn on the Plynling's own picture — on its card, in the cosmetics try-on, in
  games, the journal and announcements — in every mood, for every species and baby.
- Some accessories come in colours (nœud, fleur, écharpe, casquette, ballon, moufles) or can sit higher
  or lower at the neck (écharpe, collier, médaillon): pick it for free in the Garde-robe, under the
  worn accessory.
- An adult wearing a hat is shown a little smaller, so the hat fits above its cap.
- The sac à dos and the casque audio are retired: every copy was refunded 1 200 cailloux and taken off.
  This week's accessory selection in the shop is drawn again from the smaller list.
- `/plynling forage` takes an optional place in the village — la Sommeille, la Lisière, les Mouilles, le
  Communal, la place du Puits — and most finds then come from there. Without one, the find is the same as
  before and the reply says where the Plynling went. Each place has its own lines.
- The typed shortcut takes a place too (`;forage riviere`, `;pl forage marais`); an unknown place lists them.
- Crafting has two tiers: eight new *Ouvrages* made from common duplicates of one place, and ten
  *Chefs-d'œuvre* (the eight existing recipes, retuned so each is reachable, plus two new ones).
- Some recipes take « any common mushrooms » (or nature finds); crafting uses your biggest piles first.
- Every recipe ingredient says where it is found (place, rarity, season), and so does each collection page.
- A forage that gives you the last ingredient of a recipe says so.
- Cosmetics now live on one screen with three tabs — Garde-robe, Boutique, Fabrication — opened by
  `/inventory cosmetics` (on the shop) or `/plynling wardrobe` (on the wardrobe). `/inventory craft` is gone:
  crafting is the third tab.
- Picking a cosmetic in the shop or the recipes tries it on your Plynling's real card before you pay:
  its colours, banner, title and accessory change in the preview, and a cadre shows on its future grave.
- « Acheter et porter » and « Fabriquer et porter » put the new cosmetic on straight away; an owned one
  gets a « Porter » button.
- A recipe now names exactly what is missing (« Il te manque : 2 × Améthyste, 1 × Opale »).
- The cosmetics screen also opens without a Plynling: the shop and crafting work, there's just nothing to try on.

## 8.3.0 — 2026-11-23

- Plynling event stories now end on faces that match the outcome: happy, sad or angry, instead of always calm.
- Event stories show each Plynling at the age it was when the event happened, even when paged back much later.
- The Plynling personality card's « État » list shows what each modifier does next to when it expires.

## 8.2.10 — 2026-11-23

- Eighteen new Plynling events that can follow a visit: one for each kind of bond (couples, enemies, rivals, friends, best friends, acquaintances) and twelve that fit any pair.
- Each of these waits a week before it can come back for the same Plynling.

## 8.2.9 — 2026-11-23

- Eight more Plynling visit scenes: one only rivals can draw, a dawn scene, a night walk to a secret spot, a scene of their own for teens and one for adults, and three everyday village scenes.
- Visits at night and at dawn, and visits between rivals, repeat less often.

## 8.2.8 — 2026-11-23

- Eight new Plynling visit scenes, written for one bond each: four only couples can draw (tender, from a dark walk home to babies being written into the register) and four only enemies can draw (squabbles that end in a moment's truce).
- Couples and enemies now have a scene of their own at night, and elder and baby couples one each.

## 8.2.7 — 2026-11-23

- The moves of pierre-papier-ciseaux (duels and Plynlings), cache-cache, Puissance 4 and the quote game are now blurple, like every other choice.
- In Morpion, the open squares are now the blurple ones.
- « Déposer la collection » is now blurple; the green button is the confirmation after it.
- The « Annuler » under a reminder set from chat is now red.

## 8.2.6 — 2026-11-23

- A Plynling visit's choices are now blurple, with « 💌 » in green as the special move.
- « Créer une session » on polls and « Événement » on the Plynling card are now blurple, like the other buttons that start something.
- Blackjack's « Doubler » is now red, like the other risky moves.

## 8.2.5 — 2026-11-23

- A Plynling visit's choice buttons (the visitor's options and the host's reactions) are green again, like the old « Accueillir », so the invited owner sees it is their turn.

## 8.2.4 — 2026-11-23

- `/daily` (and `;daily`) now opens on lines of her own for her creator, for Tata, and for a `/bribe` chouchou, and has 30 more lines for everyone else.

## 8.2.3 — 2026-11-23

- `/inventory shop` and `/inventory cosmetics` now confirm every purchase that goes through in its own private message, so the receipt (and a pack's finds) stays visible after the next click.
- Collection packs bought five at a time are 10 % off, like the shop's other items.

## 8.2.2 — 2026-11-23

- Under SYNCS's morning hello, a question, a bit of news or a one-word reply now gets her usual answer to it instead of a generic line about the hello.
- Greeting SYNCS back under her morning hello gets one of her morning bonjour lines; her family and her paid chouchou each get their own. Anywhere else, a greeting gets her usual greetings, and in a reply the owner now gets the owner's greetings too.

## 8.2.1 — 2026-11-23

- Answering SYNCS's morning hello no longer always gets « bonjour » back: she greets you back only when you greeted her (by day), and answers anything else without a hello.

## 8.2.0 — 2026-11-19

- Plynling visits are played instead of told: a scene set in the village (20 of them), where the visitor's owner picks what their Plynling does and the host's owner picks how theirs reacts — that pick is accepting the visit. The whole visit is one message, from the first choice to the ending.
- How a visit goes now depends on the choices too: each one suits some characters better than others, and the other Plynling's character judges it. Luck still plays its part, and nothing on the buttons gives the odds away.
- Confessions are no longer automatic: a boy and a girl who are very close are sometimes offered « 💌 Lui avouer ses sentiments », a confession scene of its own, and the other's answer. After a refusal, on a visit or in the village, the pair cannot confess again for three days.
- Visiting SYNCS's Plynling: you pick, and she chooses its reaction from its character.
- The visit conversations and their ◀ ▶ story pages are gone for new visits; stories already posted keep paging, and a knock left open from before this version closes as expired.

## 8.1.0 — 2026-11-19

- A session asked for in chat now reads its places (« à 5 joueurs »), its length (« pendant 3h », « de 21h à 23h »), « every week » (« tous les samedis ») and its kind (film, outing), and her offer says what she read.
- Session names read from chat are cleaner (« pour jouer à Valo » → « Valo », « escape game » stays whole) and start with a capital.
- Polls asked in chat read more questions: a choice (« si on joue à Valo ou LoL » → Valo / LoL), « est-ce que », « à quoi », « qui sera là » (Présent / Absent), a question after a colon, and « oui ou non ».

## 8.0.1 — 2026-11-19

- Asking her in chat for a poll « pour savoir qui… / si… » now fills in the question as its title and, when the question says how to answer, its options (« Participe » / « Ne participe pas », « Oui » / « Non »…).

## 8.0.0 — 2026-11-19

- The last hand-written Plynling events (asks, moments, growing up, mental breaks) now live in story files; nothing changes in play.

## 7.74.2 — 2026-11-19

- 30 new Plynling events set in the village of Humeval: 15 for bébés, at the Lisière and on their
  first trips to the hamlet, and 15 for ados, at the Maison des Pousses. They replace the old bébé and
  ado events, which are no longer drawn (two stay, whose stories carry on into adulthood).
- 54 new village events for adultes and anciens: 30 for both, 10 for adultes only, 10 for anciens
  only, and 4 that only come in their season (the spring fair, the harvest, the autumn count, the
  longest night). Anciens also meet the adulte events. They replace the old adulte and ancien events;
  the ones where a Plynling asks another (a declaration, a challenge, a pact, making peace, becoming
  friends, sharing a secret) stay, at every age. The events nothing could bring any more are gone
  for good; old journal lines keep their titles.
- Choices that go against a Plynling's nature cost stress again in the village events (a shy one
  singing at the inn, a lazy one at the harvest), and a few restful ones take some away. The choice
  line now shows the relief (😌 −20 stress), and a mental break shows the habit a choice would leave.
- The mental breaks, the life moments (growing up, falling sick, after a visit) and the events where
  a Plynling asks another now all happen in the village too, with its people.
- Some of them remember what a Plynling did as a child: an extra line, or a choice that only
  appears for those who did it.
- Some choices are remembered by a villager, a few events come back for a second step the next day,
  and two can only happen once in a Plynling's life.

## 7.74.1 — 2026-11-18

- Asking SYNCS by name or by tag to bring back a poll, a session or a giveaway (« syncs remonte le
  sondage ») now reposts the newest open one in that channel, as replying under the card already did.
- « syncs remonte tous les sondages » (or « les sessions », « remonte tout ») brings back every open
  one in that channel, in their original order.
- She reads a few more ways of asking for a repost (« re-poste », « rebalance », « redescends »,
  « reup », « remets le vote »), and no longer mistakes « remets ton vote » or « je suis perdu avec
  ce sondage » for one.

## 7.74.0 — 2026-11-18

- Plynling events can now be written as story files: short events with real choices, and rarer long
  ones over several days that end with a title or a keepsake.
- Under each choice, a stakes line shows what it costs and what it brings; some choices keep a surprise,
  and a choice the Plynling cannot take yet shows greyed out with what it needs. Buttons carry only a
  trait icon, on the choices that need that trait.
- A title earned shows after the Plynling's name on its card and is announced next to the story;
  « Personnalité » gains an « Histoire » field with titles, keepsakes and memories.
- The welcome of a newly adopted Plynling is the first story: three days of arriving in the village.

## 7.73.0 — 2026-11-18

- Collection packs in `/inventory shop` now cost 150 cailloux (was 60).
- A lottery week nobody bought a ticket for is never drawn and posts nothing.
- The jar's rewards are now double `/daily`, a feast for the Plynlings and a giveaway: the quiz day is gone.
- The jar's unlocks, and its giveaway, are announced in the bots channel instead of the main channel.
- Only cailloux given to the jar count toward the Mécène badge and the Mécènes leaderboard now; what
  was already counted stays.
- New Mécène tiers: 500, 5 000, 15 000, 50 000 and 100 000 cailloux.

## 7.72.0 — 2026-11-18

- `/work` grace: once a day, a shift asked for up to 5 minutes before the cooldown ends is paid anyway,
  with a pout from SYNCS.

## 7.71.0 — 2026-11-18

- `/jar give` and `/jar status`: a shared jar of cailloux for the server. Each goal reached unlocks the next
  reward for everyone, in turn: double `/daily` for a day, a quiz day, a truffle for every living Plynling,
  and a cailloux giveaway. Cailloux given count toward the Mécène badge.
- `/arcade lottery`: a weekly lottery, 20 cailloux a ticket, drawn on Sunday at 21:00 in the bots channel.
  The winner takes 75 % of the pot; SYNCS holds a free ticket of her own, and if it wins the pot is burned.
- Giveaways can now pay cailloux to their winners.

## 7.70.0 — 2026-11-18

- `/bribe favourite`: pay to be her chouchou for 24 h: warm answers when you tag or reply to her,
  and warm reactions (an insult still gets roasted).
- `/bribe shame`: erase one of your `/shame` hits (not ban votes). A bribe costs 100 cailloux, doubled
  by each bribe already paid that week.
- `/shoutout bid` and `/shoutout status`: an auction for a dedication in tomorrow's morning hello; bids
  close at 20:00 and an outbid bid is refunded at once. The dedication either replaces the hello line
  or follows the usual hello as a closing big-up.
- Bribes and posted dedications count toward the « Mécène » badge and `/leaderboard`'s Mécènes view.

## 7.69.0 — 2026-11-18

- `/debug react`: makes her react to any message, by link, or take her reaction back.

## 7.68.0 — 2026-11-18

- `/pay`: give cailloux to someone, up to 2 000 a day. A 10 % tax is added on top, paid by the giver,
  and disappears.
- Collection packs in `/inventory shop`: three random collectibles for 60 cailloux, opened on the spot.
- New « Mécène » badge, for cailloux spent in the shop, on packs, meals, medicine, cosmetics,
  crafting and the `/pay` tax (not the arcade).
- `/leaderboard` has a fifth view, « Mécènes », ranking who spent the most (all time, 30 or 7 days).
- A member with no XP yet shows as « non classé » on `/level` instead of last.

## 7.67.0 — 2026-11-18

- `/debug heal`: puts a living Plynling back on its feet in one go (needs full, cured, no stress),
  for testing or to undo a bug.
- `/debug help` is now owner-only, like the tools it describes; it left `/help`.

## 7.66.1 — 2026-11-17

- Messages to pass on read more ways: « préviens @someone que… », « rappelle à @someone que… », « dis à
  @someone de venir », « souhaite bonne nuit / un bon anniversaire à @someone », « dis merci à @someone ».
- Invitations misfire less: « je t'invite à voter » urges, « t'invites qui ? » asks. « viens en vocal »
  and « on t'a pas invitée ? » are read.
- What is said about her misfires less: talk about her ship results is no longer taken for her love
  life, and a dig needs to be about her, not about a game that annoys someone.

## 7.66.0 — 2026-11-17

- She passes messages on: « syncs, dis à @someone que… » or « dis bonjour à @someone » gets delivered,
  pinging only that person. Insults she refuses to carry.
- Invitations get their own answers: « je t'invite », « viens jouer avec nous », and the opposite,
  « on t'invite pas ».
- Her name said in passing is read more closely: someone defending her, ship talk about her, a dig
  behind her back (« à côté de la plaque », « trop présente »), and the owner announcing tests or an
  update each get their own reply.
- « Où es-tu ? » is answered like « t'es où ? », and « good bit », « nice one », « bien trouvé » or
  « je préfère cette réponse » count as kind words.

## 7.65.2 — 2026-11-17

- Requests read in chat keep what was asked: a reminder keeps everything after « rappelle-moi de » (« me coucher », « faire la vaisselle », « rappeler Paul »), and a session title keeps a capitalised article (« Les Sims », « A Way Out »).

## 7.65.1 — 2026-11-17

- Reminders asked in chat keep a negation: « rappelle-moi de pas … » no longer drops the « pas ».

## 7.65.0 — 2026-11-17

- `/report help` and `/debug help`: private guides for the staff, saying what each report shows and
  what each owner tool does.

## 7.64.0 — 2026-11-17

- Asking SYNCS to set something up now does it instead of pointing at the command. « syncs, organise un
  Valorant samedi 21h » gets a « Préparer la session » button that opens the private preview with the
  name and time filled in; a call for tonight gets « Lancer l'appel »; « fais un sondage : pizza, sushi
  ou kebab » gets « Préparer le vote » with the options filled in. Only whoever asked can press them,
  for an hour.
- « rappelle-moi demain 9h de… » saves the reminder at once, with an « Annuler » button; « fais 3
  équipes équilibrées » deals the teams in your voice channel.
- She understands more ways of asking: « lance un among us demain », « on se fait un lol vendredi 21h ? »,
  « fais-moi penser à… », and her name without a comma (« syncs organise un valo samedi 21h »), while
  « syncs organise les sessions » is still just something said about her.
- The vote wizard's « Tout reprendre » now keeps the options already typed.

## 7.63.0 — 2026-11-17

- SYNCS counts every text channel's messages, history included, and celebrates the 1 000th,
  10 000th, 100 000th, then every 100 000th message by replying to it. Deleted messages are taken
  off the count. Only milestones reached from now on are announced.
- `/debug milestones` (owner): the current channel's count, the milestones it reached and who
  reached them, 20 a page with buttons to browse the older ones.

## 7.62.0 — 2026-11-17

- Edit or delete a message SYNCS just answered and she notices: she strikes her reply through and
  gets suspicious, sulks if it was made mean, or says she already read the first version. Typo
  fixes don't count.

## 7.61.0 — 2026-11-17

- Replying to one of SYNCS's messages hours or days later: now and then she notices, and remembers
  when she wrote it (« hier », « il y a 3 jours »…).
- 52 new `/work` jobs.

## 7.60.0 — 2026-11-17

- Someone greeting SYNCS after three weeks or more away is welcomed back: she's glad to see them,
  or pretends not to be and fails.

## 7.59.7 — 2026-11-17

- SYNCS's greetings and goodbyes now know the week: now and then a Monday-morning groan, a
  « bon week-end » on Friday evening, weekend and Saturday-night lines, and « demain c'est lundi »
  on Sunday evening.

## 7.59.6 — 2026-11-17

- SYNCS's goodbyes follow the clock too: « bonne journée » by day, « bonne soirée » and « à demain »
  in the evening, on Discord and in Minecraft.
- A « bonne nuit » in broad daylight (8:00–18:00) gets teased as a nap.

## 7.59.5 — 2026-11-17

- A Plynling visit invitation now stays open for two hours instead of one.

## 7.59.4 — 2026-11-17

- SYNCS now says « bonjour » by day and « bonsoir » in the evening (Paris time) when she greets
  people, logs into Minecraft, waves there, answers for an absent owner or wakes after a power cut.

## 7.59.3 — 2026-11-17

- `/daily` (and `;daily`) now opens with a short line from SYNCS above the streak and the reward.

## 7.59.2 — 2026-11-17

- The `/work` reminder DM has many more lines, so it repeats itself less.

## 7.59.1 — 2026-11-16

- The « Assiduité » badge has its own icon: a flame, on each tier's shield.

## 7.59.0 — 2026-11-16

- New `/daily` (and `;daily`): a daily reward that grows with each day in a row, up to 100
  cailloux, with a growing chance of an item; missing a day starts the streak over, unless the
  bot was offline for 3 hours or more that day.
- New « Assiduité » badge for your best streak: 7, 30, 100, 200 and 365 days.

## 7.58.3 — 2026-11-16

- Dates in the reports, `/tonight` and a few staff cards always read dd/mm, whatever the
  machine's regional settings.

## 7.58.2 — 2026-11-16

- Plynlings fall in love sooner: good visits bring them a little closer, and a refused confession
  hurts less (−25 affinity instead of −40).

## 7.58.1 — 2026-11-16

- A Plynling's hunger now takes 3 days to empty instead of 2, so an unfed one lives a day longer.

## 7.58.0 — 2026-11-16

- `/balance` has a 🔔 button that switches on a DM telling you when your next `/work` is ready
  (once per shift); the `/work` reply points to it while it's off.

## 7.57.9 — 2026-11-10

- Plynlings: the arrival storyline is rewritten as a short, cosy three-day welcome. Still not played.

## 7.57.8 — 2026-11-07

- Her 3 a.m. bedtime scolding now only answers people who reply to her night line, not anyone
  chatting in the main channel at night.

## 7.57.7 — 2026-11-05

- Level-up cards now go out while she's silenced.

## 7.57.6 — 2026-11-04

- `/rate` has opinions on a few more things: her hardware, mushrooms of every kind, and energy drinks.

## 7.57.5 — 2026-11-04

- `/rate` now has a real opinion on about fifty more things instead of a computed score, and it counts when she's asked to choose between two things.
- `/ship` now has its own verdicts for a few famous pairs and characters, with a meter that matches. A known pair typed whole in the first option is read as that pair.
- `/rate` and `/ship` read subjects better: typos, stretched letters and « cet », « mon »… no longer hide a name, and game or film titles that merely contain one no longer get its verdict.

## 7.57.4 — 2026-11-02

- `/report community` and the server admin's digest now show each of the most active's share of the total, overall, in writing and in voice.

## 7.57.3 — 2026-11-02

- `/report community` now ranks the most active three ways: all XP, in writing and in voice, so a very active writer no longer hides behind long calls. Works on past months too. The server admin's digest names who leads in each.

## 7.57.2 — 2026-11-02

- Reports: the daily charts no longer add the last two days of a 31-day month together, which drew a surge that never happened.
- Reports: emotes and commands nobody used in the period now read « Pas utilisées », not « Jamais utilisées ». The busiest weekday is now per occurrence of that weekday. Other bots' reactions no longer count as emote use.
- Silent channels and unused voice rooms now only list channels that members can use, so read-only and staff channels stay out.
- `/report sleeping` lists the most recent silences first and groups the members who were never active.
- The server admin's digest: the sleeper alert now counts only new silences, the departures alert needs at least two, and a month with hours in voice but no session is now flagged. « Ça se calme » ignores people who barely posted.

## 7.57.1 — 2026-11-02

- Plynlings: the first storyline, a new Plynling's arrival at the edge of the village, is written. Not played yet.

## 7.57.0 — 2026-11-02

- Chat: only insults and empty messages wear SYNCS's patience now. Real questions and thanks no longer end a conversation, and she always warns before ending one.
- Chat: she pouts and holds a grudge more often, and quotes the count less.
- Chat: she answers more of what she's told: « c'est quoi ton problème », « c'est mal me connaître », « je te retourne le compliment », being called a machine, and a few more.

## 7.56.0 — 2026-11-02

- New `/report incidents` for staff, also in the owner's monthly digest: failed buttons and forms, answers later than Discord's 3 seconds, logged errors, a locked database, lost connections and restarts.
- `/report commands` now shows how many different people use each command, and how many were already there the period before. No names.
- `/report syncs` now keeps her database size, free disk, memory and power problems day by day, and warns when the disk is filling.
- Reports mark a month that was only partly counted, and compare trends per counted day, so a short first month no longer makes the next one look like growth.
- The uptime now says how many days it covers.
- `/report commands` leaves `/debug` out of the rankings and lists the members' unused commands before the staff's.
- `/report minecraft`: « Champs » is now « Cultures récoltées », which is what it counts.

## 7.55.2 — 2026-10-29

- Plynlings: groundwork for the coming storylines (story files and their checks). Nothing changes in play yet.

## 7.55.1 — 2026-10-29

- Internal: the remaining source files over 40 KB are split into smaller files by theme. No change in behaviour.

## 7.55.0 — 2026-10-28

- Plynlings: two things changing the same Plynling at once (two people feeding it, a meal during the hourly check)
  no longer lose one of them; the slower one is redone on fresh values. A meal paid for is always a meal eaten.
- Plynlings: `/plynling list` and the graveyard only read now, so they answer faster and never write.
- Plynlings: the once-a-day visit rule and the visit stories' ◀ ▶ survive an update; stories page back for 30 days.

## 7.54.1 — 2026-10-27

- Minecraft: she gathers stone like a player now, digging into one cliff face and taking everything within arm's
  reach instead of walking from one surface block to the next: about twice as fast. She stays clear of lava, water,
  falling gravel and caves under the ground, and never leaves a hole deeper than a step.

## 7.54.0 — 2026-10-27

- New `/confess`: an anonymous, numbered confession posted in the channel set with `/config confess-channel`. One every 10 minutes per person; only the owner can look up who wrote one (`/debug confession`).
- New free Steam games alert: every 3 hours she checks Steam for paid games at 100 % off and posts each new one in the channel set with `/config freegames-channel`.
- New owner-only `/debug delete`: paste a message link and she deletes that message, if it is one of hers.

## 7.53.1 — 2026-10-27

- The database switches to write-ahead logging, so reads no longer wait behind a write.

## 7.53.0 — 2026-10-27

- A session created from a poll signs up everyone who voted for its slot as « peut-être », already listed on the card. No DM.
- When a date poll closes on its own, the reply announcing the result carries a « Créer une session » button, so nobody has to scroll back to the card.
- `/vote create` takes `title` and `options` (« Valorant, Lethal Company, Among Us »): with both, the vote is published at once; with options alone, only the title is asked. A title given alone is now pre-filled in the form.
- Her weekend poll creates its session by itself when one evening wins alone with at least two votes: she organises it (staff can edit or cancel it), its voters are « peut-être », and she announces it with a link. On a tie she still leaves it to the voters, with the button.

## 7.52.3 — 2026-10-27

- `/schedule create` without a time opens the form at once: the name and the date (« samedi 21h », « demain ») in one go. The one-click times are still behind « Changer l'heure » on the preview; « Autre jour… » is gone, any other time is typed, and « Taper une date » there asks for the date alone.

## 7.52.2 — 2026-10-27

- Internal refactor: the largest source files are split into smaller files by theme. No change in behaviour.

## 7.52.1 — 2026-10-27

- Typed dates understand the way people write them in chat, in any order: « ajd 20h », « 20h ajd », « demain soir 9h », « samedi en huit », « ce week-end », « le 25 à 21h », « 25 déc », « 1er nov », « 21h moins le quart », « 9pm », « minuit », « dans 3 jours ». A session also takes « dans 1h ». This covers sessions, date poll slots and `/remindme`; a date it can't read is refused rather than guessed, with examples.

## 7.52.0 — 2026-10-27

- `/poll` is renamed `/when` (`/when create`, `/when list`, `/when delete`), so it no longer reads like a twin of `/vote`: `/when` picks a time slot, `/vote` picks between options. Polls already posted keep working.

## 7.51.0 — 2026-10-27

- The `/schedule create` wizard is shorter: tonight, tomorrow or the weekend in one click (« Autre jour… » to pick any other day, « Taper une date » to type it), then the name and an optional description, then a preview showing the real card. Category, places, duration, voice channel and « Chaque semaine » are picked on the preview, « Changer l'heure » goes back to the time without losing the rest, and « Publier » posts it.
- The preview warns when the session overlaps another one.
- The wizard starts from your last session's category, places, duration, voice channel and hour (forgotten on restart).
- A poll turned into a session goes through the same preview.
- Session cards show « Durée : » instead of a clock emoji; the « Peut-être » and « +1 h » buttons lost their emoji.

## 7.50.0 — 2026-10-27

- In Minecraft, « tu fais quoi ? » gets a real answer: the order she's on, or what she's doing on her own (her routine, tagging along, a fight, sleep), and `/minecraft status` shows her own life too.
- A free-time order (« quartier libre », « fais ta vie », « tu peux y aller ») ends whatever she was told to do and lets her go back to her own life at once. « t'es libre ce soir ? » is still just a question.
- She fetches things from the chests nearby (« ramène-moi du fer du coffre », « va chercher 20 pains dans le coffre ») and hands them over.
- She crafts on demand (« fabrique-moi une pioche en fer », « fais-moi 16 torches »): tools and weapons, a bow, a fishing rod, shears, planks, sticks, a crafting table, a chest, a furnace, torches and ladders. She cuts the wood and gathers the stone she's short of, and uses a nearby crafting table or sets down her own and takes it back after.
- `/report minecraft`: her playing time, orders, adventures and harvests over a period, compared with the one before; the owner's monthly digest gets a Minecraft part, left out for a month she didn't play.

## 7.49.0 — 2026-10-27

- Weekly sessions: `/schedule create weekly:True` repeats a session every week, same day and same time in Paris (it stays at the same hour across the changes of time). Each one is posted three days ahead as an ordinary session that can be edited or cancelled on its own, and « Arrêter la série » in « Gérer » stops it.
- `/schedule list` shows the weekly series, and her Wednesday weekend poll stands down when a weekly session falls that weekend.

## 7.48.0 — 2026-10-27

- `/schedule create` in one line: with `title` and `when` (« samedi 21h », « 25/12 20:30 », « demain », « ce soir », previewed as you type) the session is posted at once. New options: `category`, `places`, `duration`, `voice` and `description`; the card and the reminder show them, and the native event uses the voice channel as its location.
- A session has a length (15 min to 6 h, 2 h by default): the card turns « terminée », the roll call and the recap follow it. The edit form takes the length and the description, and its date and time are one « Quand » field.
- The wizards' day lists end with « Autre date… », for any date in the next 90 days.
- `/poll create` takes its slots typed in one go (« ven 21h, sam 21h, dim 18h »), and a slot it can't read is named back; the wizard's review step can remove a slot. `/vote create` takes its options one per line in a single form.
- Polls and votes take a length (1 hour to 7 days), « un seul choix » and « anonyme » (counts only, never names, on the card, in `/report polls` and in her replies under the card).
- « Gérer » on a poll can rename it, extend it, and add or remove an option (with a confirmation when it has votes).
- Every poll and vote that closes on its own gets her reply under the card with the result, pinging its organiser only.
- « Créer une session » on a closed poll links the two: the card then leads to the session, and a second click is told it exists.
- Ids are autocompleted in `/schedule edit`, `/schedule cancel`, `/poll delete` and `/vote delete`.
- The organiser gets the reminder too.

## 7.47.0 — 2026-10-27

- New session and poll cards (Components V2): the organiser's avatar, the date, a fill bar for places, the roster; on polls a bar, a count and a percentage per option, the leader highlighted, the voter count and when it closes. Older cards are converted the next time they change.
- « Gérer » on a card opens a private panel for its organiser and staff: on a session Modifier, Annuler, Republier, remove the Discord event; on a poll Clôturer. The public card keeps only what everyone uses.
- « Mes votes » on a poll shows what you picked.

## 7.46.0 — 2026-10-27

- Two people clicking for the last place can no longer both get it, a vote can no longer land after the close, and a double click never fails.
- Answers close when a session starts or is cancelled, instead of up to five minutes later. Clicking the answer you already gave says so.
- A card that can't be posted no longer leaves a session or a poll behind, and the reply names the missing permission. A double click on « Terminer » publishes once.
- Edits: a cancelled session can't be edited, the number of places follows one rule at creation and at edit (empty or 0 for unlimited, otherwise 2 to 67) and can't drop below the people already signed up, and a moved session can't freeze on its old state.
- Cancelling a session asks for confirmation first.
- Reminders go out from 35 down to 5 minutes before the start, so one missed while she was down still arrives, and they link to the card.
- Wizard drafts expire after 30 minutes untouched; the session wizard carries exact instants, so a time near a change of time can't shift.
- Poll and vote titles and options are shown as typed, never as formatting.

## 7.45.0 — 2026-10-27

- In Minecraft she gathers more: gravel, clay, redstone, lapis, emeralds, Nether quartz, granite, diorite and andesite, and red sand counts as sand. For clay, redstone and lapis she breaks just enough blocks for the count asked, not one block per piece.
- She hands over, counts and is asked about more things: torches, sticks, wool, leather, string, feathers, bones, gunpowder, flint, ender pearls, saplings, shears, hoes, buckets, glass, eggs, slime balls, blaze rods, paper, books, beds, saddles, compasses, maps and ink, plus the new materials.
- She cooks clay into bricks and logs into charcoal (« fais des briques », « fais du charbon de bois »).
- Armour pieces count as her armour (« mets ton casque », « enlève tes bottes »), « lève-toi » and « debout » get her up, and she understands « tonds les moutons », « fais le guet », « lance ta ligne », « à genoux », « on est où ? », « tu connais le chemin de la base ? », « timer 10 », « fais un feu de camp », « range le campement » and « go to bed ».
- « réveille-moi à 20h » no longer sets a 20-hour timer, « suis-moi, on va à la mine » has her follow instead of walking off alone, and « t'as vu ma pioche ? », « t'aimes pêcher ? » or « t'as cuit la viande ? » are no longer taken as orders.
- In Minecraft, « syncs reviens » brings her back instead of saving a place, and words like « jardin », « entre » or « coucher » no longer start a farm, a walk home or a sit.
- She reads more ways of asking: « grouille », « t'arrives ? », « viens à la base », « attends-moi à la mine », « tue les zombies », « fais-moi du bois », « syncs du bois », « 2 stacks de bois » (a full stack now, not 2 logs), « bûcheronne », « t'aurais pas du pain ? », « donne-moi un truc à manger », « a+ », « bonne soirée », « t'assures ».
- « ne me suis plus », « ne me protège plus » or « ne pêche plus » stop her; « lâche-moi » and « laisse-moi tranquille » too.
- She no longer takes talk for orders: « on a trouvé du fer », « je vais chercher du bois », « il reste du blé ? », « arrête de dire ça », « reste pas plantée là », « tu peux venir demain ? », « pourquoi tu me suis ? », « donne-moi ton avis ».
- « aide-moi à couper du bois » cuts wood instead of guarding, « va chercher du bois à la maison » fetches wood instead of walking home, and « donne-moi tout ton bois » hands over the wood, not everything.

## 7.44.0 — 2026-10-27

- A full session's waiting list is real now: when a place opens (someone leaves, or the organiser raises the cap), everyone on « Peut-être » gets a DM with the card's link, and the first click takes it.
- About an hour before a session that still has room, whoever is on « Peut-être » gets a DM asking them to pick a side (not while she's silenced).
- Session and poll cards stay sendable with a big crowd: past 20 names per list (10 voters per poll option) the rest becomes « … et N autre(s) ».
- The session, poll, vote and giveaway buttons, and publishing a session, poll or vote, answer at once instead of sometimes looking dead on a slow day.
- Emotes, reactions and her chat answers are counted in memory and saved every 5 minutes, instead of one database write each.
- `/remindme`: « ce soir 9h » means 21:00 (and « ce soir » alone 20:00), and an impossible time like « 21h75 » is refused instead of read as a duration.
- `/help` has a third page, « Cailloux & objets », with `/work`, `/balance` and every `/inventory` command.

## 7.43.1 — 2026-10-27

- While silenced, she no longer sits in voice calls (and leaves the one she's in), and « good bot » / « bad bot » still count — she just doesn't answer them.

## 7.43.0 — 2026-10-27

- New owner-only `/debug silence`: while it's on she only answers commands — no chatter, reactions, morning hello, ambient lines, level-up cards, pop quizzes, Quokka or Plynling announcements. Session reminders, recaps, giveaway draws and `/remindme` still go out, and silence survives a restart.

## 7.42.0 — 2026-10-26

- `/debug minecraft` shows how her Minecraft body last stopped and its last log lines, and a new « Voir son corps » view shows what the body is doing right now and how its process is coping.
- In Minecraft, when there's no way to walk where she's asked, she bridges a gap of up to two blocks with dirt or cobblestone she carries, and takes the blocks back down once she's across.
- Under the hood, her Minecraft body's code is split into modules, with every workaround for Mineflayer in one place, and the bot's side of it into smaller files. Nothing else changes in game.

## 7.41.1 — 2026-10-26

- Fifty-five pictures redrawn so they read at emoji size: seventeen collectibles (the bee, poppy, primrose, shell, ring, treasure map, chestnut, button, mosquito, cricket, rusty key, ancient coin, flint, agate, oak leaf, fly, meteorite), twenty-two cosmetics (Le Champion, L'Aventurier, Le Gourmet, Le Rêveur, Le Mystérieux, Chercheur de trésors, the beach, aurora, forest, royal and treasure-cave themes, mittens, cap, sunglasses, headphones, top hat, shell necklace, lanterns, golden aura, moonlight, pebbles, dead leaves), eight Plynling traits (Froid, Timide, Imprévoyant, Dépensier, Travailleur, Frugal, Radin, Excentrique) and eight badges (Pilier du vocal's microphone on all five tiers, Générosité and six secret ones). The dark ones (mask, sunglasses, headphones, top hat, forest, pennant, meteorite) keep their drawing and gain lit edges so they stand out on Discord's dark background.
- A redrawn picture now uploads under a new emoji name by itself, without touching the rest of its family.

## 7.41.0 — 2026-10-26

- SYNCS notices when someone insists she answer their question (« réponds à ma question », « t'as pas répondu », « tu esquives ») and explains, in her own way, why she didn't.
- A word or two answering one of her questions (« Java », « 8 jours ») is taken as an answer and quoted back, instead of being roasted.
- « Non, tais-toi » now hushes her like « tais-toi » does.

## 7.40.3 — 2026-10-26

- Collection badges have their own pictures: each set's icon on a bronze, silver, gold, platinum or diamond shield, in place of the medal beside the set's emoji.
- Every « Succès » badge gets its own picture on a shield in place of an emoji: the tiered ones in bronze to diamond like the collections, moments and secrets on shields of their own.
- Plynling trait icons are redrawn larger and sharper, on the same tiles and in the same colours.

## 7.40.2 — 2026-10-26

- The morning greeting that mentions her version now reads the real major version instead of a hardcoded number.

## 7.40.1 — 2026-10-26

- `/debug answers` is now ephemeral: only the owner sees the stats and the unanswered messages.

## 7.40.0 — 2026-10-25

- Minecraft: she follows you up and down water columns and waterfalls: swimming up a water shaft or a cave
  waterfall, sinking down a short shaft or down a waterfall, riding a soul sand bubble column up or a magma one down,
  and climbing out at the top.
- Minecraft: her day sees to the animals twice, in the morning and before dusk, so they're bred and the sheep sheared
  twice a day; the fields and the fishing take turns in between.

## 7.39.0 — 2026-10-25

- Minecraft: she defends herself against monsters whatever she's doing (building a camp, following someone through
  a cave, waiting at a furnace), then goes back to it; an errand she had to drop, she says so.
- Minecraft: she sizes a fight up: outnumbered or badly hurt she falls back to the player she's with, hitting what
  follows; a warden she gets clear of; tamed animals and iron golems she never hits.
- Minecraft: « viens » and « suis-moi » mid-fight bring her to you at once; any other order waits for the fight.
- Minecraft: she fights better: hits timed to her weapon, never by a drop or lava, never sweeping a player beside the
  monster, skeletons shot with her bow or met behind her shield, ghast fireballs sent back.
- Minecraft: close to dying she uses a totem, a healing potion or a golden apple (kept for that, never a meal); on
  fire she runs for water, and she gets herself out of lava.

## 7.38.0 — 2026-10-25

- Minecraft: asked for wood, she fells whole trees, big 2x2 ones included, climbing on a pillar she
  takes down after, instead of leaving trunks floating half cut.
- Minecraft: hurt, she eats to heal (Minecraft only heals a full stomach), and goes to find food if
  she has none.

## 7.37.1 — 2026-10-25

- Minecraft: she only fights and shoots monsters she can see, so no more arrows into the ground at a
  creeper in a cave below.
- Minecraft: her farm keeps 16 wheat on her for the animals, and keeping animals she takes their food
  from the pen's chest when she runs out.
- Minecraft: her day spends longer in the fields and less time at the animal pen.

## 7.37.0 — 2026-10-25

- Minecraft: armour given to her goes on, copper armour and a shield included, and she thanks whoever
  gave it.
- Minecraft: « syncs enlève ton armure » takes her armour off and keeps it (she leaves it off until
  told « syncs mets ton armure » or given a new piece); « syncs rends-moi ton armure » still hands it
  over, shield included.

## 7.36.0 — 2026-10-25

- Level-up cards now go to their own channel, set with `/config levelup-channel set|clear`
  (the bots channel when unset), instead of the channel where the XP was earned. Her reaction to the other bot's level-ups is unchanged.
- The 3 a.m. line is posted in the bots channel too.
- She no longer announces an ordinary restart or update; only a power cut or a crash gets a wake line.
- The pop quiz now comes two or three times a week instead of almost every day.
- `/giveaway create` and `/giveaway list` are staff only.
- Minecraft: she cuts bamboo with a sword and cacti by hand, and in general uses a tool only when
  it breaks the block faster than her hand, instead of whatever she was holding.

## 7.35.0 — 2026-10-22

- Minecraft: « monte le camp » now builds an open camp instead of a plank hut: a campfire in a
  trapdoor pit, two log-and-slab benches, a crafting table, furnace and chest, a bed and four torch
  posts, on ground she treads into a patchwork of path and dirt. The trodden ground stays when the
  camp is taken down.
- Minecraft: with no wool for the camp's bed she makes a straw bed from hay or wheat she carries;
  with neither, she builds the camp without a bed instead of refusing.
- Minecraft: while building her camp she stops to defend someone or deal with a creeper, then
  finishes the same camp.
- Minecraft: she also deals with a creeper heading for someone near her, not only one coming at
  her.

## 7.34.1 — 2026-10-22

- She now understands « tu pense quoi de… » without the « s », for her opinion and for ships.

## 7.34.0 — 2026-10-22

- `/level`: a new « Succès » button opens a private view of a member's badges, in four tabs:
  collections, tiers, moments and secrets.
- Badges now come in tiers (arcade wins, reactions, voice time, quizzes and more), which show
  their progress toward the next tier, and in one-off moments, which are earned once.
- Some badges are secret: they only show up once earned.

## 7.33.1 — 2026-10-22

- `/inventory trade`: the `give` suggestions say how many the other person already has, and the
  `want` suggestions how many you have.
- A trade offer shows each item's rarity and how many both people hold of it.

## 7.33.0 — 2026-10-22

- Replies under a poll, vote, session, `/tonight` or giveaway card are answered about that card:
  she backs up whoever tells the others to vote (naming the people tagged who haven't clicked),
  checks « j'ai voté » against the card, says how it stands when asked, and reminds anyone
  answering in text that only the buttons count.
- Tagging people under a card, or asking them « t'as voté ? », gets the same backing.
- « remonte-le », « up » under a card: she posts it again at the bottom of the channel.
- An ordinary reply under one of these cards gets a line about that card, not a random comeback.
- When Papa tells her to hush, she answers in as few words as she can, a little hurt.
- « tais-toi » is read as being told to hush, not as an insult: she goes quiet instead of roasting.

## 7.32.0 — 2026-10-21

- Minecraft: « monte le camp » (Papa and Tata): she builds a small hut with a bed, a chest, a
  crafting table, a furnace, a campfire and torches, crafting everything and gathering the wood,
  stone and coal she's missing; « démonte le camp » takes it down and she keeps it all.
- Minecraft: she harvests bamboo, sugar cane and cacti, leaving the bottom block to grow back, and
  no longer stands on a cut cactus.
- Minecraft: on a farm or a harvest she also picks up the produce already lying in the field.
- Minecraft: she deals with a creeper that comes near even when she's busy (shot with her bow, or
  kept away from), then goes back to what she was doing.
- Minecraft: she no longer goes after ore under water when gathering, and stops mining to come up
  for air (she could drown there).
- Minecraft: she picks up a lump of coal or ore left at the back of the hole it came from.

## 7.31.0 — 2026-10-21

- Minecraft: she defends anyone near her who gets attacked by a monster, not only her family, and
  she leaves what she was doing to help: gathering, harvesting or a walk somewhere is picked up
  again after the fight, with what she had already gathered still handed over.
- Minecraft: she harvests crops by hand instead of with the axe or sword she was holding (melons
  and pumpkins still get the axe).
- Minecraft: she no longer gets stuck beside a ladder she walks up to from the side.
- Minecraft: handing over a harvest with seeds left over works again; she used to give one item and
  keep the rest.

## 7.30.0 — 2026-10-21

- Minecraft: she follows you through a nether portal, and back. She tells you she's coming, finds
  you on the other side and carries on following or guarding you.
- Minecraft: she no longer walks into a portal by accident on her way somewhere.

## 7.29.1 — 2026-10-21

- Minecraft: she no longer gets stuck against a step or a wall the server just put her next to,
  pulled back hundreds of times without getting anywhere.
- Minecraft: cutting wood in a forest, she breaks through the tree's leaves to reach the logs
  instead of giving up on every one of them; saplings and sticks are handed over but not counted.
- Minecraft: gathering stone on a mountain, she finds the open faces further off instead of saying
  there is none.

## 7.29.0 — 2026-10-21

- Questions in two messages: call her (« syncs ? » or a bare tag), then ask without her name, and
  she answers the next message.
- Right after she answers you, she keeps hearing what you ask her for a minute, even without her
  name; chat aimed at someone else (a reply to another message, someone else tagged) stays ignored.

## 7.28.0 — 2026-10-21

- Ask her when the next session is, or who's coming, and she answers from the real schedule.
- Ask her your level, your cailloux or how your Plynling is doing, and she reads your numbers.
- She rolls dice and picks random numbers in chat (« lance un dé », « 1d20 », « un nombre entre
  1 et 100 »).
- « Qui a raison, moi ou @X ? »: she takes a side, the way `/rate` ranks people.
- « Note-moi », « je suis beau ? »: she rates you, the same verdict as `/rate`.
- Ask her to apologise and she refuses (except to her creator).
- Tell her « chut » and she keeps quiet in that channel for 30 minutes, reacting instead of
  talking.

## 7.27.1 — 2026-10-21

- Minecraft: after she answers someone in chat, she keeps listening to them for 30 seconds, even if
  they say something to another player in between.
- Minecraft: calling her by name always gets an answer again; some calls got no reply at all.

## 7.27.0 — 2026-10-21

- Pop quiz: up to three questions a day instead of two (one slot each late morning, afternoon
  and evening, more often kept), at least 2 hours apart.
- Pop quiz rewards raised to 25 / 40 / 60 cailloux (were 15 / 25 / 40).
- The weekly « Grosse tête » now also wins 150 cailloux (each, on a tie), mentioned in her
  Monday announcement.

## 7.26.0 — 2026-10-21

- New `/minecraft help`: every order she understands in game, with phrasings that work.
- New `/minecraft status`, `where` and `inventory`: whether she's on the server, what she's doing
  and for whom, where she stands, and what she carries.
- New `/minecraft stats`: her deaths, catches, kills, gathering, harvests, time in game and the
  orders she received, since the start.
- New `/minecraft link`: tie your Discord account to your in-game name by whispering her a code.
- New `/minecraft invite`: a linked player brings her onto the server for an hour, whatever the
  player count; she says who invited her when she arrives.
- Ask her version (« t'es en quelle version ? », « c'est quoi ta version ? », « t'es à jour ? »),
  on Discord or in Minecraft, and she tells you.

## 7.25.1 — 2026-10-21

- Minecraft: gathering stone and ore: she skips blocks buried out of reach and
  goes for the ones she can get at, and one block she can't reach no longer stops the whole order.
- Minecraft: she no longer leaves a lump of coal or ore lying when it falls a little away from where
  she mined.

## 7.25.0 — 2026-10-21

- In Minecraft she answers when someone talks to her without giving an order, the way she does on
  Discord: « ça va ? », « je t'aime », a question, a compliment, an insult, a joke or a fun fact, her
  opinion on something, Papa's and Tata's own answers. The conversation flows: right after she
  answers, the next message is heard without her name. A whisper is always for her.
- Said about her rather than to her, her name now and then gets a word, counted with her own
  remarks.
- A favour she has no order for gets an honest « je sais pas faire ça ».

## 7.24.2 — 2026-10-21

- In Minecraft she looks around more naturally: at the player she follows or guards while standing by
  them, at nearby players for a few seconds before glancing away at someone or something else, and
  around her now and then when nobody is near.

## 7.24.1 — 2026-10-21

- In Minecraft she repeats herself less: a line only comes back once she has used nearly every
  other line in its pool.
- In Minecraft she talks less: her remarks come further apart, are capped at 4 every 10 minutes,
  and the commonest ones (nightfall, advancements, ordinary deaths, catches, arriving) come up half
  as often.
- The same order sent again within 3 minutes gets done without the same acknowledgement.
- When several players greet her, say goodbye, thank or praise her, or call her at once, only the
  first gets an answer in words; the others get a wave or a hop. Her family always gets words.

## 7.24.0 — 2026-10-21

- Minecraft: she sees a creeper coming from further off, never shoots through a player (she steps aside
  for a clear shot), and now fights slimes, magma cubes, phantoms and hoglins; she leaves wardens and
  creakings alone.
- Minecraft: she gets into a boat moored a little off the bank, gets out when the player leaves it, and
  hops off it instead of being stuck standing on it.
- Minecraft: she keeps clear of berry bushes, wither roses, cactus, magma and campfires, and no longer
  walks into powder snow.
- Minecraft: keeping animals: she culls the closest ones first instead of losing a round on one she
  can't reach, and picks up all of what drops.
- Minecraft: she no longer stands still forever when a way is too long to work out at once (long trips
  keep going, places out of reach get a « no way »), which mattered most on the Pi.
- Minecraft: gathering her things after a death no longer stops at the first item she can't reach.
- Minecraft: going to bed no longer risks getting her kicked for sending too many packets.
- Minecraft: she no longer thinks she has arrived somewhere she hasn't (she left drops lying next to her,
  went to bed from too far), and picks up a fresh drop instead of walking off before it can be taken.

## 7.23.1 — 2026-10-21

- She no longer announces on Discord when she joins or leaves the Minecraft server.

## 7.23.0 — 2026-10-21

- New owner-only `/debug role`: gives a member a role, refusing up front when she lacks Manage Roles
  or the role is managed, `@everyone` or not below her top role.

## 7.22.0 — 2026-10-20

- Minecraft: she takes care of fields: she walks around them when she can, never jumps or drops onto
  farmland, and stays out of their water, so crops no longer get trampled.
- Minecraft: harvesting works on the current server version (she saw no crop as ripe there), and she replants.
- Minecraft: she no longer gets stuck going after a dropped item by a fence, under a low slab or
  among decorations; she gives up on one she can't reach and moves on. Gathering wood no longer
  freezes on a log that fell somewhere awkward.
- Minecraft: open trapdoors no longer stop her, and she walks under high ones.
- Minecraft: after dying she gathers her things from a little further around.
- Minecraft: fixed a crash while gathering near unloaded ground.

## 7.21.4 — 2026-10-20

- Minecraft: she goes through doors instead of opening one and shutting it again in front of herself,
  opens fence gates, and closes what she opened right after passing.

## 7.21.3 — 2026-10-20

- Minecraft: she climbs one-block steps again. The server refused any move that left her exactly
  against a block's side, so she now keeps a hair's breadth from it.

## 7.21.2 — 2026-10-20

- Minecraft: her keys reach the server in step with her moves, so it should stop refusing her jumps
  and she can climb steps.

## 7.21.1 — 2026-10-20

- Minecraft: the server now knows when she sprints (it was told something else), which should stop
  it pulling her back while she walks and climbs; she can also get out of bed properly again.

## 7.21.0 — 2026-10-20

- Minecraft: « gg syncs », « bravo syncs » and « merci syncs » get a real answer (and a happy hop for
  the compliments) instead of « oui ? ».
- Minecraft: she takes a moment to type before each line, like on Discord, and her lines come out one
  at a time.
- Minecraft: she now tells the server which keys she holds, like a real client, to fix her stopping
  in front of one-block steps instead of jumping.

## 7.20.1 — 2026-10-20

- Minecraft: fixed her body failing to start since 7.20.0.

## 7.20.0 — 2026-10-20

- Minecraft: ask her what she carries (« syncs t'as quoi sur toi ? ») and she lists it, the biggest
  stacks first; ask about one thing (« t'as combien de fer ? », « t'as du bois ? ») and she counts it.
- `/debug minecraft` can show everything she carries, with full counts.
- Minecraft: remembered places are now kept per player, so everyone can have their own « maison ».
  Name someone else's to be taken there (« syncs guide-moi à la maison de … », « syncs emmène-moi
  chez … »). Places saved before are given to whoever saved them.

## 7.19.0 — 2026-10-20

- Minecraft: she no longer sinks and drowns when she stops in deep water: she treads water, and swims
  up for air when it runs low, around a ceiling if she has to.
- Minecraft: following someone who dives, she dives after them, comes up to breathe and goes back
  down.
- Minecraft: following someone who sits in a boat with a free seat, she climbs in as their passenger,
  and gets out when they do.
- Minecraft: she leaves drowned she can't reach alone, keeps out of bubble columns that pull down,
  and shakes herself off after a swim.

## 7.18.0 — 2026-10-20

- Minecraft: between orders she now has a life. With a farm, a fishing spot, an animal pen and a home
  saved among her places (« syncs retiens ici : ferme »), she works at them in turns by day and goes
  home at dusk; with none, she keeps near the owner or Tata. Any order comes first, and « syncs
  reste » keeps her put for ten minutes.
- Minecraft: new order « syncs occupe-toi des animaux »: she breeds the animals, shears the sheep,
  keeps each kind at eight (never a named animal or a baby) and stores the wool, leather and meat in
  the chest nearby.
- Minecraft: after dying she goes back for her things, and picks up what drops from the monsters
  she kills while guarding.
- Minecraft: she warns a player when a creeper is creeping up behind them.
- Minecraft: she says when a tool is nearly worn out or broke, and when she lacks a fishing rod,
  shears, food for the animals, arrows or room in her pockets.
- Minecraft: body language: she looks at whoever talks to her, turns her back on whoever just hit
  her, and crouches to greet the owner and Tata when they walk up.
- Minecraft: putting her things away now keeps her shears too.

## 7.17.0 — 2026-10-20

- Minecraft: at night she goes to bed on her own when nobody needs her, so the night passes as soon
  as everyone else lies down, then goes back to her farm, fishing or guarding in the morning.
- Minecraft: any order now gets her out of bed.
- Minecraft: she never tries a bed in the Nether or the End.
- Minecraft: hungry with nothing to eat, she now finds food herself before asking: a few ripe crops
  nearby (replanted) or some fishing, cooked in a free furnace when she has the time. Her farm also
  keeps a little of its harvest for her.
- Minecraft: she defends her family. A monster hitting them, she fights it when she's free; a player
  hitting them gets a warning, then one hit back, then a fight if they keep going.
- Minecraft: she now knows for sure who hit her, instead of blaming whoever stood closest.
- Minecraft: she gets through wooden doors and fence gates, including a door left open across the
  way, and puts each one back as she found it once she's through. Doors used to stop her dead.

## 7.16.1 — 2026-10-20

- Minecraft: more to say about deaths, kills, nightfall, advancements, fishing, orders and
  goodbyes, so she repeats herself less.
- Minecraft: she talks less in the chat: ordinary deaths, the first hits, guard kills (now rare),
  and her answers to « saute » or arriving where she was called now sometimes go without a word.
  Orders and greetings are still always answered.
- Minecraft: a few typos fixed in her lines.

## 7.16.0 — 2026-10-20

- Minecraft: when someone keeps hitting her she runs away, says when she's safe, and goes back to
  what she was doing. She never runs from her Papa.
- Minecraft: hungry with nothing to eat, she asks for food (louder once she's too hungry to run),
  and thanks whoever feeds her.
- Minecraft: she understands many more ways to give the newer orders (« vide ton inv », « t'as du
  poisson ? », « j'ai faim », « mets le fer au four », « reste ici et surveille », « set home »,
  « la mine c'est où ? », « rappelle-moi dans 1h30 »…) and waves goodbye at « bonne nuit syncs ».
- Minecraft: she no longer takes chat about yourself as an order: « je range ma chambre », « j'ai
  pêché un poisson », « je reviens dans 5 min » or « tu manges quoi ? » don't set her off any more.

## 7.15.0 — 2026-10-20

- Minecraft: « syncs vide tes poches » or « donne-moi ton poisson / ta pioche / ton fer… » hands
  you what she carries; « syncs range tes affaires » puts it in the chest nearby, keeping her tools.
- Minecraft: « syncs va pêcher »: she fishes nearby until told otherwise and keeps the catch for you.
- Minecraft: « syncs cuis la viande », « fais fondre le fer », « fais du verre »: she uses a free
  furnace nearby with her own fuel and brings the result back.
- Minecraft: « syncs surveille la base »: she guards a spot instead of a player.
- Minecraft: remembered places. « syncs retiens ici : maison », then « va à la maison », « rentre »,
  « montre-moi le chemin vers la mine » (she leads and waits for you), « où est la mine ? »,
  « tes lieux », « oublie la mine ».
- Minecraft: reminders: « syncs préviens-moi dans 5 min », « rappelle-moi dans 10 min de sortir le
  fer ».
- Minecraft: « syncs t'es où ? », « syncs assis », « syncs saute », and she waves back when you
  greet her.
- Minecraft: when guarding she never hits a creeper any more: she shoots it with a bow if she has
  one, otherwise keeps away and warns you. Badly hurt, she backs off to heal.
- Minecraft: after handing something over or putting her things away, she goes back to the farm,
  the fishing or the guarding she was at; sleeping no longer ends fishing or guarding either.
- Minecraft: 15 new lines for her hello and 15 for her goodbye.
- Minecraft: more varied kaomojis in her in-game lines, used sparingly, all ones the game's font
  can draw.
- Minecraft: many more angry lines when someone hits her.
- Minecraft: hit her three times within a minute and she realises you're trying to kill her: angry,
  scared, and she says so straight away.

## 7.14.0 — 2026-10-20

- Minecraft: orders in two steps. Say « syncs » alone, she answers « oui ? », and your next message
  is heard as an order without her name (« suis-moi », « viens »…).
- Minecraft: the list of what she understands is gone; a bare call gets that short « oui ? » instead.
- Minecraft: her family gets their own lines in game (calls, deaths, hits, advancements, come,
  follow, guard and deliveries). New add-on option `minecraft_tata` for Tata's in-game name.
- Minecraft: she works for one player at a time. Others hear she's busy, and only that player can
  stop her; Papa and Tata can always take her (and say so to whoever she leaves). A claim runs out
  after 10 minutes.
- Minecraft: when she arrives she walks up to Papa (or Tata): straight to them in sight, otherwise
  to where she last saw them.
- Minecraft: an order that can't be done (nothing to gather, too far) no longer stops what she was
  already doing.
- Minecraft: « syncs récolte le blé » harvests ripe crops around her, replants, and brings the haul
  back; « syncs occupe-toi de la ferme » keeps a farm, storing the harvest in a nearby chest. Both
  understand many wordings (« arrache les carottes », « prends soin de mes plantations »…).

## 7.13.3 — 2026-10-20

- Reports and the monthly digest write each person's name next to their mention, so nobody shows
  up as a bare number in a DM (the sleepers list especially).

## 7.13.2 — 2026-10-19

- Minecraft: she understands many more ways to give each order: familiar French (« ramène ta
  fraise », « rapplique », « fais du bois », « il me faut 20 pierres », « au secours », « pionce »),
  game-chat spellings (« vien », « diams ») and a little English. She also answers to « sync ».
- A « pas » elsewhere in the message no longer cancels an order (« c'est pas grave, syncs viens »),
  and « plus de bois » now means more wood.
- « reste avec moi » means follow me, not stop.
- She reads game-chat typing: stretched letters (« viiiiens »), phonetic spellings (« suis mwa »,
  « chui là »), a one-letter slip in a long verb or in her name (« protge-moi », « sycns »), and
  questions (« tu peux venir ? », « tu pourrais me protéger ? »).
- Quantities in words before what to gather (« dix bûches », « une stack de pierre », « une dizaine
  de bûches », « un peu de sable »), and « x20 » / « 20x ».
- Coordinates pasted from the F3 screen (« 120.523 / 64.000 / -300.700 ») or written « x:120 z:-300 ».

## 7.13.1 — 2026-10-19

- Minecraft: she no longer joins the server until the owner allows it with `/debug minecraft`
  (« L'autoriser à jouer »). The switch is kept across restarts, and forbidding it takes her out
  at once.

## 7.13.0 — 2026-10-19

- Minecraft: she walks to coordinates (« syncs va 120 64 -300 », or just x and z), up to 1500 blocks.
- « syncs protège-moi »: she follows you and fights the monsters around you (never endermen or
  piglins), with the best sword or axe she carries.
- « syncs va chercher 10 bois » (pierre, charbon, fer, cuivre, or, diamants, terre, sable): she
  gathers it within 48 blocks and drops it at your feet. She breaks only the blocks she was sent
  for, takes wood only from real trees, and asks for a pickaxe when she needs one.
- She goes to bed when a player does at night (or on « syncs dodo »), so the night can pass, and
  says so when there's no bed near her.
- She eats when she's hungry and puts on the best armour she's given.
- « syncs stop » always gets through, even right after another order.

## 7.12.1 — 2026-10-19

- Minecraft 26.3 servers no longer kick her for « invalid player movement » a second after she
  joins: she now tells the server when each of her game ticks ends, as the game's own client does.

## 7.12.0 — 2026-10-19

- She takes orders in Minecraft's chat, with her name in the message: « syncs viens » (she walks to
  you), « syncs suis-moi » (she follows you), « syncs reste là » or « syncs stop » (she stops). She
  never digs or places blocks on the way, and says so when she can't see you, can't find a path,
  or loses you.
- A whispered order (`/msg SYNCS …`) is answered by whisper.
- Calling her by name with nothing she understands gets the list of what she can do.

## 7.11.1 — 2026-10-19

- A Minecraft server given as an address with no port is found the way the game finds it (its DNS
  SRV record), so she sees it come up.
- On a server newer than she can speak (26.3), she connects as the newest version she knows (26.1),
  which works when the server runs ViaBackwards. `/debug minecraft` says when she does.

## 7.11.0 — 2026-10-19

- She plays Minecraft: a real player on the server (Java Edition, offline mode). She joins on her
  own when 4 players are on, or the owner is, and leaves once 2 or fewer have been on for more
  than 3 minutes.
- In the game's chat she says hello and goodbye, and comments on deaths (creepers, falls, lava,
  mobs, friendly fire, her own), advancements, nightfall and whoever hits her. One line per kind
  every 30 seconds at most.
- She says in the bots channel when she goes to play and when she's back.
- New add-on options: `minecraft_host` (empty turns it off), `minecraft_port`,
  `minecraft_username`, `minecraft_owner`.

## 7.10.0 — 2026-10-19

- The messages she had no specific answer for (`/debug answers`, examples view, and the owner's
  monthly digest) are now kept for 30 rolling days instead of being lost on every restart. The
  examples view follows the period option (7 or 30 days).

## 7.9.0 — 2026-10-19

- Collection tiers: a completed set can be turned in from its page in `/inventory collection`
  (« Déposer »), spending one of each of its items to pay its reward again. Completions climb
  from Bronze (the first) to Argent (2), Or (3), Platine (5) and Diamant (10); a new tier is
  announced in the channel.
- `/level` shows a badge for every completed set, at its tier.
- `/leaderboard` has a fourth view, **Collections**, ranking sets completed (all time, 30 days, 7 days).
- The collection book shows each set's tier, the next one, and when a turn-in is possible.

## 7.8.1 — 2026-10-19

- Asking her opinion of a tagged member by name (« Syncs, tu penses quoi de @… ? ») gets her
  verdict again, instead of a line about her name being said.
- Her sticker strips are limited to one per channel every five minutes.

## 7.8.0 — 2026-10-19

- New Plynling item, the soap (20 cailloux): while the free bath is on its 6-hour cooldown, the
  card's « Laver » button offers to use one for an extra bath (+60 %), and says so on its label.
- `/inventory shop` is now a shop card: pick food, soap or medicine from a menu, then buy 1, 5 or
  10 with a button (10 % off from five).
- `/inventory medicine` is gone: medicine is bought in `/inventory shop`.

## 7.7.0 — 2026-10-19

- Her monthly report now opens with « Le mois en bref »: a few key figures and what deserves a
  look (failing commands, power cuts, a heat record, more unanswered messages, a miscalibrated quiz).
  Her creator's version is about how she runs: commands, the Pi, unanswered messages, the quiz.
- The server admin now gets her own monthly report too, about the server's life: members,
  sessions, when the server talks, quiet channels and forgotten emotes, with what deserves a look.

## 7.6.1 — 2026-10-19

- `/report` is now posted in the channel for everyone to see, names included, instead of privately.
- Each report opens with a line of hers, depending on who asked: on duty for her creator, warm for
  her aunt, and rather suspicious of anyone else on the staff.

## 7.6.0 — 2026-10-19

- She now counts messages per hour and per channel, time spent in each voice room, and how often
  each of her commands is used.
- New `/report` subcommands for staff: `activity` (peak hours, busiest and silent channels, voice
  rooms), `commands` (most used, errors, never used), `plynlings` (births, deaths, health, events,
  bonds), `quiz` (found rate by category and difficulty, unanswered questions), `emotes` (the
  server's favourites, forgotten emotes, trends) and `sleeping` (members silent for 30, 60 or 90
  days).
- The monthly report she sends her creator now includes activity and commands.
- `/report community` no longer counts a quiz question whose message failed to post.

## 7.5.0 — 2026-10-19

- She now answers to a few pet names from her creator, with her own reaction to each kind.
- New `/report` for staff, private: `sessions` (attendance, lateness, no-shows, best time slots,
  organisers), `polls` (polls, her Wednesday poll, `/tonight`), `community` (active members,
  arrivals and departures, emotes, quiz) and `syncs` (temperature, outages, chatter, reputation,
  time in voice), over 7 days, 30 days or all time, with trends.
- She now counts members joining and leaving the server, day by day.
- On the 1st of each month she sends her creator the previous month's reports by DM.

## 7.4.0 — 2026-10-19

- A crafted chat message can no longer keep her busy reading it: she stays responsive whatever
  is sent to her.
- Gifts, trades, sales, purchases and game payouts made at the same moment are now applied one
  after the other, so items and cailloux can no longer be counted twice.
- The Discord token is now masked in the add-on's configuration screen.
- `/debug answers` is now posted in the channel for everyone to see, with a line of her
  reporting for duty.

## 7.3.0 — 2026-10-16

- Answer one of her questions with a plain « oui » or « non » and she reacts to the answer instead of
  shrugging at a one-word reply.
- Ask « tu m'aimes ? » and her answer depends on the good bots and bad bots you've given her over
  the last 30 days.
- Ask « tu te souviens de moi ? » or « comment je m'appelle ? » and she says your name, often with
  something her records remember about you.
- Ask « t'es fâchée ? » or « tu boudes ? » and she denies it, not very convincingly.

## 7.2.0 — 2026-10-16

- Tell her you're having a bad day and she drops the teasing to offer something gentle to hold on to.
- Ask « je devrais… ? » or « X ou Y ? » and she decides, the same way as `/yesno`.
- Ask « c'est la faute de qui ? » and she picks a culprit from your voice call, as `/blame` does.
- She tells jokes and fun facts when asked.
- « tu m'as manqué » now gets the same flustered answer as a declaration.

## 7.1.3 — 2026-10-16

- She understands more ways of asking about her love life, her hobbies and tastes, how to use her
  sessions, polls, reminders, giveaways and quiz, and of doubting her (« t'es sûre ? », « sérieux ? »).
- « tu m'ignores ? » and « tu réponds plus ? » are now read as checking she's still there.
- « tu aimes qui comme perso ? » no longer makes her rate « qui comme perso ».

## 7.1.1 — 2026-10-16

- Calling her a liar (« t'es une menteuse », « pourquoi tu mens ? ») gets her flustered denial
  instead of a roast; longer insults are still roasted.

## 7.1.0 — 2026-10-16

- She answers more of what people say to her: checking she's there (« t'es là ? », « syncs ? »),
  thanks, boredom (she suggests her games), questions about her age, birthday, home and tastes,
  and questions about her love life.
- Asking how she works (« comment ça marche ? », « tu sais faire quoi ? ») gets pointed to `/help`,
  or to the right command when the message names one.
- « ship X et Y » or « X et moi, ça match ? » in chat gets exactly the answer `/ship` would give;
  so do « on irait bien ensemble ? » and « compatibilité entre X et Y ».
- Asking her opinion of two people (« tu penses quoi de @A et @B ? ») ships them, instead of rating
  the word « et ».
- Quoted words (« il a écrit « je t'aime » à sa copine ») are no longer answered as if said to her.
- Ask her « c'est qui mon âme sœur ? » and she runs `/ship` against everyone on the server to find
  your best match (or your worst one, if you dare).
- « fais genre », « mon œil » or « avoue » after one of her denials gets her doubling down.
- Tell her about your day (« j'ai mangé de la soupe ») and she's either all ears or, just as often,
  « euh… ok ? ».
- A reply that's only a sticker is answered like an emote, rather than roasted as if unread.
- Her conversation count no longer skips a message when she answers about one of her favourite
  robots.
- More laughs are recognised, emotes included.
- She recognises many more ways of saying the things she already answers: more chat spellings,
  slang and English for love, apologies, « ça va ? », goodbyes (« a+ » included), « peut-être »,
  agreeing and disagreeing, requests, laughs and unmarked questions.
- « ça va ? » is understood even when another question follows it in the same message.
- Fewer misreads: « je voulais pas venir », « oups j'ai raté le boss » or « j'ai bien vu le film »
  in a long message no longer get an apology or an agreement answer, and « quand tu peux » is no
  longer a request.
- When her name comes up in a message meant for someone else (another person tagged, or « parle
  avec Syncs »), she reacts to being talked about instead of answering as if asked.
- Words written with « œ » (« cœur ») now match their cues.

## 7.0.0 — 2026-10-16

- She answers what you say, not just its mood: asking how she is (on the Pi, sometimes with her
  real temperature), who she is or what she's doing, goodnight, goodbye, an apology, a declaration,
  laughter, an open question, or a bare « ok ». Her creator gets his own answers to several of these.
- She also answers « peut-être » (badly), « t'es un bot ? », « t'as raison » / « t'as tort », requests
  (pointing to the command that does it), and opinions: « t'en penses quoi de X ? » gets the same
  verdict as `/rate`, and « tu préfères X ou Y ? » always the same side.
- A reply to one of her own posts — a welcome, the morning hello, the late call, a session recap,
  the weekend poll, a level-up, an idle or wake-up line, a command result — is answered about that post.
- Now and then she quotes her real records about you instead of a roast: missed sessions, time
  together in voice, your Plynling, quiz wins, the wall of shame, your rank.
- Reply to her again and again and she notices on the third message, ends the conversation herself
  on the fifth, then answers only with an emote for ten minutes.
- Reworked lines: about thirty generic roasts replaced with ones only she would say, her creator's
  replies and her aunt's greetings rewritten for more range, and « TLDR »-style brush-offs gone.
- New owner tool `/debug answers`: how many of each kind of chat answer she gave over 7 days, 30 days
  or all time, split by how she was reached, and the last messages she had no specific answer for
  (kept in memory, without their authors).
- Fixed three lines that printed « 0 » instead of a number (a `/work` payslip, a wake-up line and a
  voice-session remark).

## 6.20.2 — 2026-10-16

- `/wouldyourather`: thirty new dilemmas of hers (games, life, a little lore), and a couple of old
  ones tidied.

## 6.20.1 — 2026-10-16

- Internal: her lines are split into one file per category. Nothing she says changes.
- Her 15 face emotes were re-uploaded; the bot now points at the new ones.

## 6.20.0 — 2026-10-15

- New `/recap [user]`: your numbers over 7 days, 30 days or all time (XP, voice, sessions, quiz,
  Plynling, cailloux, the wall of shame), with her verdict.
- New `/ship a b`: how well two things go together, out of 100, the same every time. She has
  opinions about some pairs. `@random` (or an empty `b`) draws someone from the server.
- New `/blame`: whose fault it is, picked from the people in voice. Quokka is always a suspect.
- New `/wouldyourather`: a two-button dilemma, hers or yours; votes are revealed after 10 minutes,
  along with her own pick.

## 6.19.0 — 2026-10-15

- Eight new `/arcade` games:
  - `/arcade race`: a Plynling race with 30 minutes of pari-mutuel betting; the winner's owner gets
    a small bonus.
  - `/arcade crash`: board the rocket, cash out before it explodes.
  - `/arcade blackjack`: one hand against her, fair and square.
  - `/arcade bomb`: hot potato for a fixed 20-cailloux stake.
  - `/arcade quote`: guess who wrote an old message from a public channel.
  - `/arcade temperature`: guess her CPU temperature.
  - `/arcade puissance4` and `/arcade morpion`: against someone, or against her.
- Quokka now sneaks into the bots channel up to four times a day; the first to hit him wins a few
  cailloux.
- New `/config bots-channel set|clear` for where her low-stakes announcements go.
- Accepting a `/arcade duel` now pings whoever started it, and every step of a duel (accepted, a
  move played, the result) moves its card to the bottom of the channel, showing who has played.

## 6.18.0 — 2026-10-15

- `/tonight` asks who's up for playing tonight. Once enough people are in, the organizer can turn
  it into a real session in one click; otherwise it closes at midnight.
- `/teams` splits your voice channel into 2 to 4 teams, at random or balanced by level, with a
  button to reshuffle.
- `/remindme` sends you a reminder by DM later (« 10m », « dans 2h », « demain 9h », « 25/12
  10:00 »…), or pings you in the channel if your DMs are closed. `/reminders` lists and cancels them.
- `/rate` scores anything out of 10, the same score every time. A few names get her very own
  verdict.
- New `/arcade` games for cailloux: `/arcade duel` (rock-paper-scissors against someone, or against
  her if you dare) and `/arcade heist` (gather a crew to rob Quokka's stash).
- The economy dashboard counts arcade winnings and losses.

## 6.17.8 — 2026-10-15

- `/work` has 100 new shifts, some borrowed from real oddball jobs (dog food taster, professional
  sleeper, golf ball diver…), others straight from the village and her attic.
- One more name makes SYNCS react: a very polite admirer she is flattered by, and not interested in.

## 6.17.7 — 2026-10-15

- Two new stickers she can post after her lines: a too-cool face in sunglasses, and a serene,
  fabulous one showing off her nails. A few of her show-off lines now come with them.
- Her new fabulous face is a server emote, and reacting to her with it counts as praise.

## 6.17.6 — 2026-10-14

- Reacting to her with more of the server's emotes now counts as a verdict: the pink heart, the
  yes sign, the agreeing face and her own warm faces read as praise; the disgusted, side-eye and
  jaded faces and her own outraged, disgusted and grumpy faces read as a complaint.

## 6.17.5 — 2026-10-14

- Her summer avatar catches the sun: warm shafts of light fall across her from the top-left,
  with dust floating through them and glinting as it crosses the light.

## 6.17.4 — 2026-10-14

- Her glitched face finally gets used: it flickers under her line when she comes back from a
  crash or a power cut in a bad state, gone the moment she pulls herself together, and at one
  other very rare moment.

## 6.17.3 — 2026-10-14

- Her seasonal profile pictures are now animated: petals drifting in spring, a glint across her
  sunglasses in summer, leaves falling in autumn, snow in winter.

## 6.17.2 — 2026-10-14

- Her online status can now switch to do-not-disturb on rare occasions, and goes back to normal
  afterwards.

## 6.17.1 — 2026-10-14

- Five new faces for SYNCS — formal, sad, confused, grumpy and horrified — as emotes in her
  lines and as the pictures she posts after them. Her absence notices now come in secretary mode,
  dead polls and empty quizzes get a properly sad face, and she looks puzzled when her name comes
  up out of nowhere.
- Her grumpy face joins the reactions she puts on hostile messages.

## 6.17.0 — 2026-10-14

- New `/admin warn`, for staff: a formal warning, sent privately to the member by DM with the
  reason, from the team rather than a named moderator. Warnings count for 90 days; from the third
  active one, staff are offered a one-hour timeout button. Nothing is posted in the channel.
- New `/admin warnings` to see someone's history, and `/admin unwarn` to revoke one (it stays in
  the history but no longer counts).

## 6.16.1 — 2026-10-14

- `/health` now posts its check-up in the channel for everyone to see, instead of only to the
  person who asked.

## 6.16.0 — 2026-10-14

- New `/health` command, for everyone: SYNCS's check-up, opened by a line in her voice. It shows
  the Pi's temperature (now, today, the last 7 days, the record), its load, memory, CPU speed and
  power warnings, her own memory and uptime, the Discord connection, the database's size and free
  disk space, and the power cuts, crashes and network outages of the last 30 days. Replaces the
  owner-only `/debug health`.
- `/help` is now two pages, switched with buttons: the commands, and how everything works.

## 6.15.2 — 2026-10-14

- Naming one of her favourite robots and SYNCS in the same message now always gets her answer
  about the robot, instead of a puzzled line about her name.
- The add-on now installs a prebuilt image from GitHub instead of compiling on the device, so
  updates no longer fill the disk with build cache.

## 6.15.1 — 2026-10-14

- 90 new lines for when people talk about SYNCS without tagging her: 30 puzzled ones, 30 comebacks
  for when someone is mean about her, and 30 happy ones for when her creator says her name.

## 6.15.0 — 2026-10-14

- SYNCS notices when people talk about her without tagging her ("syncs" or "sync"), every time: a
  puzzled "Eh ?", a hello back if she is greeted, and a sharp comeback if someone is mean about her.

## 6.14.3 — 2026-10-14

- A few Plynling lines and events are reworded.

## 6.14.2 — 2026-10-14

- SYNCS's robot heart is quicker again: she takes back her reaction, deletes her line or corrects
  her slip after 2 to 6 seconds instead of 5 to 9.

## 6.14.1 — 2026-10-13

- SYNCS's robot heart reacts every time, with no limit, and reacts with an emoji when one of them
  is named without talking to her (sometimes with a few words too).

## 6.14.0 — 2026-10-13

- SYNCS has a robot heart: some names make her react, and a very distant pen pal writes to her now
  and then.
- New morning fun facts, new status lines and a few new lines.
- The pictures SYNCS posts after her lines are no longer limited per channel or per day.

## 6.13.0 — 2026-10-13

- SYNCS sometimes posts a picture of herself right after one of her lines, matching what she just
  said (at most one every 30 minutes per channel, and 12 a day).

## 6.12.1 — 2026-10-13

- SYNCS's emotes were re-uploaded to the server: she uses the new ones.
- Five new faces: disgust (Quokka), overheating (heat records), rebooting (wake-ups), love and
  head over heels (not used yet).

## 6.12.0 — 2026-10-13

- Big brain of the week: every Monday at 10:00, SYNCS gives a role to the best quiz player of the
  past week and announces it in the quiz channel (`/config quiz-role`).
- Four of SYNCS's emotes removed from the server (sleepy, shocked, mama, jenote): she no longer
  uses them.

## 6.11.0 — 2026-10-13

- Plynling role: SYNCS can create and manage a role for every owner of a living Plynling
  (`/config plynling-role`). It comes with the adoption and leaves with the Plynling.

## 6.10.1 — 2026-10-13

- Her seasonal profile pictures are zoomed in a little when applied.

## 6.10.0 — 2026-10-12

- `/admin mute` and `/admin unmute` (staff): a Discord timeout of up to 28 days, with an optional
  reason for the audit log. When the bot can't do it, the reply says which permission or role is
  missing.

## 6.9.0 — 2026-10-12

- Typed shortcuts for the Plynling routine, sent as a plain message: `;pl` shows your card
  (`;pl @someone` theirs), `;pl visit @someone` knocks at their door, `;forage` and `;work` do what
  their commands do (`;pl forage` and `;pl work` too). A refusal answers for a few seconds, then
  disappears.

## 6.8.2 — 2026-10-12

- No visible change: the source files are reorganised into one folder per subsystem.

## 6.8.1 — 2026-10-11

- SYNCS now has 15 emotes of her own, one per mood (smug, sulking, outraged, sleepy…), and uses
  them: in about forty new lines, and in her reactions.

## 6.8.0 — 2026-10-11

- SYNCS's profile picture now follows the seasons: blossoms in spring, sunglasses in summer, leaves
  and a scarf in autumn, snow in winter. It changes on the first day of each season.

## 6.7.1 — 2026-10-11

- 20 new lines for SYNCS's Wednesday weekend poll, 20 for its result and 20 for when nobody votes.
- 20 new welcome lines. Someone rejoining the server now gets the same welcome as a newcomer.
- 30 new status lines for when SYNCS sits in a voice call.
- 100 new lines for what SYNCS says after a long voice get-together.
- 40 new lines for when someone throws her out of a voice call.
- 30 new lines for when another bot is in the voice call.
- 20 new lines for when SYNCS sends the owner to bed.

## 6.7.0 — 2026-10-11

- With the owner in a voice channel, SYNCS joins much more willingly (two people are enough,
  90% chance, a second chance if he arrives late), follows him between channels, and sometimes
  leaves when he does.
- Better odds with her aunt there (80%), and the owner's odds during a session she organised.
- Her status shows when she's in a voice call.
- No joining at night, except with the owner.
- Less regular join and leave times, with the same average stay.
- Thrown out of a call, she either sulks for the rest of the day or comes straight back, once.
- For a Game or Movie session, SYNCS sits in voice a couple of minutes before the start, and the
  session's title shows under the voice channel's name while it runs.
- Her status shows whose stream she is "watching".
- Another bot in the call halves her odds of joining, and she says so.
- Late at night in a call with the owner, she sends him to bed.
- Now and then her mic and headset icons flicker for a moment.
- Time spent in voice with her is recorded for a future monthly report.

## 6.6.1 — 2026-10-10

- SYNCS joins busy voice channels more often (66% of gatherings instead of 30%).

## 6.6.0 — 2026-10-09

- Roll call for Game and Movie sessions: a ping for whoever is late ten minutes in, then a tally
  (who came, who was late, how many never showed).
- Weekend poll every Wednesday evening; anyone who voted for the winning evening can turn it into
  a session.
- Newcomers get a welcome (or a welcome back) in reply to Discord's join message.
- SYNCS sometimes sits in a busy voice channel, muted and deafened, and her end-of-session line
  changes when she was there.

## 6.5.1 — 2026-10-09

- The voice spectator line now fits the channel: Général, Gaming (both channels), Cinéma and
  Étude/Travail each get their own lines.

## 6.5.0 — 2026-10-09

- Voice spectator line after long voice sessions.
- SYNCS flinches at the name Synthia.
- Gemini prompts for the emote pack and the seasonal avatars (docs only).

## 6.4.0 — 2026-10-09

- Corrupted wake lines after a power cut or a crash, edited clean after 2 minutes or as soon as
  someone speaks.
- A rare easter egg on her chatter.

## 6.3.0 — 2026-10-09

- Pi health: real CPU temperature, wake lines after a power cut or a crash, router outages.
- `/debug health`.

## 6.2.4 — 2026-10-09

- Quiz: 40 more intro, win and wrong-answer lines.
- Plynling events: the « anniversaire » event is removed.

## 6.2.3 — 2026-10-09

- More quiz questions.

## 6.2.2 — 2026-10-09

- More quiz questions.

## 6.2.1 — 2026-10-09

- Quiz: typos fixed in five questions.

## 6.2.0 — 2026-10-09

- Pop quiz: questions with answer buttons, categories and `/quiz leaderboard`.
- The morning hello survives restarts.

## 6.1.2 — 2026-10-09

- Version bump only.

## 6.1.1 — 2026-10-09

- Plynling events: the broken mirror is retold without superstition.

## 6.1.0 — 2026-10-09

- `/config`: game, main and idle channels, and extra `/shame` voters.

## 6.0.3 — 2026-10-08

- Plynling events: wave 8, 181 CK3-inspired events.
- Religious and superstitious scenes rewritten.

## 6.0.2 — 2026-10-08

- Plynling events: picking a choice refreshes the card it was opened from.

## 6.0.1 — 2026-10-08

- Plynlings: temporary stat lessons, stress shown on the card, sweep on demand.

## 6.0.0 — 2026-10-08

- Plynling events: review fixes and adult-trait balance.

## 5.20.0 — 2026-10-08

- More lines.

## 5.19.0 — 2026-10-08

- Livelier bot, especially at night: the 3 a.m. line, idle fillers, a wake-up line after a restart,
  more varied presence.

## 5.18.12 — 2026-10-08

- New easter egg.

## 5.18.11 — 2026-10-08

- More lines.

## 5.18.10 — 2026-10-08

- More lines.

## 5.18.9 — 2026-10-08

- More lines.

## 5.18.8 — 2026-10-08

- More lore.

## 5.18.7 — 2026-10-08

- New emotes.

## 5.18.6 — 2026-10-07

- More lore.

## 5.18.5 — 2026-10-07

- Plynling events waves 2–7 merged with the Synthia lore.

## 5.18.4 — 2026-10-07

- Plynling traits show their icons.

## 5.18.3 — 2026-10-07

- Plynling trait icons: 51 CK3-style tiles.

## 5.18.2 — 2026-10-07

- Plynling events: waves 2 to 7, story cycles, rewards and crises.

## 5.16.2 — 2026-10-07

- Synthia name lore in the status lines, a fun fact and the breakdown.

## 5.16.1 — 2026-10-07

- Plynlings: each swept Plynling gets its own database scope; card paths defer before touching the
  database.

## 5.16.0 — 2026-10-07

- Plynling journal keeps up to 500 moments.
- The mascot decides which events are due.

## 5.15.2 — 2026-10-07

- Plynling events: cleanup pass.

## 5.15.1 — 2026-10-06

- Plynling events: content wave 1 (10 events).
- Dropped a growing-up guard now covered by the stage-moment window.

## 5.15.0 — 2026-10-06

- Plynling events: social engine with responses, follow-ups and owner-only choices; big moments,
  on-action events, a first event chain and social stories.

## 5.14.0 — 2026-10-06

- Plynling stress: stats, decay, care relief, modifiers and mental breaks, shown on the card and in
  the stories; debug tools.

## 5.13.1 — 2026-10-06

- Plynling events: fixes from the phase 2 review.

## 5.13.0 — 2026-10-06

- Plynling life events (phase 2).

## 5.12.0 — 2026-10-06

- Plynling personality: traits, stats and title (phase 1).
- The hourly sweep no longer re-adds trimmed stage moments.

## 5.11.26 — 2026-10-05

- Version bump only.

## 5.11.25 — 2026-10-05

- `/debug emote`.
- More interrogation, yes/no and absence lines.

## 5.11.24 — 2026-10-05

- Reordered the bot's line pools.

## 5.11.23 — 2026-10-05

- More lines.

## 5.11.22 — 2026-10-05

- Fixed some lines.

## 5.11.21 — 2026-10-05

- Plynling events are announced in the game channel.

## 5.11.20 — 2026-10-05

- More lines.

## 5.11.19 — 2026-10-05

- More morning lines, animated sparkle.

## 5.11.18 — 2026-10-05

- The line picker's memory is global across channels; morning pools rotate daily.

## 5.11.17 — 2026-10-05

- Morning hello message.

## 5.11.16 — 2026-10-02

- Version bump only.

## 5.11.15 — 2026-10-02

- One more channel excluded from XP.

## 5.11.14 — 2026-10-02

- More personal lines; typos and stale lines fixed after a voice review.

## 5.11.13 — 2026-10-02

- One more known member's gender.

## 5.11.12 — 2026-10-02

- Version bump only.

## 5.11.11 — 2026-09-30

- Fixed a visit claim that could stay stuck.
- `/pl` as a shortcut for `/plynling`.
- No more rock emoji on the hide-and-seek buttons.

## 5.11.10 — 2026-09-30

- Version bump only.

## 5.11.9 — 2026-09-30

- New Ping-Qilin.

## 5.11.8 — 2026-09-30

- Version bump only.

## 5.11.7 — 2026-09-30

- Plynling launch pairing fixes.

## 5.11.6 — 2026-09-30

- Plynlings' production launch preparation.

## 5.11.5 — 2026-09-30

- Version bump only.

## 5.11.4 — 2026-09-30

- Visits no longer write « Visited » / « Hosted » journal entries.

## 5.11.3 — 2026-09-30

- No more emojis on the Plynling card's passions and controls.

## 5.11.2 — 2026-09-30

- Capitalised the card's owner and accessory lines.

## 5.11.1 — 2026-09-30

- Aligned the card's mood line with its bars.

## 5.11.0 — 2026-09-30

- Aligned the Plynling card's three bars.

## 5.10.16 — 2026-09-30

- Guard against a Plynling with no recorded morning.

## 5.10.15 — 2026-09-30

- Plynling sickness: medicine and the « Soigner » button; a sick Plynling eats half, can't play or
  visit; the owner is told, and illness deaths are marked.
- `/admin plynling cure` and `/debug plynling`.

## 5.10.14 — 2026-09-30

- Plynling hygiene: the « Hygiène » bar, the « Laver » button and dirty / sick pictures.

## 5.10.13 — 2026-09-30

- Plus ou moins: a seventh try and a guess history.
- Visit stories can skip to the end.
- Compatibility, widened to -20..+20, decides where a Plynling pair ends up.
- Twelve theme icons redrawn.

## 5.10.12 — 2026-09-30

- `/leaderboard` is open to everyone again.

## 5.10.11 — 2026-09-30

- Pixel icons for the sets and every cosmetic.

## 5.10.10 — 2026-09-29

- Pixel icons for the 40 collectibles.

## 5.10.9 — 2026-09-29

- Economy tweaks, more lines.

## 5.10.8 — 2026-09-29

- Reworked some lines.

## 5.10.7 — 2026-09-29

- Text fix.

## 5.10.6 — 2026-09-29

- A sad visit no longer ends « playfully ».

## 5.10.5 — 2026-09-29

- Version bump only.

## 5.10.4 — 2026-09-28

- Every visit conversation rewritten as a short scene.

## 5.10.3 — 2026-09-28

- Both Plynlings talk on every visit step.
- One cosmetic removed.

## 5.10.2 — 2026-09-28

- More visit conversations around taught passions.

## 5.10.1 — 2026-09-28

- More visit conversations.

## 5.10.0 — 2026-09-28

- More visit conversations.

## 5.9.1 — 2026-09-28

- Visit conversations written as whole scripts.

## 5.9.0 — 2026-09-28

- Smaller visit sprites and a way back to the start.

## 5.8.0 — 2026-09-28

- Visits told as eight-step conversations with faces.

## 5.7.0 — 2026-09-28

- Plynling passions and five-beat visit stories.

## 5.6.4 — 2026-09-28

- More lines.

## 5.6.3 — 2026-09-28

- `/admin dashboard`, with the economy recorded day by day.
- Visits play as a little story.

## 5.6.2 — 2026-09-27

- Every Plynling gets little arms (art v4).

## 5.6.1 — 2026-09-27

- `/admin pebble` and `/admin stats`.

## 5.6.0 — 2026-09-27

- Insectes collection.

## 5.5.3 — 2026-09-25

- Plynling cosmetics: weekly shop rotation, buying, crafting, the wardrobe; shown on the card, the
  grave and the inventory.

## 5.5.2 — 2026-09-25

- Doré renamed Girolle, Mystique renamed Mycène.

## 5.5.1 — 2026-09-25

- Lentin du chêne renamed Shiitake.

## 5.5.0 — 2026-09-25

- Foods get their mushroom pictures.

## 5.4.26 — 2026-09-25

- Feeding and petting move to the card; forage gets its own message; the pet cooldown is shown.
- The game is renamed Pierre-papier-ciseaux.
- The bot uploads its mushroom emojis itself.
- Inventory and collection book tidied.

## 5.4.25 — 2026-09-25

- Champignons collection; the collection is an interactive book.

## 5.4.24 — 2026-09-25

- Commands regrouped by whose thing it is (`/plynling`, `/inventory`, `/admin`, `/config`, `/debug`).

## 5.4.23 — 2026-09-25

- Inventory and collections: item catalog, shop, pantry, giving, foraging, collection book, trade
  offers and selling.

## 5.4.22 — 2026-09-25

- A Plynling's partner is shown on its card.

## 5.4.21 — 2026-09-25

- Plynling relationships, grown by visits; `/plynling relations`.

## 5.4.20 — 2026-09-25

- Happiness matters: mood changes what meals are worth, and a happy Plynling may bring back a gift.

## 5.4.19 — 2026-09-25

- Plynling badges and `/plynling journal`.

## 5.4.18 — 2026-09-25

- `/plynling play` and `/plynling visit`, with rewards.

## 5.4.17 — 2026-09-25

- `/plynling abandon`, `/plynling list`, Plynlings sleep at night, anyone can feed a Plynling at
  double the price.

## 5.4.16 — 2026-09-25

- The Coprin, a second rare Plynling.

## 5.4.15 — 2026-09-25

- A baby drawing for every species.

## 5.4.14 — 2026-09-25

- Plynling life stages (2 days, 14 days, 6 months), shown on the card.

## 5.4.13 — 2026-09-25

- The warning DM moves to 3 hours before death.

## 5.4.12 — 2026-09-25

- Hunger life halved to 2 days, happiness to 36 hours.

## 5.4.11 — 2026-09-25

- The gender sign moves out of the card heading.

## 5.4.10 — 2026-09-25

- No more starvation countdown in the warning DM.

## 5.4.9 — 2026-09-25

- No more starvation countdown on the card.

## 5.4.8 — 2026-09-24

- Idle animation for every Plynling (art v3).

## 5.4.7 — 2026-09-24

- Every Plynling line written in both genders.
- Each mushroom Plynling gets its own shape (art v2).

## 5.4.6 — 2026-09-24

- Plynling gender.

## 5.4.5 — 2026-09-24

- `/plynling help`.

## 5.4.4 — 2026-09-24

- Plynling graveyard.

## 5.4.3 — 2026-09-24

- Hourly Plynling sweep.

## 5.4.2 — 2026-09-24

- Plynling management commands.

## 5.4.1 — 2026-09-24

- Basic Plynling care commands.

## 5.4.0 — 2026-09-24

- Economy commands (cailloux).

## 5.3.0 — 2026-09-24

- Plynling database tables.

## 5.2.0 — 2026-09-24

- Plynling art export.

## 5.1.0 — 2026-09-24

- Version bump only.

## 5.0.1 — 2026-09-24

- Plynlings core: creature, timing, rarity, foods and currency.

## 5.0.0 — 2026-09-24

- Plynling plan and sprites.

## 4.9.2 — 2026-09-24

- Long user text no longer breaks cards silently.

## 4.9.0 — 2026-09-23

- Internal refactoring: shared helpers.

## 4.8.20 — 2026-09-22

- `/leaderboard` temporarily removed.

## 4.8.19 — 2026-09-10

- Response tweaks.

## 4.8.18 — 2026-09-07

- More emotes count as good / bad bot reactions.

## 4.8.17 — 2026-09-04

- More emotes.

## 4.8.16 — 2026-08-20

- Number tweaks.

## 4.8.15 — 2026-08-12

- Small easter egg.

## 4.8.14 — 2026-08-12

- `/yesno`.

## 4.8.13 — 2026-08-11

- Command visibility fixed.

## 4.8.12 — 2026-08-11

- Emote id fixed.

## 4.8.11 — 2026-08-11

- `/tell` is global.

## 4.8.10 — 2026-08-11

- Version bump only.

## 4.8.9 — 2026-08-10

- New taunt.

## 4.8.8 — 2026-08-10

- More lines, reorganised.

## 4.8.7 — 2026-08-10

- More cues.

## 4.8.6 — 2026-08-10

- Version bump only.

## 4.8.5 — 2026-08-10

- Better cue and frame detection.

## 4.8.4 — 2026-08-10

- Bot feedback verdict miscalculation fixed.

## 4.8.3 — 2026-08-10

- One more channel excluded from XP by default.

## 4.8.2 — 2026-08-10

- A category on the wall of shame.

## 4.8.1 — 2026-08-10

- `/help` was too long.

## 4.8.0 — 2026-08-10

- `/config` commands.

## 4.7.8 — 2026-08-10

- Reworked some lines.

## 4.7.7 — 2026-08-10

- Version bump only.

## 4.7.6 — 2026-08-09

- `/shame` restricted to admins.
- Rival-bot detection catches deferred slash-command replies.
- « Mean » emotes fire again.

## 4.7.5 — 2026-08-09

- More lines.

## 4.7.4 — 2026-08-09

- Avatar display fixed.

## 4.7.3 — 2026-08-09

- Emote id fixed.

## 4.7.2 — 2026-08-09

- Wall of shame UI tweaks.

## 4.7.1 — 2026-08-09

- Emote fixed.

## 4.7.0 — 2026-08-09

- Commands to add and remove XP.

## 4.6.1 — 2026-08-09

- New voice XP curve.

## 4.6.0 — 2026-08-09

- Wall of shame (`/shame`).

## 4.5.0 — 2026-08-09

- Voice XP exploit fixed.

## 4.4.2 — 2026-08-09

- Level-ups earned in voice are announced in the voice channel.

## 4.4.1 — 2026-08-07

- Minor tweaks.

## 4.4.0 — 2026-08-07

- `/giveaway`.

## 4.3.1 — 2026-08-07

- « Invalid Form Body » error fixed.

## 4.3.0 — 2026-08-07

- Leaderboard filters.

## 4.2.1 — 2026-08-07

- Reactions and voice time on the leaderboard.

## 4.1.6 — 2026-08-07

- Version bump only.

## 4.1.5 — 2026-08-07

- `/level` and `/leaderboard` rebuilt with Components V2.
- More channels excluded from XP.

## 4.1.4 — 2026-08-07

- Detects shutdown threats that name her.

## 4.1.3 — 2026-08-07

- Level-up card.
- Spam channels excluded from XP.

## 4.1.2 — 2026-08-07

- Level-up announcement as an embed card.
- One-time XP reset.

## 4.1.0 — 2026-08-07

- Voice channel XP.
- Commands no longer crash in DM.
- Reacts when threatened.

## 4.0.0 — 2026-08-07

- XP system.

## 3.2.8 — 2026-08-06

- Minor tweaks.

## 3.2.7 — 2026-08-06

- No longer copies emotes on another bot's message.

## 3.2.6 — 2026-08-06

- Family member recognition.

## 3.2.5 — 2026-08-06

- More greetings.

## 3.2.4 — 2026-08-06

- Reacts when the owner is mean to her.

## 3.2.3 — 2026-08-06

- More lines and emotes.

## 3.2.2 — 2026-08-06

- Internal refactoring: custom emotes.

## 3.2.1 — 2026-08-06

- More lines.

## 3.2.0 — 2026-08-06

- Jealousy when a rival bot is praised.

## 3.1.5 — 2026-08-05

- More lines.

## 3.1.4 — 2026-08-05

- Version bump only.

## 3.1.3 — 2026-08-05

- Weekly and monthly filters on `/goodbot`.
- Thumbs up / down count as good / bad bot.

## 3.1.1 — 2026-08-05

- Date filter on `/emotestats`.

## 3.1.0 — 2026-08-05

- Good bot / bad bot verdicts are recorded.

## 3.0.1 — 2026-07-30

- Greeting cue tweaks.

## 3.0.0 — 2026-07-30

- Messages are weighed by tone (mean, nice, greeting, negation) instead of single cues.

## 2.2.2 — 2026-07-29

- Version bump only.

## 2.2.1 — 2026-07-28

- Reaction tweaks.
- SQLite vulnerability fixed.

## 2.2.0 — 2026-07-28

- The bot sometimes reacts to messages.

## 2.1.2 — 2026-07-28

- Presence line format fixed.

## 2.1.1 — 2026-07-28

- More lines.

## 2.1.0 — 2026-07-28

- Presence lines.

## 2.0.0 — 2026-07-28

- Typing delay before speaking, and a memory of recent lines so she doesn't repeat herself.

## 1.6.4 — 2026-07-24

- Version bump only.

## 1.6.3 — 2026-07-24

- `/dm`.

## 1.6.2 — 2026-07-24

- Reply feature on `/tell`.

## 1.6.1 — 2026-07-24

- Announcements are anonymous by default.

## 1.5.10 — 2026-07-01

- `/tell`.
- The owner is notified by DM when `/absent`, and can reply.
- Better at recognising being mistaken for another bot.
- More lines.

## 1.5.9 — 2026-06-30

- Easter egg trigger works for everyone.

## 1.5.8 — 2026-06-29

- « Unavailable » mode.

## 1.5.7 — 2026-06-29

- More lines.

## 1.5.6 — 2026-06-29

- More lines.

## 1.5.5 — 2026-06-29

- Replies when mistaken for someone else.

## 1.5.4 — 2026-06-28

- Event description fixed when moving a session card.

## 1.5.3 — 2026-06-28

- Participant list on Discord events.

## 1.5.2 — 2026-06-28

- Logging in event management.

## 1.5.1 — 2026-06-28

- Field size fixed.

## 1.5.0 — 2026-06-28

- Sessions sync to native Discord scheduled events.

## 1.4.2 — 2026-06-28

- Minor tweaks.

## 1.4.1 — 2026-06-28

- Internal refactoring of the bot service.

## 1.3.3 — 2026-06-26

- Emote leaderboard reworked.
- Greetings trigger when she is mentioned.
- More lines.

## 1.3.2 — 2026-06-26

- Easter egg.

## 1.3.1 — 2026-06-26

- Emote counter, more lines.

## 1.3.0 — 2026-06-26

- Nice talk.

## 1.2.12 — 2026-06-25

- Personalised comebacks weigh more.

## 1.2.11 — 2026-06-25

- Typo fixed, easter egg tweak.

## 1.2.10 — 2026-06-25

- Mention handling.

## 1.2.9 — 2026-06-25

- More replies, some personalised.

## 1.2.8 — 2026-06-25

- Version bump only.

## 1.2.7 — 2026-06-25

- Emojis in reminder messages.

## 1.2.6 — 2026-06-25

- More replies.

## 1.2.5 — 2026-06-25

- Personalised roasts.

## 1.2.4 — 2026-06-25

- Easter egg test config removed.

## 1.2.3 — 2026-06-25

- More time between replies.

## 1.2.2 — 2026-06-25

- Typing speed tweaks.

## 1.2.1 — 2026-06-25

- More replies, easter egg.

## 1.1.10 — 2026-06-23

- Polls close automatically.
- More replies.

## 1.1.9 — 2026-06-19

- Poll delete command.

## 1.1.8 — 2026-06-19

- The first option of a vote is no longer wiped.

## 1.1.7 — 2026-06-19

- Category polls.

## 1.1.6 — 2026-06-19

- Typo fixed.

## 1.1.5 — 2026-06-19

- Minor tweak.

## 1.1.4 — 2026-06-19

- Roast replies.

## 1.1.3 — 2026-06-19

- Polls convert to sessions.
- Session status, and a notification when a session is cancelled.

## 1.1.2 — 2026-06-18

- Poll listing.

## 1.1.0 — 2026-06-18

- All tied slots shown when a poll ends in a tie; poll design tweaks; the time picker no longer
  offers elapsed hours.

## 1.0.6 — 2026-06-18

- Version bump only.

## 1.0.5 — 2026-06-18

- Version number in the `/help` footer.

## 1.0.4 — 2026-06-18

- `/poll`.

## 1.0.3 — 2026-06-17

- Version bump only.

## 1.0.2 — 2026-06-17

- `/help`.

## 1.0.1 — 2026-06-17

- Packaging only.

## 1.0.0 — 2026-06-17

- First release as a Home Assistant add-on: session scheduling wizard, session cards with edit and
  cancel, `/list`, reminders.
- Globalization fix for Paris time.
