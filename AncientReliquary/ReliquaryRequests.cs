using AncientReliquary.Net;
using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>Answers players' requests. Their game only sends wishes: every check happens here. Tick thread only.</summary>
public sealed class ReliquaryRequests(ReliquaryGuard guard, Logger log)
{
    /// <summary>Per connection: the last request number, and the box and kind of the one still running.</summary>
    private sealed class Line
    {
        public uint LastNumber;
        public bool Busy, Cores;
        public EntityId Box;
    }

    private readonly Dictionary<NetPeer, Line> _lines = [];

    public void Forget(NetPeer peer) => _lines.Remove(peer);

    public void OnLook(LookRequest request, NetContext from) =>
        from.Reply(See(from.Player, new EntityId(request.Box), request.Open));

    /// <summary>The nearest box this player can reach, opened. For /reliquary open.</summary>
    public BoxView? Nearest(EntityId player)
    {
        EntityId box = NearestBox(player);
        return box.IsNone ? null : See(player, box, open: true);
    }

    private EntityId NearestBox(EntityId player) => guard.Boxes.Where(b => MayUse(player, b)).MinBy(b => Distance(player, b));

    /// <summary>For /reliquary addcore, a way without the window: the best core in the backpack goes into the first free socket
    /// of the nearest box.</summary>
    public async Task<string> AddCore(EntityId player)
    {
        EntityId box = NearestBox(player);
        if (box.IsNone || Storage.SpaceOf(box) is not { } space) return "No Ancient Reliquary is close enough.";
        if (Sockets.FirstFree(space) is not { } socket) return "Every socket is taken.";
        Stack? core = Storage.Read(Side.Backpack(player)).Where(s => KeepingCores.RoomOf(s.Item) > 0).MaxBy(s => KeepingCores.RoomOf(s.Item));
        return core == null ? "There is no Keeping Core in your backpack." : await Sockets.Set(player, box, socket, core.Item);
    }

    public void OnMove(MoveRequest request, NetContext from) => _ = Handle(request, from);

    private async Task Handle(MoveRequest request, NetContext from)
    {
        if (!_lines.TryGetValue(from.Sender, out Line? line)) _lines[from.Sender] = line = new Line();
        if (!RequestRules.IsNew(request.Number, line.LastNumber)) return;
        line.LastNumber = request.Number;

        EntityId player = from.Player, box = new(request.Box);
        string text;
        if (line.Busy) text = "Still moving. Wait a moment.";
        else if (!MayUse(player, box)) text = "You are too far from the reliquary.";
        else if (!RequestRules.IsSensible(request.Kind, request.Item, request.Count, request.Socket)) text = "Nothing moved.";
        else if (!Items.CheckedMovesAvailable) text = "Kiln cannot move items safely on this game version. Nothing moved.";
        else if (IsInTheWay(box, IsAboutCores(request))) text = "Someone else is moving things here. Try again in a moment.";
        else
        {
            (line.Busy, line.Box, line.Cores) = (true, box, IsAboutCores(request));
            try { text = await Move(request, player, box, () => from.Sender.State == NetPeerState.Ready && MayUse(player, box)); }
            catch (Exception error) // a move is one game transaction: it happened or it did not, so nothing is lost here
            {
                log.Error(error, "A move failed");
                text = "Something went wrong. Check your items; the server log has the details.";
            }
            finally { line.Busy = false; }
        }
        from.Reply(See(player, box, open: false));
        from.Reply(new MoveAnswer(request.Number, text));
    }

    private static bool IsAboutCores(MoveRequest request) => request.Kind is Wish.SetCore or Wish.TakeCore;

    /// <summary>Cores never change while others move items in the same box, or the room could be gone under a deposit.</summary>
    private bool IsInTheWay(EntityId box, bool cores) => _lines.Values.Any(l => l.Busy && l.Box == box && (cores || l.Cores));

    private static async Task<string> Move(MoveRequest request, EntityId player, EntityId box, Func<bool> mayGoOn)
    {
        if (request.Kind == Wish.TakeCore) return await Sockets.Take(player, box, request.Socket);
        if (request.Kind == Wish.SetCore) return await Sockets.Set(player, box, request.Socket, request.Item);

        Side backpack = Side.Backpack(player), boxes = Side.Boxes(box);
        bool taking = request.Kind == Wish.Withdraw;
        Side from = taking ? boxes : backpack, to = taking ? backpack : boxes;

        List<Entry> held = Stock.Combine(Storage.Read(from));
        List<Entry> wanted = request.Kind == Wish.DepositMatching
            ? Stock.Matching(Storage.Read(backpack), Storage.Read(boxes))
            : [.. held.Where(e => e.Item == request.Item && e.Gear == request.Gear)];
        if (wanted.Count == 0 && request.Kind != Wish.DepositMatching) return "That item is no longer there. Nothing moved.";

        long asked = 0, moved = 0;
        bool full = false;
        foreach (Entry entry in wanted)
        {
            long count = request.Kind == Wish.DepositMatching ? entry.Count : Math.Min(request.Count, entry.Count);
            Moved result = await Storage.Move(from, to, entry, count, mayGoOn);
            asked += count;
            moved += result.Count;
            full |= result.Full;
        }
        return RequestRules.Answer(request.Kind, asked, moved, full);
    }

    private BoxView See(EntityId player, EntityId box, bool open)
    {
        if (!KilnFeatures.Ready || !MayUse(player, box) || Storage.SpaceOf(box) is not { } space) return BoxView.None(box.Value);
        return new BoxView(box.Value, true, open, space.Used, space.Capacity, space.Cores,
            Stock.Combine(Storage.Read(Side.Boxes(box))), Stock.Combine(Storage.Read(Side.Backpack(player))));
    }

    private bool MayUse(EntityId player, EntityId box) =>
        !player.IsNone && RequestRules.MayUse(guard.IsBox(box), Distance(player, box));

    private static double? Distance(EntityId player, EntityId box) =>
        World.Position(player) is { } a && World.Position(box) is { } b ? a.DistanceTo(b) : null;
}
