using Microsoft.EntityFrameworkCore;
using ProjectSYNCS.Data;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// The day-by-day record of the economy behind /admin dashboard. Every place cailloux or items
/// move calls <see cref="Add"/> in its own unit of work: the helper never saves, so the count rides
/// the action's SaveChanges — a refused or failed action records nothing, and every count matches
/// something that happened.
/// </summary>
/// <remarks>Metric keys are stored: append-only, never renamed.</remarks>
public static class EconomyLog
{
    // Cailloux earned, by source.
    public const string EarnWork = "earn.work";
    public const string EarnPassive = "earn.passive";
    public const string EarnGame = "earn.game";
    public const string EarnGift = "earn.gift";
    public const string EarnBadge = "earn.badge";
    public const string EarnCollection = "earn.collection";
    public const string EarnSale = "earn.sale";
    public const string EarnAdmin = "earn.admin";
    public const string EarnEvent = "earn.event";   // a Plynling event's reward (GiveCailloux)
    public const string EarnQuiz = "earn.quiz";     // a pop quiz win (QuizService.RecordWinAsync), the weekly crown's purse (PayCrownAsync)
    public const string EarnArcade = "earn.arcade"; // net winnings from an /arcade game (ArcadeService.SettleAsync)
    public const string EarnDaily = "earn.daily";   // a /daily claim (PebbleService.ClaimDailyAsync)
    public const string EarnLottery = "earn.lottery";   // the weekly lottery's payout to its winner (LotteryService.DrawAsync)
    public const string EarnGiveaway = "earn.giveaway"; // a giveaway paying cailloux, the jar's (GiveawayService.TryDrawAsync)

    public const string EarnProduce = "earn.produce";   // the garden's harvest sold with /inventory sell (InventoryService.SellOnceAsync)

    // Cailloux spent, by sink.
    public const string SpendShop = "spend.shop";
    public const string SpendMeal = "spend.meal";
    public const string SpendMealOther = "spend.meal_other";
    public const string SpendCosmetic = "spend.cosmetic";
    public const string SpendCraft = "spend.craft";
    public const string SpendAdmin = "spend.admin";
    public const string SpendMedicine = "spend.medicine";
    public const string SpendArcade = "spend.arcade"; // net losses at an /arcade game
    public const string SpendTax = "spend.tax";       // the /pay tax, burned (PebbleService.PayAsync)
    public const string SpendPack = "spend.pack";     // collection packs from /inventory shop (InventoryService.OpenPackAsync)
    public const string SpendBribe = "spend.bribe";   // /bribe, both kinds (BribeService)
    public const string SpendShoutout = "spend.shoutout"; // a dedication, once posted (ShoutoutService.MarkShownAsync)
    public const string SpendJar = "spend.jar";           // cailloux poured into the jar (JarService.GiveAsync)
    public const string SpendLottery = "spend.lottery";   // lottery tickets, debited at purchase (LotteryService.BuyAsync)

    public const string SpendGarden = "spend.garden";     // plots, enlargements and the like at /garden

    // What people did.
    public const string ActMeal = "act.meal";
    public const string ActPet = "act.pet";
    public const string ActGame = "act.game";
    public const string ActVisit = "act.visit";
    public const string ActForage = "act.forage";
    public const string ActTrade = "act.trade";
    public const string ActGive = "act.give";
    public const string ActBath = "act.bath";
    public const string ActMedicine = "act.medicine";
    public const string ActTrain = "act.train";      // /plynling train (the RPG's drill)

    public const string ActHarvest = "act.harvest";          // a harvest at /garden
    public const string ActGardenHelp = "act.garden_help";   // a hand given to someone else's garden

    // What they found and bought.
    public const string ItemFound = "item.found";
    public const string ItemHarvested = "item.harvested";    // units of produce harvested
    public const string ItemSet = "item.set";
    public const string CosBought = "cos.bought";
    public const string CosCrafted = "cos.crafted";

    public static readonly IReadOnlyList<string> Earnings = new[] { EarnWork, EarnPassive, EarnGame, EarnGift, EarnBadge, EarnCollection, EarnSale, EarnAdmin, EarnEvent, EarnQuiz, EarnArcade, EarnDaily, EarnLottery, EarnGiveaway, EarnProduce };
    public static readonly IReadOnlyList<string> Spendings = new[] { SpendShop, SpendMeal, SpendMealOther, SpendCosmetic, SpendCraft, SpendAdmin, SpendMedicine, SpendArcade, SpendTax, SpendPack, SpendBribe, SpendShoutout, SpendJar, SpendLottery, SpendGarden };
    public static readonly IReadOnlyList<string> Activities = new[] { ActMeal, ActPet, ActGame, ActVisit, ActForage, ActTrade, ActGive, ActBath, ActMedicine, ActTrain, ActHarvest, ActGardenHelp };
    public static readonly IReadOnlyList<string> Findings = new[] { ItemFound, ItemSet, CosBought, CosCrafted, ItemHarvested };

    /// <summary>Adds <paramref name="amount"/> to today's counter. Not saved: the caller's save carries it.</summary>
    public static async Task AddAsync(AppDbContext db, ulong guildId, string metric, long amount, DateTimeOffset now)
    {
        if (amount == 0) return;
        var day = AppTime.DayKey(now);
        var row = db.EconomyDailyStats.Local.FirstOrDefault(r => r.GuildId == guildId && r.Day == day && r.Metric == metric)
                  ?? await db.EconomyDailyStats.FirstOrDefaultAsync(r => r.GuildId == guildId && r.Day == day && r.Metric == metric);
        if (row is null)
        {
            row = new EconomyDailyStat { GuildId = guildId, Day = day, Metric = metric };
            db.EconomyDailyStats.Add(row);
        }
        row.Value += amount;
    }
}
