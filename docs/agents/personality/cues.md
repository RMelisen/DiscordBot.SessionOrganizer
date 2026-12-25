# Personality — chat cues and branch order

Part of the personality subsystem: read `docs/agents/personality.md` (the index and the rules
that apply to all of it) first.

## `MessageCues`

**Cues are weighted, not boolean.** `Analyze` returns a `MessageMood` (`Emotion` + `IsGreeting`)
scored over the whole message.

1. **Weak cues** (`_weakCues`) score 0.4 and cannot fire alone; two together reach the 0.8
   threshold. Words with an innocent reading go there (`cool`, `ferme`, `rate`, `zero`, `merde`,
   `claque` — "ça claque" is a compliment). Adding an ambiguous word to `_niceCues`/`_meanCues`
   without listing it as weak is how misfires happen.
2. **Negation** reaches *backwards* three tokens for every cue, and *forwards* two only for
   `_verbCues` (chat French drops the `ne`: "j'aime pas"). A forward window on every cue would let
   "merci, pas de souci" cancel its own thanks.
3. **Mean beats nice on margin**, not absolutely: "super nul" is mean, "merci, t'es pas nulle" is
   nice. Greeting is a separate axis; callers wanting "a mean word cancels the greeting" check
   `Emotion` themselves.
4. **Every cue must survive `TypedText.Words` unchanged** or it is unreachable (`"3.0"` tokenizes
   to `["3","0"]`). Cues are stored lowercase and accent-stripped. Mood-carrying custom emotes are
   matched by **id** (`_niceEmoteIds`, `GreetingEmoteId`), never by name.
