using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>
/// Knows every placed box and stops players from losing one that holds items: it cannot be picked up, and neither can the
/// only Flame Altar around it (the game keeps nothing outside a base after a restart). Server only, tick thread only.
/// </summary>
public sealed class ReliquaryGuard(Logger log)
{
    private const int StepsBetweenSearches = 60; // about a second

    private readonly Dictionary<EntityId, ObjectProtectionHandle> _protected = [];
    private List<EntityId> _boxes = [];
    private int _stepsToSearch;
    private int _stepsNotReady;

    public IReadOnlyList<EntityId> Boxes => _boxes;

    public bool IsBox(EntityId entity) => _boxes.Contains(entity);

    /// <summary>Is this a filled box, or the altar that keeps one safe?</summary>
    public bool IsProtected(EntityId entity) => _protected.ContainsKey(entity);

    /// <summary>Look for new and removed boxes at the next step.</summary>
    public void SearchSoon() => _stepsToSearch = 0;

    /// <summary>Runs before every game step, so an item put in during one step protects the box in the next.</summary>
    public void Step()
    {
        if (!KilnFeatures.Ready)
        {
            // Some features start a few steps after the world. Complain only if they stay off.
            if (++_stepsNotReady == 600)
                log.Error($"Boxes are NOT protected. Off on this game version: {KilnFeatures.Missing}. Do not use the Reliquary; update Kiln.");
            return;
        }
        if (_stepsToSearch-- <= 0)
        {
            _stepsToSearch = StepsBetweenSearches;
            FindBoxes();
        }

        HashSet<EntityId> wanted = [];
        foreach (EntityId box in _boxes.Where(b => World.Exists(b) && MayHoldItems(b))) // one may be gone since the last search
        {
            wanted.Add(box);
            if (OnlyAltarAround(box) is { } altar) wanted.Add(altar);
        }
        Protect(wanted);
    }

    /// <summary>Forget everything: the world is closing.</summary>
    public void Clear()
    {
        Protect([]);
        _boxes = [];
        _stepsToSearch = 0;
    }

    private void FindBoxes()
    {
        if (Spawn.Lookup(ReliquaryBlock.Template) is not { } template) return;
        List<EntityId> found = [.. Spawn.Find(template.Id).OrderBy(e => e.Value)];

        foreach (EntityId gone in _boxes.Except(found)) log.Info($"Reliquary {gone} is gone.");
        foreach (EntityId added in found.Except(_boxes)) log.Info($"Reliquary {added} found, id {IdOf(added)}.");
        _boxes = found;
    }

    /// <summary>If in doubt, yes: a box we cannot read stays protected.</summary>
    private static bool MayHoldItems(EntityId box)
    {
        try { return Items.Read(box) is not { Initialized: true, UsedSlots: 0 }; }
        catch (NotSupportedException) { return true; } // Kiln cannot read items in the first steps after a start
    }

    /// <summary>The altar whose base keeps this box, or null when none or several do.</summary>
    private static EntityId? OnlyAltarAround(EntityId box)
    {
        if (!Capabilities.Is("kiln.build") || World.Position(box) is not { } position) return null;
        var bases = Build.Bases.Where(b => !b.Abandoned && b.Contains(position)).ToList();
        return bases.Count == 1 ? bases[0].Altar : null;
    }

    private void Protect(HashSet<EntityId> wanted)
    {
        foreach (var (entity, protection) in _protected.ToList())
        {
            if (wanted.Contains(entity) && protection.Active) continue;
            protection.Dispose();
            _protected.Remove(entity);
        }
        if (!KilnFeatures.Ready) return;
        foreach (EntityId entity in wanted.Where(e => !_protected.ContainsKey(e)))
        {
            _protected[entity] = Gameplay.ProtectObject(new ProtectedObject
            {
                Entity = entity,
                Name = "Ancient Reliquary",
                Deny = GameplayActions.Break,
                AllowAdmins = false,
            });
        }
    }

    public static string IdOf(EntityId box) =>
        World.Position(box) is { } p ? BoxRules.IdAt(p.X, p.Y, p.Z) : "unknown";
}
