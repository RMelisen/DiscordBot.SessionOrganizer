using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS;
using ProjectSYNCS.Data;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

// Settings come from appsettings.json, then the user secrets (in development), then the environment: the last wins.
var builder = Host.CreateApplicationBuilder(args);
// Built here, not by the container: logging exists before it, and IncidentLogProvider counts into it.
var counter = new ActivityCounter();
builder.Logging.AddProvider(new IncidentLogProvider(counter));
builder.Services.AddSyncs(builder.Configuration, counter);
var host = builder.Build();
var logs = host.Services.GetRequiredService<ILoggerFactory>();

// The story files compile on first touch; a broken one must stop the bot here, naming every
// error, not surface as a TypeInitializationException on the first Plynling event.
try
{
    _ = StoryCatalog.Compiled;
    // The visit scenes too (Stories/Visits/*.visit): a bad file, or a bond and hour left with no
    // scene to draw, stops the bot here rather than on someone's /plynling visit.
    _ = VisitCatalog.Scenes;
    _ = VisitCatalog.Confession;
}
catch (StoryLoadException ex)
{
    var storyLog = logs.CreateLogger("StoryCatalog");
    foreach (var error in ex.Errors) storyLog.LogCritical("Story file error: {Error}", error);
    // The console logger writes from a background queue; disposing the host flushes it before the crash.
    host.Dispose();
    throw;
}

// BotChat is static; the one thing it needs from DI is the sticker gate.
BotChat.FollowUp = host.Services.GetRequiredService<StickerService>().TryFollowUp;
// The painter is static too: a dressed picture it can't draw (the card falls back to the link) is logged here.
var painterLog = logs.CreateLogger("PlynlingPainter");
PlynlingPainter.Log = m => painterLog.LogWarning("{Message}", m);
// Compile the image codec off the startup path, so the first dressed card isn't the slow one.
_ = Task.Run(PlynlingPainter.WarmUp);

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    // Write-ahead log: reads no longer wait behind a write, which the loops, the trackers and
    // the commands all contend for on the Pi. Stored in the file, so this is a no-op after the
    // first start. Adds ProjectSYNCS.db-wal / -shm beside the database (see deployment.md).
    await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
}

// The Plynling score's one-off rebuild of the history kept before it shipped: after the migrations, before
// the bot connects, so no live action lands in between. A no-op once every row is rebuilt.
await PlynlingScoreRebuild.RunAsync(host.Services, logs.CreateLogger("PlynlingScoreRebuild"), DateTimeOffset.UtcNow);

await host.RunAsync();
