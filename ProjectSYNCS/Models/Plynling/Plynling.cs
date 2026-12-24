namespace ProjectSYNCS.Models;

// Stored as an int, so this is **append-only**: a new species goes at the end, never in
// between, or every existing row silently changes species. Which family a species belongs
// to is PlynlingCatalog's business, not a column.
public enum PlynlingSpecies
{
    // Mystique and Dore now show as « Mycène » and « Girolle » (PlynlingCatalog): only the
    // display names changed — the values are stored and the art files are keyed on them.
    Amanite, Cepe, Rose, Russule, Mystique, Dore,                   // mushrooms
    Tournesol, Citron, Roux, Ivoire, Nocturne, Solaire,             // sunflowers
    Coprin,                                                         // a mushroom, appended later
}

// Chosen by its owner at adoption and never changed. Male is 0 so the column's default is a real
// value for the rows that predate it.
public enum PlynlingGender { Male, Female }

// Why it died. Stored as an int: **append-only**. Starvation is 0, so every row that predates
// illness reads right.
public enum DeathCause { Starvation, Illness }

// A Plynling's innate passion (Helpers/Plynling/PlynlingPassions). Stored as an int: **append-only** —
// a value inserted in the middle would turn every later Plynling's passion into its neighbour's.
public enum PlynlingPassion { Cooking, Music, Gaming, Astronomy, Gardening, Rocks, Stories, Dance, Painting, Sport, Insects, Naps }

// One Plynling, alive or dead. A death does not create a second row: DiedAt is set and
// the row is what the graveyard lists; a resurrection clears DiedAt on the same row.
//
// **Nothing here is a live value.** Hunger and happiness are stored as they were at
// NeedsAsOf, and Helpers/Plynling/PlynlingLife derives the current value from the time elapsed —
// the same idea as the voice-XP taper, which works from minutes already banked. No job
// ticks anything down and a restart loses nothing. Every transition (feeding, freezing,
// thawing, dying) *rebases*: it computes the current values, stores them with a new
// NeedsAsOf, and carries on from there.
public class Plynling : IVersioned
{
    public int Id { get; set; }

    // Concurrency token, bumped on every save of the row (AppDbContext). Every transition rewrites
    // the needs as a whole, so of two saves that read the row at once — the sweep and a meal, two
    // meals — the slower would silently undo the faster; with the token it throws, and
    // PlynlingService runs its unit of work again on fresh values.
    public int Version { get; set; }

    public ulong GuildId { get; set; }
    public ulong OwnerId { get; set; }

    public string Name { get; set; } = string.Empty;
    public PlynlingSpecies Species { get; set; }
    // Decides the French: a female one is "une Plynling", "gelée", "morte".
    public PlynlingGender Gender { get; set; }
    // Rolled at adoption, never changes. Rows older than passions were backfilled from the id.
    public PlynlingPassion Passion { get; set; }
    // What its owner taught it (/plynling passion): free text, cleaned, hostile input like the name.
    public string? TaughtPassion { get; set; }
    // When it was last taught or cleared — the start of the change cooldown.
    public DateTimeOffset? TaughtPassionAt { get; set; }
    public DateTimeOffset AdoptedAt { get; set; }

    // 0..1, as of NeedsAsOf. While frozen or dead they are simply the stored values.
    public double Hunger { get; set; }
    public double Happiness { get; set; }
    // Below PlynlingLife.DirtyBelow it is « sale ». Starts clean.
    public double Hygiene { get; set; } = 1.0;
    public DateTimeOffset NeedsAsOf { get; set; }

    // Age = AgeBankedSeconds, plus the current stretch since LiveSince while alive and
    // not frozen. Frozen or dead time is never added — the memorial tier is measured on
    // time actually lived.
    public long AgeBankedSeconds { get; set; }
    public DateTimeOffset LiveSince { get; set; }

    public DateTimeOffset? FrozenAt { get; set; }
    // When a self-freeze thaws on its own. Null for a staff freeze, which only staff lift.
    public DateTimeOffset? FreezeUntil { get; set; }
    public bool FrozenByStaff { get; set; }
    // When the owner's last self-freeze ended — the 7-day cooldown counts from here.
    public DateTimeOffset? LastSelfThawAt { get; set; }

