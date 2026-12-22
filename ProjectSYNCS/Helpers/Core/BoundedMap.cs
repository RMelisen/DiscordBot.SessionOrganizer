using System.Diagnostics.CodeAnalysis;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// What she remembers of the last N things and forgets of the oldest beyond that: <see cref="BoundedSet{T}"/>
/// with something attached to each. Owns its lock, unlike the set: every call here is whole by itself.
/// </summary>
public sealed class BoundedMap<TKey, TValue>(int capacity) where TKey : notnull
{
    private readonly object _lock = new();
    private readonly Dictionary<TKey, TValue> _items = new();
    private readonly Queue<TKey> _order = new();

    /// <summary>Keeps <paramref name="value"/>, in place of an earlier one. A key ages from when it first came.</summary>
    public void Set(TKey key, TValue value)
    {
        lock (_lock)
        {
            if (!_items.ContainsKey(key)) _order.Enqueue(key);
            _items[key] = value;
            if (_order.Count > capacity) _items.Remove(_order.Dequeue());
        }
    }

    public bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        lock (_lock) return _items.TryGetValue(key, out value);
    }

    /// <summary>Takes it out: of two callers at once, one gets it.</summary>
    public bool TryTake(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        lock (_lock) return _items.Remove(key, out value);
    }
}
