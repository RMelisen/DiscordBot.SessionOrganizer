using Discord.WebSocket;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectSYNCS.Data;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

/// <summary>
/// A fresh database per scenario: a real SQLite, so every query must translate, in memory and gone once disposed.
/// A check file derives its own when it writes the same rows again and again.
/// </summary>
public class TestDb : IDisposable
{
    protected SqliteConnection Connection { get; } = new("DataSource=:memory:");
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDb()
    {
        Connection.Open();
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(Connection).Options;
        Services = new ServiceCollection().AddDbContext<AppDbContext>(o => o.UseSqlite(Connection)).BuildServiceProvider();
        using var c = New();
        c.Database.EnsureCreated();
    }

    /// <summary>What a singleton opens its scopes on.</summary>
    public ServiceProvider Services { get; }

    public AppDbContext New() => new(_options);

    public PlynlingService Plynlings(AppDbContext c) => new(c, NullLogger<PlynlingService>.Instance, new PlynlingCooldowns(),
        new BadgeAwarder(Services, new DiscordSocketClient(), NullLogger<BadgeAwarder>.Instance));

    public void Wallet(ulong guild, ulong user, long balance)
    {
        using var c = New();
        c.PebbleWallets.Add(new PebbleWallet { GuildId = guild, UserId = user, Balance = balance });
        c.SaveChanges();
    }

    /// <summary>What a member holds, 0 without a wallet.</summary>
    public long Balance(ulong guild, ulong user)
    {
        using var c = New();
        return c.PebbleWallets.Where(w => w.GuildId == guild && w.UserId == user).Select(w => w.Balance).FirstOrDefault();
    }

    public void Dispose()
    {
        Services.Dispose();
        Connection.Dispose();
    }
}