    // The single ~12h warning DM. Re-armed when feeding pushes death back past the lead.
    public bool WarningSent { get; set; }

    // What it has done, kept for the achievements and the journal: games played with its
    // owner (/plynling play), how many of them were won, and visits made or received
    // (/plynling visit, which counts for both). Recorded from the day they shipped.
    public long Plays { get; set; }
    public long PlaysWon { get; set; }
    public long Visits { get; set; }
    // The visits it received, as the host (a part of Visits), for the « Hôte » badge. Recorded from 8.25.0:
    // nothing kept before said which side a visit was on.
    public long Hosted { get; set; }

    // Care received, for the badges: meals (whoever paid), pets (from anyone), and meals paid
    // by someone other than the owner. Recorded from the day they shipped, like the above.
    public long Meals { get; set; }
    public long Pets { get; set; }
    public long FedByOthers { get; set; }

    // What events have taught it, per stat (Helpers/Plynling/PlynlingStats). The rest of a stat is computed —
    // a hashed die, its passion, its traits — so only what was earned is stored (event choices).
    public int GrowthDiplomacy { get; set; }
    public int GrowthStewardship { get; set; }
    public int GrowthLearning { get; set; }
    public int GrowthIntrigue { get; set; }
    public int GrowthCourage { get; set; }
    // The body stats' growth (docs/agents/plynling-rpg.md): a drill's rare permanent +1, and events or
    // expeditions that grow one for good.
    public int GrowthForce { get; set; }
    public int GrowthAgility { get; set; }
    public int GrowthEndurance { get; set; }
    public int GrowthIntelligence { get; set; }
    public int GrowthSpeed { get; set; }

    // The RPG (Helpers/Plynling/PlynlingRpg). Its level and how many points are left to place are derived
    // from RpgXp and these five — never stored. A point placed is for good (no respec).
    public int PointsForce { get; set; }
    public int PointsAgility { get; set; }
    public int PointsEndurance { get; set; }
    public int PointsIntelligence { get; set; }
    public int PointsSpeed { get; set; }
    public long RpgXp { get; set; }
    // Énergie as of EnergyAsOf, refilled with elapsed time like the needs; every spend rebases. A row
    // that never spent any has EnergyAsOf at year 1, which reads as full.
    public double Energy { get; set; }
    public DateTimeOffset EnergyAsOf { get; set; }
    // Drills done (/plynling train): also what a drill's hashed roll is keyed on.
    public long Drills { get; set; }

    // CK3's stress, 0..400 (Helpers/Plynling/PlynlingStress). Only the owner's choices raise it; care and the
    // mornings lower it. Every change rebases the needs, since its level changes how fast happiness drains.
    public int Stress { get; set; }

    // Active modifiers, "key:unixSeconds;…" (Helpers/Plynling/PlynlingModifiers). On the row, not in a table:
    // the drain maths are pure and read only this row. Settle drops each one at its end, rebasing.
    public string? Modifiers { get; set; }

    // Its traits' daily stress-decay multiplier as a bonus percent (0 = ×1, 50 = ×1.5, −50 = ×0.5),
    // cached here so Settle can decay stress without loading the traits. Refreshed whenever its traits
    // change (PlynlingService.EnsureTraitsAsync, a coping trait).
    public int StressLossBonusPercent { get; set; }

    // The Paris day (AppTime.DayKey) of its last happy-gift draw, win or lose — one a day,
    // stored so a restart cannot grant a second. 0 = never.
    public int LastGiftDay { get; set; }

    // The Paris day (AppTime.DayKey) of its last event pulse, drawn or skipped — one a day, stored so a
    // restart cannot pulse twice. 0 = never.
    public int LastPulseDay { get; set; }

    // The last 05:00 Paris morning already played (yyyymmdd, like AppTime.DayKey):
    // PlynlingLife.Settle plays every later one, in order, exactly once.
    public int LastMorningDay { get; set; }

    // Sickness (Helpers/Plynling/PlynlingSickness): the morning it fell ill (null when healthy), the hidden
    // 0..100 healing bar, its last dose of medicine, and whether its owner has been told.
    public DateTimeOffset? SickSince { get; set; }
    public int Recovery { get; set; }
    public DateTimeOffset? LastMedicineAt { get; set; }
    public bool SickNotified { get; set; }

