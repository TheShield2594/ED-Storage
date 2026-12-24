namespace AncientReliquary.Rules;

/// <summary>One filled slot, as the game holds it right now. <paramref name="Gear"/> is the item's own id for gear, and 0 for
/// plain stacks, which have none. <paramref name="Container"/> counts through the list of containers that was read.</summary>
public sealed record Stack(int Container, int Slot, uint Item, uint Gear, int Count, int Level, int Rarity, int StackSize);

/// <summary>One tile on screen: all plain stacks of one item together, or a single piece of gear.</summary>
public sealed record Entry(uint Item, uint Gear, long Count, int Level, int Rarity, int StackSize)
{
    public bool IsGear => Gear != 0;

    public bool Holds(Stack stack) => stack.Item == Item && stack.Gear == Gear;
}

/// <summary>Plain rules for showing and choosing stacks. No Kiln calls here, so they can be tested without the game.</summary>
public static class Stock
{
    /// <summary>Combines matching stacks into one entry each, in the order they are first seen. Gear stays one by one,
    /// because two swords can differ in level, perks and gems.</summary>
    public static List<Entry> Combine(IEnumerable<Stack> stacks) =>
        [.. stacks.GroupBy(s => (s.Item, s.Gear)).Select(g =>
        {
            Stack first = g.First();
            return new Entry(first.Item, first.Gear, g.Sum(s => (long)s.Count), first.Level, first.Rarity, first.StackSize);
        })];

    /// <summary>Entries whose name holds every typed word, in any order, sorted by name.</summary>
    public static List<Entry> Search(IEnumerable<Entry> entries, string typed, Func<Entry, string> nameOf)
    {
        string[] words = typed.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return [.. entries
            .Where(e => words.All(w => nameOf(e).Contains(w, StringComparison.CurrentCultureIgnoreCase)))
            .OrderBy(nameOf, StringComparer.CurrentCultureIgnoreCase).ThenByDescending(e => e.Level).ThenBy(e => e.Gear)];
    }

    /// <summary>The next stack to move from. The smallest goes first, so slots become free sooner.</summary>
    public static Stack? Next(IEnumerable<Stack> stacks, Entry wanted, ISet<(int, int)> skip) =>
        stacks.Where(s => wanted.Holds(s) && !skip.Contains((s.Container, s.Slot))).MinBy(s => s.Count);

    /// <summary>The game splits at most this many off a stack in one move. Measured, see docs/findings.md.</summary>
    public const int MostSplitOff = 128;

    /// <summary>How many to ask for in one move: the whole stack, or a part the game can split off.</summary>
    public static int Portion(int stack, long wanted) => stack <= wanted ? stack : (int)Math.Min(wanted, MostSplitOff);

    /// <summary>What "deposit matching" moves: plain items in the backpack that the box already holds.</summary>
    public static List<Entry> Matching(IEnumerable<Stack> backpack, IEnumerable<Stack> box)
    {
        HashSet<uint> known = [.. box.Where(s => s.Gear == 0).Select(s => s.Item)];
        return [.. Combine(backpack).Where(e => !e.IsGear && known.Contains(e.Item))];
    }
}
