using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>
/// Knows every placed box and stops players from losing one that holds items: it cannot be picked up, and neither can the
/// only Flame Altar around it (the game keeps nothing outside a base after a restart). On the game's own chest screen it also
/// locks the sockets, and the empty slots of a full box. Server only, tick thread only.
/// </summary>
public sealed class ReliquaryGuard(Logger log)
{
    private readonly Dictionary<EntityId, ObjectProtectionHandle> _protected = [];
    private List<EntityId> _boxes = [];
    private readonly List<EntityId> _expecting = [];
    private const int StepsToWait = 600; // some features start a few steps after the world
    private int _steps;
    private bool _reported;

    public IReadOnlyList<EntityId> Boxes => _boxes;

    public bool IsBox(EntityId entity) => _boxes.Contains(entity);

    /// <summary>Is this one of our boxes, or the altar that keeps a filled one safe?</summary>
    public bool IsProtected(EntityId entity) => _protected.ContainsKey(entity);

    /// <summary>Set when players are stopped from abandoning a base with a filled box. Without that nothing goes into a box.</summary>
    public bool KeepsBases { get; set; }

    /// <summary>Set when we see every move on the game's own chest screen. Without that nothing goes into a box, and that
    /// screen is locked: things come out through our window or /reliquary empty.</summary>
    public bool SeesMoves { get; set; }

    private bool ProtectsFully => KilnFeatures.MayStore && KeepsBases && SeesMoves;

    /// <summary>Null when things may go into this box, else what to tell the player. Taking out always works.</summary>
    public string? WhyNotFill(EntityId box) =>
        !ProtectsFully ? "Storing is off: this game version cannot protect the reliquary fully. You can still take things out."
        : AltarsAround(box).Count == 0 ? "No Flame Altar covers this reliquary, so it would vanish with the next restart. Place one before you store anything."
        : null;

    /// <summary>Protects a box that is still empty, now, because something is about to go in. Call <see cref="StopExpecting"/> after.</summary>
    public void ExpectItems(EntityId box)
    {
        _expecting.Add(box);
        Step();
    }

    public void StopExpecting(EntityId box) => _expecting.Remove(box);

    /// <summary>Runs before every game step, so an item put in during one step protects the box in the next.</summary>
    public void Step()
    {
        if (KilnFeatures.Ready) ProtectBoxes();
        if (!_reported) Report(); // after protecting: if that fails, nobody is told that boxes are safe
    }

    private void ProtectBoxes()
    {
        FindBoxes(); // takes 0.03 ms. The game does not reliably announce new boxes.

        Dictionary<EntityId, ProtectedObject> wanted = [];
        foreach (EntityId box in _boxes)
        {
            BoxSpace? space = Look(box);
            // If in doubt, yes: a box we cannot read stays protected.
            bool mayHoldItems = space is null || _expecting.Contains(box) || space.Used > 0 || space.Cores.Any(c => c != 0);
            wanted[box] = new ProtectedObject
            {
                Entity = box,
                Name = "Ancient Reliquary",
                Deny = GameplayActions.Transfer | (mayHoldItems ? GameplayActions.Break : GameplayActions.None),
                Slots = !SeesMoves ? null // all of them
                    : space?.Locked(WhyNotFill(box) == null) ?? [.. Enumerable.Range(BoxSpace.FirstSocket, BoxSpace.Sockets)],
                AllowAdmins = false,
            };
            if (mayHoldItems && AltarsAround(box) is [var altar]) // with several, either may go
                wanted[altar] = new ProtectedObject { Entity = altar, Name = "Ancient Reliquary", Deny = GameplayActions.Break, AllowAdmins = false };
        }
        Protect(wanted);
    }

    /// <summary>Says once whether boxes are safe to fill. The install guide tells people to wait for this line.</summary>
    private void Report()
    {
        bool defined = KilnFeatures.Ready && Spawn.Lookup(ReliquaryBlock.Template) != null
            && KeepingCores.Kinds.All(kind => !KeepingCores.IdOf(kind).IsNone);
        if (defined && ProtectsFully) log.Info("Ancient Reliquary: ready. Boxes are protected and may be filled.");
        else if (++_steps < StepsToWait) return;
        else if (!KilnFeatures.Ready)
            log.Error($"Boxes are NOT protected. Off on this game version: {KilnFeatures.Missing}. Put nothing in, take out what is in there, and leave all Flame Altars alone. Update Kiln.");
        else if (!defined) log.Error("EMERGENCY: the reliquary or its cores do not exist on this game version. Stop the server now and restore a backup.");
        else log.Error($"Boxes are NOT fully protected, so nothing more goes into them. Off on this game version: {(KilnFeatures.MayStore ? "see the errors above" : KilnFeatures.Missing)}. Nobody may remove a Flame Altar near a filled box. Update Kiln.");
        _reported = true;
    }

    /// <summary>Forget everything: the world is closing.</summary>
    public void Clear()
    {
        Protect([]);
        _boxes = [];
    }

    private void FindBoxes()
    {
        if (Spawn.Lookup(ReliquaryBlock.Template) is not { } template) return;
        List<EntityId> found = [.. Spawn.Find(template.Id).OrderBy(e => e.Value)];

        foreach (EntityId gone in _boxes.Except(found)) log.Info($"Reliquary {gone} is gone.");
        foreach (EntityId added in found.Except(_boxes)) log.Info($"Reliquary {added} found, id {IdOf(added)}.");
        _boxes = found;
    }

    private static BoxSpace? Look(EntityId box)
    {
        try { return Storage.SpaceOf(box); }
        catch (NotSupportedException) { return null; } // Kiln cannot read items in the first steps after a start
    }

    /// <summary>The altars whose bases keep this box.</summary>
    private static List<EntityId> AltarsAround(EntityId box) =>
        !Capabilities.Is("kiln.build") || World.Position(box) is not { } position ? []
        : [.. Build.Bases.Where(b => !b.Abandoned && b.Contains(position)).Select(b => b.Altar)];

    private void Protect(Dictionary<EntityId, ProtectedObject> wanted)
    {
        foreach (var (entity, protection) in _protected.ToList())
        {
            if (wanted.ContainsKey(entity) && protection.Active) continue;
            protection.Dispose();
            _protected.Remove(entity);
        }
        if (!KilnFeatures.Ready) return;
        foreach (var (entity, how) in wanted)
        {
            if (!_protected.TryGetValue(entity, out var protection)) _protected[entity] = Gameplay.ProtectObject(how);
            else if (!IsSame(protection.Object, how)) protection.Update(how);
        }
    }

    private static bool IsSame(ProtectedObject a, ProtectedObject b) => a.Deny == b.Deny && (a.Slots ?? []).SequenceEqual(b.Slots ?? []);

    public static string IdOf(EntityId box) =>
        World.Position(box) is { } p ? BoxRules.IdAt(p.X, p.Y, p.Z) : "unknown";
}
