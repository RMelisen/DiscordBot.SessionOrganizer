namespace ProjectSYNCS.Helpers;

// One item found — by foraging, a gift, a game or a visit — and any collection it completed.
public sealed record ItemFind(ItemInfo Item, IReadOnlyList<CollectionSet> Completed);