    public DateTimeOffset? DiedAt { get; set; }
    // Set by the sweep once the death has been announced (or attempted), so it is never
    // announced twice. A death found lazily by a command is announced by the next sweep.
    public bool DeathAnnounced { get; set; }
    public DeathCause DeathCause { get; set; }

    // What it wears — CosmeticCatalog keys, one per slot, null for none. The cosmetics belong to
    // the owner's inventory; wearing uses nothing up. Kept on a dead row, which is how its grave
    // shows its frame; InventoryService takes one off a *living* Plynling when its owner no
    // longer holds any.
    public string? ThemeKey { get; set; }
    public string? TitleKey { get; set; }
    public string? AccessoryKey { get; set; }
    public string? GraveKey { get; set; }
    // The aura, worn with the accessory (drawn around the Plynling on its picture).
    public string? AuraKey { get; set; }

    // The worn accessory's style (AccessoryStyles: « bleue_haut »), null for its default. It goes
    // with that accessory only (CosmeticSlots.Apply remembers it in SavedAccessoryStyles); picked,
    // free, in the Garde-robe.
    public string? AccessoryStyle { get; set; }

    // The second accessory (AccessoryFit): never set while the first is empty (CosmeticSlots closes
    // the gap), with its own style.
    public string? Accessory2Key { get; set; }
    public string? Accessory2Style { get; set; }

    // The third accessory, same rule: never set while an earlier slot is empty.
    public string? Accessory3Key { get; set; }
    public string? Accessory3Style { get; set; }

    // The style each accessory was last worn in, « key=style;key=style » (SavedStyles), so taking
    // one off and putting it back restores it.
    public string? SavedAccessoryStyles { get; set; }

    // The hidden score (Helpers/Plynling/PlynlingScore): every point it ever earned, all time. Ranked on
    // /leaderboard's Plynlings view and what picks its tombstone. On the row, so the Version token guards it
    // and a retried unit adds it once. The 7/30-day windows read PlynlingScoreDay instead.
    public long Score { get; set; }

    // The plainest tombstone it may get (0 = none): set by the rebuild on Plynlings already dead when the
    // score shipped, to the tier their age gave them, so a partly estimated history never demotes a grave.
    public int TombstoneFloor { get; set; }

    // Whether its score already counts its history. Rows that predate the score read false (the column's
    // default) and are rebuilt once at startup (PlynlingScoreRebuild); a new one starts at zero, true.
    public bool ScoreRebuilt { get; set; } = true;

    // Her own care (the mascot only; PlynlingLife.Tend): when SYNCS last topped each need up, shown on the
    // card (meal and pet) and dated by the rebuild. Null before her first top-up.
    public DateTimeOffset? LastTendMealAt { get; set; }
    public DateTimeOffset? LastTendPetAt { get; set; }
    public DateTimeOffset? LastTendBathAt { get; set; }

    // Whether SYNCS's past care is counted (the mascot only; PlynlingService.RebuildMascotCareAsync). Rows
    // that predate it read false (the column's default) and the mascot's is rebuilt once on Ready; a new row
    // starts true. Other rows' value is never read.
    public bool CareRebuilt { get; set; } = true;

    // Moments a Settle produced (fell sick, recovered) that the journal still has to record.
    // Settle is pure, so whoever saves the row writes them (PlynlingService.FlushMomentsAsync).
    // Never stored.
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public List<(Helpers.JournalKind Kind, DateTimeOffset At)> PendingMoments { get; } = new();

    // Score a Settle earned (a good morning), with the instant it was earned, for the same writer.
    // Never stored.
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public List<(int Points, DateTimeOffset At)> PendingScore { get; } = new();

    // Counters a Settle found (a morning spent sick, the time an expired freeze lasted), for the same writer
    // (PlynlingCounters, /plynling stats). Never stored.
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public List<(string Key, long Amount)> PendingCounters { get; } = new();

    // Carer increments a Settle found (SYNCS's own meals and pets, PlynlingLife.Tend), for the same writer
    // (PlynlingCounters.AddCarerAsync). Never stored.
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public List<(ulong UserId, long Meals, long Pets)> PendingCarers { get; } = new();
}
