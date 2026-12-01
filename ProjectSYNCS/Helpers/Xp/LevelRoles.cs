namespace ProjectSYNCS.Helpers;

/// <summary>One level tier: from <paramref name="Level"/> on, the member holds <paramref name="RoleId"/>.</summary>
public readonly record struct LevelRoleTier(int Level, ulong RoleId);

// The rules of the level roles (/config level-roles), without a gateway. One tier at a time: a member
// holds the role of the highest tier they have reached, and loses it on reaching the next (the
// owner's call). A strict mirror like the Plynling role (RoleMirror applies it), so a role given by
// hand to someone outside its band is taken back, and /admin xp remove can move someone down a tier.
public static class LevelRoles
{
    /// <summary>
    /// Tiers per guild (the owner's number). Each one is a pass of its own every hour and a line in
    /// /config level-roles list, which the checks hold under 2000 at this many.
    /// </summary>
    public const int MaxTiers = 30;

    /// <summary>The highest level a tier can sit at (the option's MaxValue).</summary>
    public const int MaxLevel = 500;

    /// <summary>The tier someone at <paramref name="level"/> holds: the highest one reached, or null below them all.</summary>
    public static LevelRoleTier? Held(IReadOnlyList<LevelRoleTier> tiers, int level) =>
        tiers.Where(t => t.Level <= level).OrderByDescending(t => t.Level).Cast<LevelRoleTier?>().FirstOrDefault();

    /// <summary>Whether someone at <paramref name="level"/> should hold <paramref name="tier"/>'s role.</summary>
    public static bool ShouldHold(IReadOnlyList<LevelRoleTier> tiers, LevelRoleTier tier, int level) =>
        Held(tiers, level) is { } held && held.Level == tier.Level;

    /// <summary>
    /// The level band of <paramref name="tier"/>: from its level, up to the next tier's (excluded), or
    /// with no end for the top tier.
    /// </summary>
    public static (int From, int? Until) Band(IReadOnlyList<LevelRoleTier> tiers, LevelRoleTier tier) =>
        (tier.Level, tiers.Where(t => t.Level > tier.Level).Select(t => (int?)t.Level).Min());

    /// <summary>The tier just below <paramref name="level"/>, whose holders give it up for this one, or null.</summary>
    public static LevelRoleTier? Below(IReadOnlyList<LevelRoleTier> tiers, int level) =>
        tiers.Where(t => t.Level < level).OrderByDescending(t => t.Level).Cast<LevelRoleTier?>().FirstOrDefault();

    /// <summary>The tiers sorted by level, the one order every reader shows them in.</summary>
    public static IReadOnlyList<LevelRoleTier> Sorted(IEnumerable<LevelRoleTier> tiers) =>
        tiers.OrderBy(t => t.Level).ToList();

    /// <summary>
    /// Why <paramref name="roleId"/> can't become tier <paramref name="level"/>'s role here, or null.
    /// A role another tier or another mirror already owns would be given and taken by two rules at once.
    /// </summary>
    public static string? Conflict(IReadOnlyList<LevelRoleTier> tiers, int level, ulong roleId,
        ulong plynlingRoleId, ulong quizRoleId, ulong moderatorRoleId)
    {
        if (tiers.FirstOrDefault(t => t.RoleId == roleId && t.Level != level) is { RoleId: not 0 } other)
            return $"Ce rôle est déjà celui du niveau {other.Level}. Un rôle par palier, sinon je me contredis (ᵕ • ᴗ •)";
        if (roleId == plynlingRoleId)
            return "C'est déjà le rôle Plynling : je ne peux pas le donner selon deux règles à la fois.";
        if (roleId == quizRoleId)
            return "C'est déjà le rôle de la grosse tête : je ne peux pas le donner selon deux règles à la fois.";
        if (roleId == moderatorRoleId)
            return "C'est le rôle modérateur : le distribuer selon le niveau donnerait le vote de `/shame` à n'importe qui.";
        return CapRefusal(tiers, level);
    }

    /// <summary>Why a tier can't be added at <paramref name="level"/> (the cap), or null. Replacing a tier's role always fits.</summary>
    public static string? CapRefusal(IReadOnlyList<LevelRoleTier> tiers, int level) =>
        tiers.All(t => t.Level != level) && tiers.Count >= MaxTiers
            ? $"Il y a déjà {MaxTiers} paliers, c'est le maximum. Retire-en un avec `/config level-roles clear` d'abord."
            : null;
}
