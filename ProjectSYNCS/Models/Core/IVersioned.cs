namespace ProjectSYNCS.Models;

/// <summary>
/// A row two units of work can change at once: the second save throws instead of overwriting the first.
/// <c>AppDbContext</c> moves <see cref="Version"/> on every update and has EF's WHERE carry the one it read
/// (SQLite has no rowversion).
/// </summary>
public interface IVersioned
{
    int Version { get; set; }
}
