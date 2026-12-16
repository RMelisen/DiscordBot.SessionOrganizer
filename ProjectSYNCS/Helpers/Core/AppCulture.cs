using System.Globalization;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// The culture every French date, number and comparison goes through. The bot sets no culture of
/// its own (CLAUDE.md, Time and culture), so anything formatted for people names this one.
/// </summary>
public static class AppCulture
{
    public static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
}
