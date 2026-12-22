namespace ProjectSYNCS.Helpers;

/// <summary>How the maps kept in memory stay small: what is past its time goes as something new comes in.</summary>
public static class MapSweep
{
    /// <summary>
    /// Removes the entries <paramref name="gone"/> picks and says how many, like <c>HashSet.RemoveWhere</c>. Both
    /// kinds of dictionary allow it mid-walk; a plain one still needs its caller's lock.
    /// </summary>
    public static int RemoveWhere<TKey, TValue>(this IDictionary<TKey, TValue> map, Func<TKey, TValue, bool> gone)
    {
        var count = 0;
        foreach (var (key, value) in map)
            if (gone(key, value) && map.Remove(key)) count++;
        return count;
    }
}
