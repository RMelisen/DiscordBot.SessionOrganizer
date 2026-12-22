namespace ProjectSYNCS.Helpers;

// Not stored. Each action checks in its own order (see the method), not in the order of this list.
public enum GardenOutcome
{
    Done, NotOwner, UnknownPlot, Locked, WrongType, Busy, NotReady, Idle, TooPoor, MaxSize,
    OwnGarden, AlreadyHelpedToday, HelpsFull, Bot,
    AlreadyReady,   // a help on a crop that is already ripe
    Stale,          // a purchase or an enlargement confirmed at a price that is no longer the next one; nothing charged
}

public sealed record HarvestLine(string ProductKey, int Units);
