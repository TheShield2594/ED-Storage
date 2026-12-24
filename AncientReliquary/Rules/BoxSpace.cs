namespace AncientReliquary.Rules;

/// <summary>One slot of a box, as far as space is concerned. An empty slot has count 0.</summary>
public readonly record struct SlotUse(uint Item, bool IsGear, int Count)
{
    public bool IsEmpty => Item == 0 || Count == 0;
}

/// <summary>
/// How much a box can hold, and where things go in it. The last slots of the box are its sockets. Keeping Cores in the sockets
/// make room; every other filled slot counts as one stack. Which slots the stacks lie in does not matter, only how many
/// there are, so nothing ever has to be moved aside. No Kiln calls here, so it can be tested without the game.
/// </summary>
/// <param name="slots">Every slot of the box, in order.</param>
/// <param name="roomOf">How many stacks an item makes room for as a core; 0 for anything that is not a core.</param>
public sealed class BoxSpace(IReadOnlyList<SlotUse> slots, Func<uint, int> roomOf)
{
    /// <summary>How many cores a box takes.</summary>
    public const int Sockets = 5;

    /// <summary>The sockets are the last slots of the box.</summary>
    public const int FirstSocket = BoxRules.MaxSlots - Sockets;

    /// <summary>The core in each socket, 0 for none.</summary>
    public IReadOnlyList<uint> Cores { get; } =
        [.. Enumerable.Range(FirstSocket, Sockets).Select(i => i < slots.Count && !slots[i].IsEmpty && roomOf(slots[i].Item) > 0 ? slots[i].Item : 0)];

    /// <summary>How many stacks lie in the box. Cores in sockets do not count.</summary>
    public int Used => slots.Count(s => !s.IsEmpty) - Cores.Count(c => c != 0);

    /// <summary>How many stacks the box may hold. The only place that decides capacity: the Flame level could join in here.</summary>
    public int Capacity => CapacityWith(Cores);

    public bool HasRoom => Used < Capacity;

    /// <summary>How many stacks must leave before the core in this socket may be replaced by another (0: by nothing).</summary>
    public int StacksInTheWay(int socket, uint replacement) =>
        Math.Max(0, Used - CapacityWith(Cores.Select((core, i) => i == socket ? replacement : core)));

    /// <summary>True when something that is not a core lies in this socket. Only boxes from before the cores have that.</summary>
    public bool IsBlocked(int socket) => FirstSocket + socket < slots.Count && !slots[FirstSocket + socket].IsEmpty && Cores[socket] == 0;

    /// <summary>Where the next items go: onto a stack of the same kind that is not full, else into an empty slot if there is
    /// room for another stack. Null when the box is full.</summary>
    public (int Slot, int Room)? Place(uint item, bool isGear, int stackSize)
    {
        for (int i = 0; i < FirstSocket && i < slots.Count && !isGear; i++)
            if (!slots[i].IsEmpty && !slots[i].IsGear && slots[i].Item == item && slots[i].Count < stackSize) return (i, stackSize - slots[i].Count);
        for (int i = 0; i < FirstSocket && i < slots.Count && HasRoom; i++)
            if (slots[i].IsEmpty) return (i, stackSize);
        return null;
    }

    /// <summary>The slots a player may not touch on the game's own chest screen: always the sockets, and every empty slot when
    /// the box is full or may not be filled now. Our own window goes through the server, which knows the rules.</summary>
    public IReadOnlyList<int> Locked(bool mayStore = true) =>
        [.. Enumerable.Range(0, slots.Count).Where(i => i >= FirstSocket || (slots[i].IsEmpty && !(HasRoom && mayStore)))];

    private int CapacityWith(IEnumerable<uint> cores) => Math.Min(FirstSocket, cores.Sum(roomOf));
}
