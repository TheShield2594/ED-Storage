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

    public void OnLook(LookRequest request, NetContext from)
    {
        EntityId box = new(request.Box);
        if (request.Open && InReach(from.Player, box) && WhyNot(from.Player) is { } reason) KilnFeatures.Tell(from.Player, reason);
        from.Reply(See(from.Player, box, request.Open));
    }

    /// <summary>The nearest box this player can reach, opened. For /reliquary open.</summary>
    public BoxView? Nearest(EntityId player)
    {
        EntityId box = NearestBox(player);
        return box.IsNone ? null : See(player, box, open: true);
    }

    private EntityId NearestBox(EntityId player) => guard.Boxes.Where(b => MayUse(player, b)).OrderBy(b => Distance(player, b)).FirstOrDefault();

    /// <summary>For /reliquary addcore, a way without the window: the best core in the backpack goes into the first free socket
    /// of the nearest box.</summary>
    public async Task<string> AddCore(EntityId player)
    {
        EntityId box = NearestBox(player);
        if (box.IsNone || Storage.SpaceOf(box) is not { } space) return "No Ancient Reliquary is close enough.";
        if (ReliquaryGuard.WhyNotFill(box) is { } reason) return reason;
        if (Sockets.FirstFree(space) is not { } socket) return "Every socket is taken.";
        Stack? core = Storage.Read(Side.Backpack(player)).Where(s => KeepingCores.RoomOf(s.Item) > 0).MaxBy(s => KeepingCores.RoomOf(s.Item));
        return core == null ? "There is no Keeping Core in your backpack." : await SetCore(player, box, socket, core.Item, seen: 0);
    }

    /// <summary>The box is protected before the core moves: an empty one could be picked up in the same moment.</summary>
    private async Task<string> SetCore(EntityId player, EntityId box, int socket, uint core, uint seen)
    {
        try
        {
            guard.ExpectItems(box);
            return await Sockets.Set(player, box, socket, core, seen);
        }
        finally { guard.StopExpecting(box); }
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
        else if (!InReach(player, box)) text = "You are too far from the reliquary.";
        else if (WhyNot(player) is { } reason) text = reason;
        else if (!RequestRules.IsSensible(request.Kind, request.Item, request.Count, request.Socket)) text = "Nothing moved.";
        else if (RequestRules.Fills(request.Kind) && ReliquaryGuard.WhyNotFill(box) is { } whyNot) text = whyNot;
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

    private async Task<string> Move(MoveRequest request, EntityId player, EntityId box, Func<bool> mayGoOn)
    {
        if (request.Kind == Wish.TakeCore) return await Sockets.Take(player, box, request.Socket, request.Seen);
        if (request.Kind == Wish.SetCore) return await SetCore(player, box, request.Socket, request.Item, request.Seen);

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

    private bool MayUse(EntityId player, EntityId box) => InReach(player, box) && WhyNot(player) == null;

    private bool InReach(EntityId player, EntityId box) =>
        !player.IsNone && RequestRules.InReach(guard.IsBox(box), Distance(player, box));

    /// <summary>Null when this player may open chests, else why not: the right "canAccessInventories" of the player's group in enshrouded_server.json. The game asks for it at every
    /// chest, but not for our window. If we cannot tell, no: the chest's own screen, where the game
    /// asks itself, and /reliquary empty still get everything out.</summary>
    private static string? WhyNot(EntityId player)
    {
        if (!Capabilities.Is("kiln.players") || Players.Find(player) is not { InGame: true, PermissionsKnown: true } who)
            return "Kiln cannot read your role on this server, so this window is off. Take things out on the chest's own screen.";
        return who.Can(PlayerPermissions.AccessInventories) ? null : "Your role on this server may not open chests.";
    }

    private static double? Distance(EntityId player, EntityId box) =>
        World.Position(player) is { } a && World.Position(box) is { } b ? a.DistanceTo(b) : null;
}
