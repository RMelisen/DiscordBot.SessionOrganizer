using Microsoft.EntityFrameworkCore;
using ProjectSYNCS.Data;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

// EF access for /remindme — transient. PersonalReminderService (the loop) opens a scope around it.
public class PersonalReminderStore
{
    // Per person who asked (their own, and those they asked for others), so nobody turns her into a
    // spam cannon.
    public const int MaxPending = 15;

    private readonly AppDbContext _db_context;

    public PersonalReminderStore(AppDbContext db_context)
    {
        _db_context = db_context;
    }

    // What counts against someone's cap: what they asked, for themselves or for others. What others
    // asked for them doesn't.
    public async Task<int> CountPendingAsync(ulong userId) =>
        await _db_context.PersonalReminders.CountAsync(r =>
            !r.Sent && (r.AskedById == userId || (r.AskedById == 0 && r.UserId == userId)));

    // askedById: who asked, when it isn't the person reminded (0 otherwise).
    public async Task<PersonalReminder> AddAsync(ulong guildId, ulong channelId, ulong userId, string text, DateTimeOffset dueAt,
        ulong askedById = 0)
    {
        var reminder = New(guildId, channelId, userId, text, dueAt, askedById);
        _db_context.PersonalReminders.Add(reminder);
        await _db_context.SaveChangesAsync();
        return reminder;
    }

    // Cancelled reminders, saved again as they were: all in one save, so trying again after a failure
    // can't add some of them twice.
    public async Task RestoreAsync(IEnumerable<PersonalReminder> copies)
    {
        _db_context.PersonalReminders.AddRange(copies.Select(r =>
            New(r.GuildId, r.ChannelId, r.UserId, r.Text, r.DueAt, r.AskedById)));
        await _db_context.SaveChangesAsync();
    }

    private static PersonalReminder New(ulong guildId, ulong channelId, ulong userId, string text, DateTimeOffset dueAt,
        ulong askedById) => new()
    {
        GuildId = guildId,
        ChannelId = channelId,
        UserId = userId,
        AskedById = askedById == userId ? 0 : askedById,
        Text = text,
        DueAt = dueAt,
    };

    // Soonest first: theirs, those others asked for them, and those they asked for others.
    public async Task<List<PersonalReminder>> GetPendingAsync(ulong userId)
    {
        var rows = await _db_context.PersonalReminders.AsNoTracking()
            .Where(r => (r.UserId == userId || r.AskedById == userId) && !r.Sent)
            .ToListAsync();
        return rows.OrderBy(r => r.DueAt).ToList();
    }

    // The person reminded, or whoever asked for it, can cancel it. Returns whether something was deleted.
    public async Task<bool> CancelAsync(int id, ulong userId) =>
        await _db_context.PersonalReminders
            .Where(r => r.Id == id && (r.UserId == userId || r.AskedById == userId) && !r.Sent)
            .ExecuteDeleteAsync() == 1;

    // A new time for a pending reminder, by the person reminded or who asked (« décale mon rappel »).
    public async Task<bool> MoveAsync(int id, ulong userId, DateTimeOffset dueAt) =>
        await _db_context.PersonalReminders
            .Where(r => r.Id == id && (r.UserId == userId || r.AskedById == userId) && !r.Sent)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.DueAt, dueAt)) == 1;

    public async Task<List<PersonalReminder>> GetDueAsync(DateTimeOffset now)
    {
        var rows = await _db_context.PersonalReminders.AsNoTracking()
            .Where(r => !r.Sent)
            .ToListAsync();
        return rows.Where(r => r.DueAt <= now).OrderBy(r => r.DueAt).ToList();
    }

    // The once-only claim before sending: true for the caller who flipped it.
    public async Task<bool> ClaimSendAsync(int id) =>
        await _db_context.PersonalReminders
            .Where(r => r.Id == id && !r.Sent)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.Sent, true)) == 1;

    // A delivered reminder has nothing left to say: the row goes. (One whose send crashed stays
    // flagged, harmlessly, and never goes out twice.)
    public async Task DeleteAsync(int id) =>
        await _db_context.PersonalReminders.Where(r => r.Id == id).ExecuteDeleteAsync();
}
