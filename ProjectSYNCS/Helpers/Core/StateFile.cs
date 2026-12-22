using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// A small JSON file next to the database that a service keeps across restarts (the list is in
/// docs/agents/deployment.md). Only the database's folder persists on the Pi, so every state file
/// lives there.
/// </summary>
/// <remarks>
/// Neither reading nor writing throws: a state file is a convenience, and losing one only costs
/// what the caller says in <c>ifUnreadable</c> / <c>ifUnwritable</c>, which goes in the warning.
/// Writes go to a temporary file swapped in afterwards, so a power cut mid-write leaves the old
/// file whole rather than a truncated one that reads as nothing.
/// </remarks>
public sealed class StateFile
{
    public string Path { get; }
    private readonly ILogger _logger;

    public StateFile(IConfiguration config, string fileName, ILogger logger)
    {
        Path = PathFor(config, fileName);
        _logger = logger;
    }

    /// <summary>The database itself.</summary>
    public static string DatabasePath(IConfiguration config) => System.IO.Path.GetFullPath(config["Database:Path"] ?? "ProjectSYNCS.db");

    /// <summary>Where <paramref name="fileName"/> lives: beside the database.</summary>
    public static string PathFor(IConfiguration config, string fileName) =>
        System.IO.Path.Combine(System.IO.Path.GetDirectoryName(DatabasePath(config)) ?? ".", fileName);

    /// <summary>The file parsed by <paramref name="parse"/>; default when missing or unreadable.</summary>
    public T? Read<T>(Func<string, T?> parse, string ifUnreadable)
    {
        try
        {
            if (File.Exists(Path)) return parse(File.ReadAllText(Path));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read {Path}; {Consequence}", Path, ifUnreadable);
        }
        return default;
    }

    public T? ReadJson<T>(string ifUnreadable) =>
        Read(json => JsonSerializer.Deserialize<T>(json), ifUnreadable);

    public void Write(string text, string ifUnwritable)
    {
        var temp = Path + ".tmp";
        try
        {
            File.WriteAllText(temp, text);
            File.Move(temp, Path, overwrite: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not write {Path}; {Consequence}", Path, ifUnwritable);
        }
    }

    public void WriteJson<T>(T value, string ifUnwritable) =>
        Write(JsonSerializer.Serialize(value), ifUnwritable);
}
