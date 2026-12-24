using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>Drops the pieces for Keeping Cores where an Ancient creature dies, and opens a core's recipe for everyone in the
/// world once somebody carries its main piece. Server only, tick thread only.</summary>
public sealed class AncientFinds(Logger log)
{
    private const int StepsBetweenLooks = 60;
    private int _stepsToLook;
    private bool _asking, _off;

    public void OnDeath(EntityDeathEvent e)
    {
        if (e.IsPlayer || !KilnFeatures.Ready || Spawn.Inspect(e.Victim)?.TemplateName is not { } creature) return;
        var (shards, silentCores) = CreatureDrops.Roll(creature, Random.Shared.NextDouble);
        Drop(KeepingCores.Shard, shards, e.Position);
        Drop(KeepingCores.SilentCore, silentCores, e.Position);
    }

    private void Drop(string name, int count, WorldPosition at)
    {
        if (count == 0 || !Capabilities.Is("spawn.world")) return;
        ItemId item = KeepingCores.IdOf(name);
        if (item.IsNone) log.Error($"{name} is not in the game's item list, so nothing was dropped.");
        else _ = Spawn.Item(item.Value, count, at with { Y = at.Y + 0.5 });
    }

    /// <summary>Runs every game step, looks about once a second. Looking into backpacks also covers pieces that were handed over.</summary>
    public void Step()
    {
        if (_off || _asking || _stepsToLook-- > 0) return;
        _stepsToLook = StepsBetweenLooks;
        try { Look(); }
        catch (Exception error) // must not reach Kiln: it would switch off the whole mod, with the protection of the boxes
        {
            _off = true;
            log.Error(error, "Finding pieces no longer opens recipes, until the next start. An admin can use /reliquary recipes.");
        }
    }

    private void Look()
    {
        if (!KilnFeatures.Ready || !Capabilities.Is("kiln.knowledge") || !Capabilities.Is("kiln.players")) return;

        foreach (CoreKind kind in KeepingCores.Kinds)
        {
            if (Knowledge.World.Has(kind.KnowledgeName)) continue;
            ItemId piece = KeepingCores.IdOf(kind.FoundBy);
            if (piece.IsNone || !Players.All.Any(p => Items.Read(p.Entity)?.Count(piece) > 0)) continue;
            _ = Open(kind);
            return;
        }
    }

    /// <summary>Opens a recipe for everyone in this world.</summary>
    public async Task Open(CoreKind kind)
    {
        _asking = true;
        try
        {
            KnowledgeResult result = await Knowledge.World.Grant(kind.KnowledgeName);
            if (!result.Ok) { log.Error($"The recipe of the {kind.Title} did not open: {result.Reason}"); return; }
            log.Info($"The recipe of the {kind.Title} is open.");
            foreach (Player player in Players.All) KilnFeatures.Tell(player.Entity, $"The Flame knows this piece. You can now make the {kind.Title} at a Workbench.");
        }
        catch (Exception error) { log.Error(error, $"The recipe of the {kind.Title} did not open."); }
        finally { _asking = false; }
    }
}
