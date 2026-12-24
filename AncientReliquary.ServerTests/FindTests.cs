using AncientReliquary.Rules;
using Kiln;
using Kiln.Testing;
using Assert = Kiln.Testing.Assert;

namespace AncientReliquary.ServerTests;

/// <summary>Milestone 5 on a real server: creatures leave pieces, and recipes open for the world.</summary>
public sealed partial class ServerTestsMod
{
    [KilnTest(Order = 30, TimeoutSeconds = 120)]
    public async Task Drops1_ancient_creatures_leave_pieces(TestContext t)
    {
        await t.Ticks(120);
        var names = Spawn.Templates.Select(x => x.Name).ToList();
        foreach (string start in CreatureDrops.NameStarts)
            Assert.True(names.Any(n => n.StartsWith(start, StringComparison.Ordinal)), $"no creature's name starts with {start}");

        WorldPosition home = await EnsureBase(t);
        Assert.Equal((3, 0), await Kill(t, home, "Enemy_Skeleton_Heavy_Cyclops_Dungeon01"));
        Assert.Equal((3, 1), await Kill(t, home, "Enemy_AncientConstruct_Heavy01"));
        Assert.Equal((0, 0), await Kill(t, home, "Enemy_AncientConstruct_CritterSpider01"));
        int shards = 0;
        for (int i = 0; i < 12; i++)
        {
            int left = (await Kill(t, home, "Enemy_AncientConstruct_Modular01_Grunt")).Shards;
            Assert.True(left is 0 or 1, $"one at most, not {left}"); // luck decides; the odds are in the offline tests
            shards += left;
        }
        t.Log.Info($"12 small constructs left {shards} shards");
    }

    [KilnTest(Order = 31, TimeoutSeconds = 60)]
    public async Task Drops2_recipes_open_for_the_world(TestContext t)
    {
        foreach (CoreKind kind in KeepingCores.Kinds) Assert.False(Knowledge.World.Has(kind.KnowledgeName), $"{kind.Name} must start closed");
        CommandResult result = Commands.Execute(CommandSource.Console, "/reliquary recipes");
        Assert.True(result.Ok, result.Text);
        await t.Until(() => KeepingCores.Kinds.All(k => Knowledge.World.Has(k.KnowledgeName)), TimeSpan.FromSeconds(10), "both recipes");
        Assert.True((await Saves.Request()).Success, "the world must save");
    }

    [KilnTest(Order = 32, TimeoutSeconds = 60)]
    public async Task Reloaded_recipes_stay_open(TestContext t)
    {
        await t.Ticks(120);
        Assert.True(KeepingCores.Kinds.All(k => Knowledge.World.Has(k.KnowledgeName)), "both recipes");
    }

    /// <summary>Kills one creature and counts the pieces that appear.</summary>
    private static async Task<(int Shards, int SilentCores)> Kill(TestContext t, WorldPosition home, string creature)
    {
        int shards = 0, cores = 0;
        using var watch = Events.On<EntitySpawnedEvent>(e =>
        {
            if (e.Kind != SpawnedKind.Item) return;
            if (e.ItemId == KeepingCores.IdOf(KeepingCores.Shard).Value) shards += e.Amount;
            if (e.ItemId == KeepingCores.IdOf(KeepingCores.SilentCore).Value) cores += e.Amount;
        });
        EntityId victim = await Spawn.Entity(creature, home with { X = home.X + 6, Y = home.Y + 1 });
        await t.Ticks(10);
        Combat.SetHealth(victim, 0);
        await t.Ticks(20);
        return (shards, cores);
    }
}
