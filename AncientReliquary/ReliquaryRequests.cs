using AncientReliquary.Net;
using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>Answers players' requests. Their game only sends wishes: every check happens here. Tick thread only.</summary>
public sealed class ReliquaryRequests(ReliquaryGuard guard, Logger log)
{
    /// <summary>Per connection: the last request number, and whether one is still running.</summary>
    private sealed class Line
    {
        public uint LastNumber;
        public bool Busy;
    }

    private readonly Dictionary<NetPeer, Line> _lines = [];

    public void Forget(NetPeer peer) => _lines.Remove(peer);

    public void OnLook(LookRequest request, NetContext from) =>
        from.Reply(See(from.Player, new EntityId(request.Box), request.Open));

    /// <summary>The nearest box this player can reach, opened. For /reliquary open.</summary>
    public BoxView? Nearest(EntityId player)
    {
        EntityId box = guard.Boxes.Where(b => MayUse(player, b)).MinBy(b => Distance(player, b));
        return box.IsNone ? null : See(player, box, open: true);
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
        else if (!RequestRules.IsSensible(request.Kind, request.Item, request.Count)) text = "Nothing moved.";
        else if (!Items.CheckedMovesAvailable) text = "Kiln cannot move items safely on this game version. Nothing moved.";
        else
        {
            line.Busy = true;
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

    private static async Task<string> Move(MoveRequest request, EntityId player, EntityId box, Func<bool> mayGoOn)
    {
        EntityId[] backpack = [player], boxes = [box];
        bool taking = request.Kind == Wish.Withdraw;
        IReadOnlyList<EntityId> from = taking ? boxes : backpack, to = taking ? backpack : boxes;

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
        if (!KilnFeatures.Ready || !MayUse(player, box) || Items.Read(box) is not { Initialized: true } contents) return BoxView.None(box.Value);
        return new BoxView(box.Value, open, contents.UsedSlots, contents.AvailableSlots,
            Stock.Combine(Storage.Read([box])), Stock.Combine(Storage.Read([player])));
    }

    private bool MayUse(EntityId player, EntityId box) =>
        !player.IsNone && RequestRules.MayUse(guard.IsBox(box), Distance(player, box));

    private static double? Distance(EntityId player, EntityId box) =>
        World.Position(player) is { } a && World.Position(box) is { } b ? a.DistanceTo(b) : null;
}
