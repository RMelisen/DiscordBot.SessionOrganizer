namespace ProjectSYNCS.Helpers;

/// <summary>SYNCS's share of Ping-Qilin's care before it was counted (her top-ups, estimated). Baths have no
/// members' share: « Laver » on her is SYNCS's own bath.</summary>
public sealed record MascotCareEstimate(long Meals, long Pets, long Baths);

/// <summary>
/// The one-time estimate of the care SYNCS gave Ping-Qilin before her top-ups were counted
/// (<see cref="Services.PlynlingService.RebuildMascotCareAsync"/>). Nothing recorded them, so: how many
/// top-ups her lived age needed at the base drain rates — a meal every (TendMeal − TendFloor) × HungerLife
/// (28.8 h), a pet every (TendCheer − TendFloor) × HappinessLife (10.8 h), a bath every
/// (1 − TendFloor) × HygieneLife (36 h) — less what members already gave, never below zero. Pure.
/// </summary>
public static class MascotCareHistory
{
    public static readonly TimeSpan MealEvery = PlynlingLife.HungerLife * (PlynlingLife.TendMeal - PlynlingLife.TendFloor);
    public static readonly TimeSpan PetEvery = PlynlingLife.HappinessLife * (PlynlingLife.TendCheer - PlynlingLife.TendFloor);
    public static readonly TimeSpan BathEvery = PlynlingLife.HygieneLife * (1 - PlynlingLife.TendFloor);

    public static MascotCareEstimate Estimate(TimeSpan lived, long memberMeals, long memberPets)
    {
        long Needed(TimeSpan every) => lived <= TimeSpan.Zero ? 0 : lived.Ticks / every.Ticks;
        return new MascotCareEstimate(
            Math.Max(0, Needed(MealEvery) - memberMeals),
            Math.Max(0, Needed(PetEvery) - memberPets),
            Needed(BathEvery));
    }

    /// <summary>When the n-th of <paramref name="total"/> events spread evenly over [from, to] happened, clamped
    /// to that span (dates a palier crossed by the rebuilt count). No events: the end.</summary>
    public static DateTimeOffset NthAt(long n, long total, DateTimeOffset from, DateTimeOffset to)
    {
        if (total <= 0 || n >= total) return to;
        if (n <= 0) return from;
        return from + (to - from) * ((double)n / total);
    }
}
