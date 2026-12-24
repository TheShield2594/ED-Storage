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

/// <summary>Player to server: a wish to move items. <paramref name="Socket"/> and <paramref name="Seen"/>,
/// the core the player saw in it, only count for cores. The server checks everything.</summary>
public sealed record MoveRequest(uint Number, uint Box, Wish Kind, uint Item, uint Gear, long Count, int Socket = 0, uint Seen = 0) : INetMessage<MoveRequest>
{
    public void Encode(NetWriter w) => w.UInt32(Number).UInt32(Box).Byte((byte)Kind).UInt32(Item).UInt32(Gear).Int64(Count).Int32(Socket).UInt32(Seen);
    public static MoveRequest Decode(ref NetReader r) =>
        new(r.UInt32(), r.UInt32(), (Wish)r.Byte(), r.UInt32(), r.UInt32(), r.Int64(), r.Int32(), r.UInt32());
}

/// <summary>Server to player: what the box and the player's backpack hold. <paramref name="Cores"/> is the core in each socket,
/// 0 for none; <paramref name="Capacity"/> is how many stacks they make room for.</summary>
/// <param name="Usable">False: this is not a box you can use from here.</param>
public sealed record BoxView(uint Box, bool Usable, bool Open, int Used, int Capacity, IReadOnlyList<uint> Cores,
    IReadOnlyList<Entry> Stored, IReadOnlyList<Entry> Backpack)
    : INetMessage<BoxView>
{
    private const int MostEntries = 4096;

    public static BoxView None(uint box) => new(box, false, false, 0, 0, new uint[BoxSpace.Sockets], [], []);

    public void Encode(NetWriter w)
    {
        w.UInt32(Box).Bool(Usable).Bool(Open).Int32(Used).Int32(Capacity);
        for (int i = 0; i < BoxSpace.Sockets; i++) w.UInt32(Cores[i]);
        Write(w, Stored);
        Write(w, Backpack);
    }

    public static BoxView Decode(ref NetReader r) =>
        new(r.UInt32(), r.Bool(), r.Bool(), r.Int32(), r.Int32(), ReadCores(ref r), Read(ref r), Read(ref r));

    private static uint[] ReadCores(ref NetReader r)
    {
        uint[] cores = new uint[BoxSpace.Sockets];
        for (int i = 0; i < cores.Length; i++) cores[i] = r.UInt32();
        return cores;
    }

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
