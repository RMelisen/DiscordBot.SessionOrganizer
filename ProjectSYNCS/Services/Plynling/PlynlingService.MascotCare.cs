using Microsoft.EntityFrameworkCore;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

// SYNCS's past care of Ping-Qilin, counted once (docs/agents/plynling.md, *The mascot*).
public partial class PlynlingService
{
    // The one-time rebuild of the care SYNCS gave Ping-Qilin before her top-ups were counted
    // (MascotCareHistory's estimate): her meals, pets and baths, the counters, SYNCS as a carer, the
    // times on her card, and the badges they unlock, each dated when the estimate crossed it. Run on Ready
    // (PlynlingMascotService), never at startup: her owner id is only bound then. Its badges are never
    // announced (not Unseen). Guarded by CareRebuilt, so it runs once per guild.
    public Task RebuildMascotCareAsync(ulong guildId, DateTimeOffset now) =>
        UnitAsync(async () =>
        {
            await RebuildMascotCareOnceAsync(guildId, now);
            return true;
        });

    private async Task RebuildMascotCareOnceAsync(ulong guildId, DateTimeOffset now)
    {
        if (PlynlingMascot.OwnerId == 0) return;
        var p = await GetCurrentAsync(guildId, PlynlingMascot.OwnerId, now);
        if (p is null || !PlynlingMascot.Is(p) || p.CareRebuilt) return;

        // What members gave is on the row; any top-up already counted since the update rides along with it.
        var e = MascotCareHistory.Estimate(PlynlingLife.Age(p, now), p.Meals, p.Pets);
        p.Meals += e.Meals;
        p.Pets += e.Pets;
        await PlynlingCounters.AddAsync(_db_context, p, PlynlingCounters.Food(PlynlingLife.TendFood), e.Meals);
        await PlynlingCounters.AddAsync(_db_context, p, PlynlingCounters.PetOwner, e.Pets);
        await PlynlingCounters.AddAsync(_db_context, p, PlynlingCounters.BathFree, e.Baths);
        if (e.Meals > 0 || e.Pets > 0)
            await PlynlingCounters.AddCarerAsync(_db_context, p, p.OwnerId, e.Meals, e.Pets);
        // The estimate's last top-up is now; one counted since the update is later and wins.
        if (e.Meals > 0) p.LastTendMealAt ??= now;
        if (e.Pets > 0) p.LastTendPetAt ??= now;
        if (e.Baths > 0) p.LastTendBathAt ??= now;

        // Its badges, then the care ones re-dated to when the rebuilt count crossed them, on the badge and
        // its journal moment alike. The others (time's) keep today.
        // Shown: the rebuilt badges are history, never announced in the bots channel.
        foreach (var badge in await AwardAsync(p, now, shown: true))
        {
            long? total = badge.Palier?.Key switch { "gourmet" => p.Meals, "cuddly" => p.Pets, _ => null };
            if (total is not { } of) continue;
            var at = MascotCareHistory.NthAt(badge.Threshold, of, p.AdoptedAt, now);
            foreach (var row in _db_context.PlynlingBadges.Local.Where(b => b.PlynlingId == p.Id && b.Key == badge.Key))
                row.EarnedAt = at;
            foreach (var moment in _db_context.PlynlingJournalEntries.Local
                         .Where(m => m.PlynlingId == p.Id && m.Kind == JournalKind.Badge && m.Detail == badge.Key))
                moment.At = at;
        }

        p.CareRebuilt = true;
        await _db_context.SaveChangesAsync();
    }
}
