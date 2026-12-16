using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

// Applying a picked option: the roll, its effects on the Plynling and the pair, the journal. Loading
// and picking are in PlynlingService.Events.
public partial class PlynlingService
{
    // The roll, the effects, the journal. Never saves. A target that is gone (abandoned, dead, frozen)
    // simply skips the affinity: the event still happened to this one. Deciding alone skips what
    // AppliesWhenAlone forbids; each stress level climbed queues its mental break. The target is the
    // one `ctx` was built with — loaded (and settled, which may save) before anything here changes.
    private async Task ApplyEventAsync(Plynling p, PlynlingEventInstance inst, EventDef def, EventOption option,
        EventContext ctx, bool decidedAlone, DateTimeOffset now)
    {
        var target = ctx.Other?.Target;
        var stressBefore = p.Stress;
        var levelBefore = PlynlingStress.Level(p.Stress);
        // The owner's own choice may cost stress, scaled by its traits. Alone, the option had no cost.
        if (!decidedAlone)
            PlynlingLife.AddStress(p, now, PlynlingStress.Scaled(PlynlingEventEngine.StressCost(option, ctx), ctx.Traits));

        var success = true;
        if (option.Challenge is { } challenge)
        {
            inst.ChancePercent = PlynlingEventEngine.Chance(challenge, ctx);
            success = PlynlingEventEngine.Succeeds(inst.Id, inst.ChancePercent.Value);
            inst.ChallengeSucceeded = success;
        }
        var applied = (success ? option.OnSuccess : option.OnFailure).Where(e => PlynlingEventEngine.Applies(e, def, decidedAlone)).ToList();
        // A story run's flags after this step: carried to its next scene, or kept by its ending.
        var flags = StoryRuns.WriteFlags(StoryRuns.NextFlags(inst.Flags, applied));
        var continues = false;     // a follow-up queued: the run is not over, so it scores at its last step
        foreach (var effect in applied)
        {
            switch (effect)
            {
                case GrowStat g:
                    // A few days' practice; the permanent +1 only when the instance's roll says so.
                    PlynlingLife.AddModifier(p, now, PlynlingModifiers.Practice(g.Stat));
                    inst.GrewForGood = PlynlingEventEngine.GrowsForGood(inst.Id);
                    if (inst.GrewForGood == true) PlynlingStats.AddGrowth(p, g.Stat, g.Amount);
                    break;
                case AffinityShift a when target is { DiedAt: null, FrozenAt: null }:
                    RecordBond(inst, await ShiftAffinityAsync(p, target, a.Delta, now));
                    break;
                case StressChange s when s.Amount > 0:
                    PlynlingLife.AddStress(p, now, PlynlingStress.Scaled(s.Amount, ctx.Traits));
                    break;
                case StressChange s:
                    PlynlingLife.Relieve(p, now, -s.Amount);
                    break;
                case ApplyModifier m when PlynlingModifiers.ByKey(m.Key) is { } modifier:
                    PlynlingLife.AddModifier(p, now, modifier);
                    break;
                case GiveCailloux c when !PlynlingMascot.Is(p):
                    var wallet = await PebbleService.GetOrCreateWalletAsync(_db_context, p.GuildId, p.OwnerId);
                    wallet.Balance += c.Amount;
                    await EconomyLog.AddAsync(_db_context, p.GuildId, EconomyLog.EarnEvent, c.Amount, now);
                    await PlynlingCounters.AddAsync(_db_context, p, PlynlingCounters.EarnEvent, c.Amount);
                    break;
                case GiveItem gi when !PlynlingMascot.Is(p) && ItemCatalog.ByKey(gi.ItemKey) is { } item:
                    await InventoryService.GrantAsync(_db_context, p.GuildId, p.OwnerId, item, now);
                    await PlynlingCounters.AddAsync(_db_context, p, PlynlingCounters.FindEvent, 1);
                    break;
                case LiftNeed n:
                    PlynlingLife.Lift(p, now, n.Need, n.Amount);
                    break;
                case GainCoping gc:
                    var held = ctx.Traits.Select(t => t.Key).ToList();
                    if ((gc.TraitKey is { } named ? PlynlingTraits.CopingIfOwed(named, held) : PlynlingTraits.DrawCoping(p.Id, inst.Id, held)) is { } coping)
                    {
                        _db_context.PlynlingTraits.Add(new PlynlingTrait { PlynlingId = p.Id, Key = coping.Key, Kind = TraitKind.Coping, AcquiredAt = now });
                        await AddMomentAsync(p, JournalKind.TraitGained, coping.Key, now);
                        inst.GainedTraitKey = coping.Key;
                        RefreshStressCache(p, held.Append(coping.Key));
                    }
                    break;
                case FollowUp f when PlynlingEvents.ByKey(f.EventKey) is { } next:
                    // Comes back later, about the same Plynling; a death cancels it with the rest.
                    continues = true;
                    var later = QueueEvent(p, next, inst.TargetPlynlingId, now);
                    later.AvailableAt = PlynlingEventEngine.FollowUpAt(inst.Id, f, now);
                    later.ExpiresAt = later.AvailableAt + PlynlingEventEngine.Lifetime;
                    later.ParentInstanceId = inst.Id;
                    if (next.Story is not null) later.Flags = flags;
                    break;
                case EndStory end:
                    inst.EndingKey = end.EndingKey;
                    inst.Flags = flags;
                    break;
                case Remember r:
                    await RememberAsync(p, inst, r.MemoryKey, now);
                    break;
                case Forget f:
                    await ForgetAsync(p, f.MemoryKey);
                    break;
                case RevealMemory rv:
                    await RevealAsync(p, rv.MemoryKey, now);
                    break;
                case GiveMark mark:
                    await GiveMarkAsync(p, inst, mark, now);
                    break;
                case SwapTrait swap:
                    await SwapTraitAsync(p, inst, swap, now);
                    break;
                case AskTarget ask when target is { DiedAt: null, FrozenAt: null } && PlynlingEvents.ByKey(ask.ResponseKey) is { } reply:
                    // Queued on the other Plynling, pointing back at this one; its owner answers.
                    QueueEvent(target, reply, p.Id, now).ParentInstanceId = inst.Id;
                    _askedMascot |= PlynlingMascot.Is(target);
                    break;
                case SetAffinityAtLeast lift when target is { DiedAt: null }:
                    if (await LiftAffinityAsync(p, target, lift.Value, now) is { } lifted)
                        RecordBond(inst, lifted);
                    break;
                case Couple when target is { DiedAt: null } && ctx.Other is { CanCouple: true }:
                    // The visit rules, checked again now: someone may have coupled since the ask.
                    // When they no longer allow it, BondAfter stays unset and the story says « trop tard ».
                    RecordBond(inst, await MakeCoupleAsync(p, target, now));
                    break;
                case Heartbreak when target is { DiedAt: null, FrozenAt: null }:
                    // In a response: the one who declared — whose owner chose to — is saddened. Not
                    // while frozen: nothing about a frozen Plynling moves.
                    PlynlingLife.Sadden(target, now, PlynlingBonds.HeartbreakSadness);
                    await AddMomentAsync(target, JournalKind.Heartbroken, p.Name, now);
                    RecordBond(inst, await ShiftAffinityAsync(p, target, -PlynlingBonds.HeartbreakLoss, now));
                    // A refusal, like a refused 💌: no confession between the two for RefusalCooldown.
                    (await RelationForAsync(p.Id, target.Id, now)).LastRefusalAt = now;
                    break;
            }
        }
        inst.StressDelta = p.Stress - stressBefore;
        inst.ResolvedAt = now;
        inst.SelfAgeSeconds = (long)PlynlingLife.Age(p, now).TotalSeconds;
        inst.TargetAgeSeconds = target is null ? null : (long)PlynlingLife.Age(target, now).TotalSeconds;
        inst.OptionKey = option.Key;
        inst.DecidedAlone = decidedAlone;
        await AddMomentAsync(p, JournalKind.EventStory, def.Key, now);
        // The score counts a run once, at its end, and only when the owner chose (an event left to decide
        // alone is not engagement): a long story's ending is worth more than a short one or a C# event.
        if (!decidedAlone && !continues)
            await PlynlingScore.AddAsync(_db_context, p,
                inst.EndingKey is not null && PlynlingEventEngine.IsLong(def) ? PlynlingScore.EventLong : PlynlingScore.EventShort, now);

        // Each level climbed brings on its mental break, whatever the pulse cap says.
        await QueueBreaksAsync(p, levelBefore, inst.Id, now);
    }
}