5. **Said to the listener, a word counts in full** (`YouAreScore`, `MessageCues.Mood.cs`). After a
   lead (« t'es », « tu es », « je te trouve », « c'est toi », « you are »…) and up to five
   `_youAreFillers` (« trop », « la », « mon », « bot »…), the last describing word of the run is a
   strong cue: a weak one is topped up (« t'es trop forte », « t'es conne »), `_youAreNiceWords` /
   `_youAreMeanWords` count only there (« t'es une star », « t'es une poubelle », « t'es la pire »),
   a negated compliment is a dig and a negated insult a compliment (« t'es pas drôle », « t'es pas si
   nulle »), and « plus … que » compares (« t'es bien plus sympa que l'autre bot »). Her own state,
   astonishment and the playful stay as scored (`_youAreKeepAsIs`: « t'es contente ? », « t'es ouf »,
   « t'es chelou »). One count per side per message.
6. **« plus » is no negator after an article, « en », « de », « bien », « encore », « beaucoup »**
   (« la plus belle », « en plus t'es nulle », « de plus en plus nul »). A bare `pas` / `plus` /
   `jamais` right before a **phrase** cancels it (« pas trop bien », « pas bien joué »); nothing else
   does.
7. **« wesh », « wsh », « revoilà » greet only as the whole message** (`IsShortGreeting`: three words
   at most, « wsh syncs », « me revoilà »), never before « alors », « quoi », « sérieux » (« wesh
   alors » is an interjection).
8. **`IsBarePraise` is not a mood**: one praise word as the whole message (« stylé », « trop cool »,
   « la classe », « pas mal », « ok cool ») stays `None` for reactions and `/shame`, but said to her
   each path takes it as kind (below).

9. **A dislike of a thing is no insult** (`DislikesAThing`): « je déteste ce jeu », « je déteste le lundi » score
   nothing, or `/shame` counts them. « je déteste ce bot », « … ce mec », « … ta voix » still do. « chiant » is weak
   (« c'est chiant ce niveau »), « chiante » is not.
10. **Asking her to be kind is not praise** (`IsPlea`): « sois gentille », « un peu de respect », « tout doux ».

`IsMistakenIdentity` is an identity check, not a mood, and stays a plain `bool`.

### Vocabulary rules

- **Crude insults are in the pools** (`connard`, `connasse`, `salope`, `enfoiré`, `ordure`, `fdp`,
  `tg`, `menteur`, and the phrases `ta gueule`, `vos gueules`, `pauvre type`, `nique ta mere`, `fils
  de pute`, `bot de merde`). Checks section 79 pins that they **fire** — they're the most common
  French insults and missing them was the larger error (until December 2026 half of them were only
  in this note).
- **Expand the mean side with phrases, not bare words.** A phrase scores 1.2 and is nearly always
  person-directed; a bare word misfires on game content, and since untargeted hostility scores on
  `/shame`, every bare cue is also a false positive there. `con`, `cons`, `conne`, `lourd`,
  `lourde`, `pute` (« c'est un peu pute ce boss »), `mechant`, `genant`, `honteux` are **weak**;
  `lent`, `pire`, `grosse` are in no pool (« connexion lente », « le pire c'est que »), only said to
  her (`_youAreMeanWords`); `putain` is in no pool (punctuation, not an insult).
- Nice side: `clean`, `efficace`, `malin`, `utile` are weak (they describe builds and routes).
- **Short warm replies are nice; short agreements are not.** `avec plaisir`, `de rien`, `pas de
  souci`, `tant mieux`, `trop cool`, `bien dit`, `bonne idee`, `beau travail`, `bon courage`,
  `je valide` are `_nicePhrases`, and so is praise for a line or her answer (`bien trouvé`, `good bit`,
  `nice one`, `je préfère cette réponse`; never `bonne réponse`, the quiz's word). `ça marche`, `ça roule`, `ça me va`, `tout à fait`, `c'est
  clair` are deliberately **not** — ordinary coordination must stay silent. Both halves are pinned.
- **It's a gaming server.** `boss` and `monstre` are absent from `_niceCues` ("il est fort ce
  boss"); `heros`, `roi`, `reine`, `royal`, `divin`, `toxique`, `manchot` are weak ("dégâts
  toxiques", "arme divine"); `sale` is absent ("c'est sale" is a compliment, and the squashed-token
  fallback would map "salle" onto it). Check new cues against session/loot/combat vocabulary.

## `ChatterService.HandleMessageAsync` — branch order is load-bearing

From the top:

1. **Owner DM reply relay** — before the reply-to-bot branch, which would otherwise swallow it as a
   reply and fire a comeback. Relay and DM acknowledgements send directly (no typing delay).
2. **Verdict guard** (non-`None` `ReadFeedback` → bail; guild-only) — after the relay, so a relayed
   reply still works. Without it, "good bot" replying to her fires a *comeback*.
3. **Reply / mention paths.** In both, **`TryHandleShutdownThreatAsync` sits above every mood
   branch**, above the breakdown roll and above the owner rescue-roast branch.
4. **Shutdown-by-name** (ambient, see `people.md`).
5. **Talked about** (ambient, her name; see `people.md`). After shutdown-by-name, which names her too.
5b. **Follow-up** (`ChatListening`, see `listening.md`, *Two-step messages*): no tag, no reply, no name, from someone she
   is still listening to, « et Luca ? » and « pourquoi ? » about her last answer included (*Follow-up memory*). After the talked-about branch, so a message naming her is read there.
6. **Quoicoubeh**, then **Tron** (ambient, last of all).

Everything aimed at her returns before the two ambient branches are reached.

**Inside the reply path** (`HandleReplyToBotAsync`), first match wins: Inabot → shutdown threat →
**hush gate** (`ChatHush`, see `ShutUp`) → **under her cards** (`CardReplyService`) → breakdown roll → **follow-up memory** (`TryFollowOnAsync`, `listening.md`) → **streak gate** (the sulk, the nudge, the ending; `listening.md`) → Papa mean (`OwnerMeanReplies`) → **specific intent** → Papa's
pet name → **reply context** → nice → greeting → **question / low effort** → **open answer** → bare praise (`NiceReplies`) → reference roll → Tata warmth → fallback
(`OwnerComebacks` for Papa; otherwise a fact line, or `Comebacks`). A mean reply
from anyone else skips intents and context and is roasted, as it always was. **The mention path**
runs the follow-up memory and the same streak gate, then specific intent → **mean, roasted** like a reply (`Comebacks`) → greeting →
Tata warmth → question → **kind** (`Nice` or bare praise: `NiceReplies`) → her tag used as her
name (talked about, `people.md`) → fallback (`Interrogations`, or a fact line), with a command written as a
message read first of all, below the threat and the rescue; Papa's mentions try his intent twin, then his pet
name, before `OwnerGreetings`. **The talked-about path** answers a follow-up right after a named relay, and a specific intent too (« syncs, ça va ? »
addresses her), before the greeting, and a question put to her by name after it (`AsksHerByName`,
`intents.md`), then a compliment said to her by name (`AddressesHer`, `Nice` or bare praise:
`NiceReplies`; « j'ai adoré la session, syncs était là » is not to her). Answering the content outranks
Tata's warmth roll.

**Secret member badges ride on her answers** (see `xp.md`): `tron`, `quoicoubeh`, `hush` and the
shutdown threat award only once the reply is actually sent (`ReplyWithTypingAsync` non-null), and a
ship with her travels on the `IntentPick` (`Badge`) and is awarded by `SendPickAsync`, so moving or
adding a send site must keep going through it. The breakdown, the rival praise and the glitch award
from their own services (`ChatterService`, `RivalryService`, `GlitchService`).

