using AncientReliquary.Net;
using Kiln;

namespace AncientReliquary;

/// <summary>What runs while a world is open: guards the boxes, listens to players, offers the admin commands.</summary>
public sealed class ReliquaryServer : IDisposable
{
    private const string AltarMessage =
        "This Flame Altar keeps a filled Ancient Reliquary. Without it, the box and its items would vanish. Empty the box first.";

    private readonly ModContext _context;
    private readonly ReliquaryGuard _guard;
    private readonly AncientFinds _finds;
    private readonly ReliquaryRequests _requests;
    private readonly List<IDisposable> _registered = [];
    private const long TellAgainMs = 15000;
    private readonly Dictionary<EntityId, long> _toldAt = [];
    private bool _dataChecked;

    public ReliquaryServer(ModContext context, Func<NetChannel?> channel)
    {
        _context = context;
        _guard = new ReliquaryGuard(context.Log);
        _finds = new AncientFinds(context.Log);
        _requests = new ReliquaryRequests(_guard, context.Log);
        context.Tick.Pre += OnStep;

        // Each may be switched off by a game patch. Then we say so and go on without it.
        Try("the message about a full box", () => [Events.On<BuildEvent>(OnBuild)]);
        _guard.SeesMoves = Try("watching the chest's own screen", () => [Events.On<ContainerTransferEvent>(OnTransfer, receiveCanceled: true)]);
        Try("blocking the chest upgrade", () => [Events.On<ContainerActionEvent>(OnContainerAction)]);
        _guard.KeepsBases = Try("blocking a base from being abandoned", () => [Events.On<AltarActionEvent>(OnAltarAction)]);
        Try("drops from Ancient creatures", () => [Events.On<EntityDeathEvent>(_finds.OnDeath)]);
        Try("the /reliquary commands", () => Commands.RegisterAll(new ReliquaryCommands(_guard,
            player => _requests.Nearest(player) is { } view && channel()?.SendTo(player, view) == true, _requests.AddCore, _finds, context.Log)));
        Try("forgetting players who left", () => [Events.On<NetPeerLeftEvent>(e => _requests.Forget(e.Peer))]);
    }

    public void OnLook(LookRequest request, NetContext from) => _requests.OnLook(request, from);

    public void OnMove(MoveRequest request, NetContext from) => _requests.OnMove(request, from);

    public void Dispose()
    {
        _context.Tick.Pre -= OnStep;
        foreach (IDisposable registration in _registered) registration.Dispose();
        _guard.Clear();
    }

    private bool Try(string what, Func<IEnumerable<IDisposable>> register)
    {
        try
        {
            _registered.AddRange(register());
            return true;
        }
        catch (KilnUnavailableException error)
        {
            _context.Log.Error($"Off on this game version: {what}. {error.Message}");
            return false;
        }
    }

    private void OnStep(in TickInfo tick)
    {
        _guard.Step();
        _finds.Step();
        if (!_dataChecked && Capabilities.Is("kiln.saves") && Saves.WorldDataReady)
        {
            _dataChecked = true;
            _ = SavedData.CheckVersion(_context.Log);
        }
    }

    private void OnBuild(BuildEvent e)
    {
        if (e.Outcome != BuildOutcome.DeniedByObject || !_guard.IsProtected(e.Target)) return;
        KilnFeatures.Tell(e.Player, _guard.IsBox(e.Target)
            ? "The Ancient Reliquary still holds items or cores. Empty it before you pick it up."
            : AltarMessage);
    }

    /// <summary>Moves on the game's own chest screen. The guard locks slots, but a stack that lies in an open slot could still
    /// be topped up when nothing may go in, so that is refused here. Says why, but not for every click.</summary>
    private void OnTransfer(ContainerTransferEvent e)
    {
        if (!_guard.IsBox(e.From) && !_guard.IsBox(e.To)) return;
        string? whyNot = _guard.IsBox(e.From) ? null : _guard.WhyNotFill(e.To);
        if (whyNot != null) e.Canceled = true;
        else if (e.DeniedByObject == 0) return;
        long now = Environment.TickCount64;
        if (now - _toldAt.GetValueOrDefault(e.Player, -TellAgainMs) < TellAgainMs) return;
        _toldAt[e.Player] = now;
        KilnFeatures.Tell(e.Player, whyNot ?? "Use the reliquary's own window to store items and change its cores. Beside the chest: Open, or type /reliquary open.");
    }

    private void OnAltarAction(AltarActionEvent e)
    {
        if (e.Action != AltarAction.Abandon || !_guard.IsProtected(e.Altar)) return;
        e.Canceled = true;
        KilnFeatures.Tell(e.Player, AltarMessage);
    }

    /// <summary>The game's chest upgrade would swap our box for a normal chest.</summary>
    private void OnContainerAction(ContainerActionEvent e)
    {
        if (e.Action != ContainerActionKind.Upgrade || !_guard.IsBox(e.Container)) return;
        e.Canceled = true;
        KilnFeatures.Tell(e.Player, "The Ancient Reliquary cannot be upgraded.");
    }
}
