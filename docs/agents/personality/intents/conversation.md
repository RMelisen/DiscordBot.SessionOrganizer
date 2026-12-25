# Personality — intents: the conversation

Part of the personality subsystem: read `docs/agents/personality.md`, then
`docs/agents/personality/intents.md` (the order, where each intent is read, how a message is read)
first. Intents about the exchange itself: what is said to her, and how she takes it.

- **`DemandApology`** (« excuse-toi », « dis pardon », « tu me dois des excuses », « des excuses ? »): she
  refuses (`IntentLines`); Papa gets her apology (his twin). Never right after « je », « lui », « il »,
  « a »… (`_notDemandAfter`): « je lui dis pardon », « il m'a demandé pardon » stay `Apology`.
  Taking a jab back is `Apology` too, closing a message of six words at most (`_backpedalPhrases`:
  « je rigolais », « c'était pour rire mdr »; not « je rigolais avec Luca hier »).
- **`ShutUp`** (« chut », « tais-toi », « silence », « la ferme », « ferme ta bouche »): in six words at
  most; « chut », « silence », « boucle-la », « laisse-nous », « arrête », « lâche-moi », « calme-toi » only as the whole message (compared
  squashed), except « chut » then what she is called, in ten words at most (`_chutAddress`: « chut vil
  amas de chrome », not « chut, il dort »); « tu parles trop » only closing (« … trop vite » is something else). A « non » opening the
  message refuses what she said and doesn't cancel the hush (« non, tais-toi »). She answers once, then keeps quiet in that channel for
  `ChatHush.Quiet` (30 min). **Told she wasn't the one spoken to** is the same hush, in ten words at most
  (`_notAskedPhrases`: « on ne t'a rien demandé non plus », « on ne te l'a pas demandé », « je ne t'ai pas mentionnée », « je parlais pas à
  toi », « c'était pas pour toi », « on t'a pas demandé ton avis » — read before `Opinion`, « mêle-toi de tes
  affaires », « occupe-toi de tes oignons », « t'es pas concernée »; « ça te regarde pas » and « ça te concerne
  pas » only closing: « ça te regarde pas trop, ce jeu ? » asks), both with and without the « ne » written French keeps; never « qui t'a
  demandé » (« … de remonter le sondage ? ») or « je te parlais pas » (« … de ça » is said to her). **`ChatHush`** is one singleton shared by `ChatterService` (every path; a
  reply or mention gets a `StreakSulkReactions` emote, counted `hushed`; her name and the eggs, nothing),
  `RobotHeartService` and `RivalryService`'s mutters (the silent reaction stays). Papa is never refused,
  and his « chut » holds for the others. Inabot and shutdown threats still come before the gate. « ta
  gueule » stays an insult: a mean message reads no intent, so the shush words stay weak cues, and « tais »
  is no mean cue at all (« TAIS-TOI ! » would reach the threshold on emphasis alone); an insult beside it
  still counts. Papa's twin is barely a word, a little hurt (« ... », « Désolée... », an emote). Not in game.
- **`Yes` / `No`**: a reply that is only a yes or a no (`MessageCues.ReadAnswer`: « oui », « bah non »,
  « carrément », « pas du tout », « oui merci »; fillers dropped, repeats folded, never with a `?`, never
  mixed), **under one of her messages that asked something** (a `?` in it). The one pair `ReadIntent`
  never returns: a bare « oui » under a statement stays `LowEffort`, and under a post with its own
  context line (« oui » under the late call) it gets that line instead — except from Papa, who has no
  context lines. Reply path only. `IntentLines[Yes]` / `[No]` must suit any question she asks,
  rhetorical ones included.
- **Open answers** (not an intent): a reply of one to five words, unasked, not about her (no « tu »,
  « toi »…), that no intent read (`MessageCues.ReadShortAnswer`: « Java », « 8 jours », « ça s'appelle
  comme ça »), under one of her messages with a `?`, gets `OpenAnswerLines` instead of a roast, its
  words quoted back as `{2}` (sanitised, muted, always inside « »). After question / low effort, so
  « ok » stays `LowEffort` and her post's context line still wins; never Papa, never a mean reply.
  Counted `open-answer`. Like the yes-or-no pools, every line must suit a rhetorical question.
- **`DoYouLoveMe`** (« tu m'aimes ? », « tu me détestes ? », « tu m'en veux ? », « je suis ta préférée ? »),
  closing or before `_lovesMeFollowers`, with or without a `?`; « on est amis ? » too. « tu me hais ? »
  scores mean, but `MessageCues.IsMean` lets it (and `RateMe`'s « je suis moche ? ») through: a
  worry, not an insult. **`RememberMe`** (« tu te souviens de
  moi ? », « comment je m'appelle ? », « c'est quoi mon pseudo ? »; « tu me connais », « je suis qui »
  only asked: « tu me connais, je suis toujours en retard » says "you know me"). Both are **answered
  from her records** in a guild (`ChatterService.TryAnswerFromRecords`, off the gateway handler, like
  the fact lines but without their roll or gate: they were asked). Love counts **the last 30 days
  only** (`BotFeedbackService.GetTallyAsync`, the daily buckets), so a grudge can be worked off: more
  bad bots than good ones → `DoYouLoveMeGrudgeLines` (`{2}` = « 3 bad bot en 30 jours », the window
  quoted so the number stays true); more good ones →
  `DoYouLoveMeTreasureLines` (never a number, the treasure is hinted); a fact → one of
  `RememberMeOpeners` (the name, the answer to « comment je m'appelle ? », untagged) then that fact's
  `ChatFactLines` line (all-time, through `RecapService`). Nothing applies, a DM, or a failed read: `IntentLines[DoYouLoveMe]` (a teasing
  non-answer that suits love and hate alike) or `IntentLines[RememberMe]` (every line says `{0}`).
  Papa gets his twins, Tata `TataIntentLines`; neither reads the records.
- **`AreYouUpset`** (« t'es fâchée ? », « tu boudes ? », « t'es triste ? », « t'es jalouse ? », « tu me fais
  la tête ? »): only asked, closing or before `_upsetFollowers` (« t'es triste » said flat is slang for
  lame). Soothing it is the same reading, said (« boude pas », « sois pas fâchée », « jalouse ? », « t'es
  jalouse »): whole message only. Denial that confirms; Papa's twin can't hold it and it's never him.
- **`WhatsYourProblem`** (« c'est quoi ton problème », « t'as un problème avec moi ? »), **`YouDontKnowMe`**
  (« c'est mal me connaître », « tu me connais pas », « tu sais rien de moi »; asked, « tu me connais pas ? » stays
  `RememberMe`) and **`BackAtYou`** (« je te retourne / renvoie le compliment », « toi-même », « parle pour toi », « c'est celui qui dit qui
  est »): someone answering her back, each with its pool, in `BotResponses.Replies.Conversation.cs`. `WhatsYourProblem` closes
  the message or comes before `_whatsYourProblemFollowers` (« … avec ce boss ? », « t'as un problème de ping ? »
  are something else), with or without a `?`; the other two in ten words at most, « toi-même » closing a sentence
  (« fais-le toi-même demain »). All three are in `RoomIntents`: people say them to each other. Papa has no
  twins for them, so he goes on to his own pools.
  Also the French classics: « dit celle qui… », « dit la bot qui… », « c'est l'hôpital qui se fout de la
  charité », « venant de toi », « c'est toi qui dis ça ? », « regarde-toi » (closing, or « … dans un miroir »;
  « regarde-toi ce clip » isn't). « toi aussi » is a riposte only with a word that makes it one (« oh toi aussi visiblement », « … apparemment »,
  « … on dirait »): alone it answers « bonne nuit ».
- **`Scam`** (« quelle arnaque », « c'est truqué », « les dés sont pipés », « tu triches », « tu m'as volé »,
  « rends-moi mes cailloux », « c'est du vol », « remboursez », « arnaqueuse »): cheated by
  her games, her shop or her draws, she defends the house (`IntentLines[Scam]`, `BotResponses.Replies.Conversation.cs`).
  Eight words at most (« y a une arnaque qui tourne sur Steam, faites gaffe » warns the room) and not negated
  (« c'est pas une arnaque »). No plural « arnaques » (« attention aux arnaques » warns), no bare « rembourse »
  (« je te rembourse demain » pays back), no bare « pipé »; « c'est du vol » with no flight after it (« … plané »,
  « … en planeur »); cheating not after « que » (« avoue que t'as triché » is `Disbelief`). No Papa twin.
- **A compliment claimed** (« je te fais un compliment », « c'était un compliment ») is no intent: a
  `_nicePhrases` entry, answered by `NiceReplies`.
- **`Down`**: feeling low, said about themselves: « je suis (trop) triste », « je me sens mal »,
  « j'en peux plus », « j'ai pas le moral », « ça va pas fort », « sale journée ». She drops the pinch
  and offers something to hold on to, the way an old uncle with a teapot would, in her own images
  (`IntentLines[Down]`; Papa's twin turns the comfort toward him). The guards: never while laughing
  (« j'en peux plus mdr »); « je pleure » is left out, being mostly laughter in chat; the day phrases and
  « ça va pas » only when said, not asked (« t'as passé une sale journée ? »); « ça va pas » closing only
  (« … la tête », « … ce soir » are something else); « seul », « mal », « vide » closing only (« je suis
  seul en vocal », « je suis mal placé »); « je suis pas bien », « ça va mal » closing only; the whole
  answer to her « et toi ? » past a « bof » (`_downAnswers`: « pas bien », « bof pas trop bien »; not
  « pas ouf », which also judges her line). Wanting to die (« j'ai envie de mourir ») gets this comfort
  rather than `Sharing`'s « euh… ok ? ». A sad message often swears (« journée de merde »), so
  `MessageCues.IsMean` lets `Down` through the mean check like `Disbelief` — unless it speaks to
  someone (`MessageCues.SpeaksToSomeone`): « j'en ai marre de toi » stays an insult.
  Bad news of theirs counts too (`_badNewsPhrases`: a job, a breakup, an exam, their health, a night
  without sleep), closing the sentence or before when it happened: « il m'a quitté en pleine game » and
  « je me suis fait virer du vocal » are the game. « je suis fatigué » stays `Sharing`.
- **`Grief`** (`MessageCues.WholeMessage`): someone or an animal of theirs has died. Apart from `Down`,
  whose lines say trees look dead in winter and talk of games gone wrong. « mon / ma / notre » + who
  can be lost (`_lovedOnes`, a Plynling included; never « perso », « PC », « équipe », « souris ») + how it is
  said, closing or before when it happened: « mon chat est mort de rire », « … au premier round »,
  « … dans Red Dead » are not. Also « j'ai perdu ma grand-mère », « la mort de mon père », « faire piquer mon
  chat ». Never asked, never while laughing. Her lines carry **no jab, no command and no word on who
  it was** (person, pet or Plynling), and `IsMean` lets it through like `Down`.
- **Missing her** (« tu m'as manqué », « tu me manques ») is `Love`, from the same pool.
- **`AreYouThere`**: « t'es là ? », « tu dors ? », « y a quelqu'un ? », closing the message or its
  question or followed by `_thereFollowers` (« t'es là ce soir ? » asks whether she'll come,
  « t'es la meilleure » is a compliment); « réveille-toi » in a short message; called back (« syncs reviens », « reviens parmi nous stp »),
  as the whole message give or take a « stp » (`_comeBackAlone`: not « je reviens », « reviens demain »); her name alone with a
  `?` (« syncs ? »); « allô » opening a message with nothing but `_alloFollowers` after it (not « nan
  mais allô » or « allô quoi », the meme); « youhou » alone, « hello ? » alone asked. Broken rather than
  gone, closing too: « t'as crash ? », « tu bugs ? », « t'es cassée ? » (no « t'as planté », the
  garden's « t'as planté quoi ? »). Her silence noticed, closing too: « tu m'ignores ? », « tu réponds plus ? », « t'es
  morte ? » (not « … à ma question ? », which is `AnswerMe`, not « t'es morte de rire »). No « tu
  m'entends » / « tu me reçois »: voice-chat checks. Not after « que », « quand », « si »: « heureusement que
  t'es là » is kind. « t'es où ? » and « où es-tu ? » ask where she is:
  `WhatAreYouDoing`, not this.
- **`AnswerMe`**: the answer she didn't give, wanted. « réponds à ma question », « t'as pas répondu »,
  « j'attends ta réponse », « tu esquives » (closing or before `_answerMeFollowers`: « tu esquives bien
  ses attaques » is the game), « réponds ! » alone, or any form of « répondre » with « ma question »
  (« pourquoi tu réponds pas à ma question ? »), never after « il », « elle », « on », « personne »
  within three words. Fifteen words at most. Read after `AreYouThere`, so « tu réponds plus ? » stays
  there. She didn't forget, she chose (`IntentLines[AnswerMe]`); Papa's twin is sorry she missed it.
- **`Crush`**: her love life, asked (« t'es célibataire ? », « t'as un crush ? »). Denial that
  confirms, hinted, never « mon crush ». No « il te plaît » or « ton type de » (the game). The short
  forms « tu kiffes qui ? », « t'aimes qui ? », « t'as quelqu'un ? » only close the message or come
  before `_crushFollowers`: « t'as quelqu'un pour jouer ? », « tu kiffes qui en jungle ? » are the game.
- **`Bored`**: « je m'ennuie », « on fait quoi ? » (closing only), in a message of ten words at most,
  cancelled by a negator around it, never followed by « de » (« je m'ennuie de toi » misses someone).
  « y a rien à faire » closes the message or a sentence, or comes before `_nothingToDoFollowers`
  (« … ce soir » is bored, « … contre ce boss » is hopeless). No bare « rien à faire »: « j'en ai rien
  à faire » doesn't care. She points at `/arcade`, `/tonight`, `/wouldyourather`…
- **`Thanks`**: « merci », « c'est gentil », anywhere; « ty », « thx » only as a reply of three words
  at most. Cancelled by a negator before (« non merci ») and skipped right after « va », « bien »…
  (« ça va, merci » is an answer's politeness).
- **`Disbelief`**: « fais genre », « mon œil », « mais oui c'est ça », « avoue », « t'es grillée »,
  « tu rougis » — typically right after one of her denials (a `Crush` line, a robot-heart answer).
  Six words at most, never after « il », « elle », « on » (« il fait genre il sait jouer ») or « j' »
  (« j'avoue » means « true »: `YouAreRight`). No « oui bien sûr », which is meant. Asking for proof
  as the whole message counts (`_disbeliefAlone`: « preuve ? », « sources ? », « prouve-le »). Doubt asked counts:
  « t'es sûre ? » closing with a `?` (« t'es sûre que tu viens ? » is a plan), « sérieux ? » opening the
  message (« il est sérieux ? » is about him), « ça m'étonnerait », « j'en doute » closing a sentence
  (« ça m'étonnerait pas » agrees, « … qu'il vienne » is about him), and so do « j'y crois pas », « j'y
  crois moyen » (« … à ce build » is the game). She doubles down,
  flustered; Papa's twin can't hold the denial.
  **Being called a liar is Disbelief too**: « t'es une menteuse », « tu mens », « pourquoi tu mens ? »,
  « arrête de mentir », « mytho », « c'est du pipeau » (`_liarPhrases`, cancelled by a negator after
  them: « tu mens pas »; `_liarWords`, cancelled by one before: « t'es pas une menteuse », and only
  in a reply of two words or one speaking to her: « il est un menteur » is someone else). « menteuse »
  is also a strong mean cue, so `MessageCues.IsMean` lets a Disbelief reading through the mean
  check on every path — Papa's included, whose mean pool would take it as hurt. The six-word cap
  keeps real insults roasted (« t'es une menteuse et une idiote en plus »), and on the name path
  only when said to her (« syncs est une menteuse » stays a backbite).
- **`Maybe`**: a reply of five words at most that is only « peut-être », « on verra », « jsp »…
  A negator before cancels only `_maybeNegatablePhrases` (« pas possible », « pas probable »);
  « non, je sais pas » is still undecided. Specific, so a « peut-être » under her weekend poll gets
  her peeve, not the poll's context line.
- **`AreYouABot`**: asked or stated anywhere (« t'es une IA ? », « t'es qu'un bot », « t'es programmée pour
  ça », « sans nous t'existes pas », « espèce de machine »). « tas de ferraille » only as said of her (« t'es
  qu'un tas… », « espèce de tas… »): a mech is one too. A bot and
  proud; never human, never the loop (`docs/syncs-voice.md`, rules 5 and 6).
- **`YouAreRight` / `YouAreWrong`**: phrases (« t'as raison », « bien vu », « t'as tort », « c'est
  faux », « argument non validé », « argument irrecevable »…), and single words (« exactement », « faux », « objection ») only as a reply of three words at most,
  never with a « pas » (« absolument pas » is `YouAreWrong`); « tellement », « same », « bien sûr » only
  as the whole message (`_agreeAlone`).
  « c'est vrai ? », « c'est clair ? » and « vrai ? » are questions. Both are read in replies of
  eight words at most (« j'ai bien vu le film hier… » agrees with nobody, « c'est un faux compte »
  is not a contradiction), and « pas du tout », « pas vraiment »… only in four (« je m'ennuie pas du
  tout » contradicts nobody). Papa's Wrong twin concedes: she never fights him.
