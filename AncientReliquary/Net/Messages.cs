using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary.Net;

/// <summary>Player to server: what is in this container? <paramref name="Open"/> comes back in the answer: true when the player
/// just opened it, false when an open window refreshes itself.</summary>
public sealed record LookRequest(uint Box, bool Open) : INetMessage<LookRequest>
{
    public void Encode(NetWriter w) => w.UInt32(Box).Bool(Open);
    public static LookRequest Decode(ref NetReader r) => new(r.UInt32(), r.Bool());
}

/// <summary>Player to server: a wish to move items. The server checks everything.</summary>
public sealed record MoveRequest(uint Number, uint Box, Wish Kind, uint Item, uint Gear, long Count) : INetMessage<MoveRequest>
{
    public void Encode(NetWriter w) => w.UInt32(Number).UInt32(Box).Byte((byte)Kind).UInt32(Item).UInt32(Gear).Int64(Count);
    public static MoveRequest Decode(ref NetReader r) =>
        new(r.UInt32(), r.UInt32(), (Wish)r.Byte(), r.UInt32(), r.UInt32(), r.Int64());
}

/// <summary>Server to player: what the box and the player's backpack hold. Slots 0 means: not a box you can use from here.</summary>
public sealed record BoxView(uint Box, bool Open, int UsedSlots, int Slots, IReadOnlyList<Entry> Stored, IReadOnlyList<Entry> Backpack)
    : INetMessage<BoxView>
{
    private const int MostEntries = 4096;

    public static BoxView None(uint box) => new(box, false, 0, 0, [], []);

    public void Encode(NetWriter w)
    {
        w.UInt32(Box).Bool(Open).Int32(UsedSlots).Int32(Slots);
        Write(w, Stored);
        Write(w, Backpack);
    }

    public static BoxView Decode(ref NetReader r) =>
        new(r.UInt32(), r.Bool(), r.Int32(), r.Int32(), Read(ref r), Read(ref r));

    private static void Write(NetWriter w, IReadOnlyList<Entry> entries)
    {
        w.Int32(entries.Count);
        foreach (Entry e in entries)
            w.UInt32(e.Item).UInt32(e.Gear).Int64(e.Count).Int32(e.Level).Int32(e.Rarity).Int32(e.StackSize);
    }

    private static List<Entry> Read(ref NetReader r)
    {
        int count = r.Int32();
        if (count is < 0 or > MostEntries) throw new NetFormatException($"{count} entries");
        List<Entry> entries = new(count);
        for (int i = 0; i < count; i++) entries.Add(new Entry(r.UInt32(), r.UInt32(), r.Int64(), r.Int32(), r.Int32(), r.Int32()));
        return entries;
    }
}

/// <summary>Server to player: how a wish ended, in words.</summary>
public sealed record MoveAnswer(uint Number, string Text) : INetMessage<MoveAnswer>
{
    public void Encode(NetWriter w) => w.UInt32(Number).String(Text);
    public static MoveAnswer Decode(ref NetReader r) => new(r.UInt32(), r.String(512));
}
