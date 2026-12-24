using System.Text.Json;
using AncientReliquary.Rules;
using Kiln;
using Kiln.Testing;
using Assert = Kiln.Testing.Assert;

namespace AncientReliquary.ServerTests;

/// <summary>
/// The box on a real server, no player needed. Run "before" on a throwaway world, restart the server, run "after".
/// See docs/testing-linux.md.
/// </summary>
public sealed partial class ServerTestsMod : Mod
{
    private const string BoxTemplate = "ancient-reliquary.reliquary.prop";
    private const string GameChest = "Prop_Storage_24_T1_Box", GameChestTemplate = "Prop_Decoration_T1_Storage_24"; // placed by one name, found by the other
    private const string Logs = "Material_T1_Wood_Logs";
    private static readonly BuildOptions InBase = new() { Flags = BuildFlags.InBases };

    /// <summary>Everything we can read about a slot. Two equal lists mean nothing was lost, moved or changed.</summary>
    private sealed record SlotCopy(string Slot, uint Item, int Count, int Level, string Rarity, ushort State, bool Broken);

    private string SnapshotFile => Path.Combine(Context.DataDirectory, "box.json");

    // ---------------------------------------------------------------- before the restart

    [KilnTest(Order = 1, TimeoutSeconds = 120)]
    public async Task Before1_empty_box_has_120_slots_and_feeds_crafting(TestContext t)
    {
        Assert.True(FindBox().IsNone, "this world already has a box; use a new throwaway world");
        WorldPosition home = await EnsureBase(t);
        EntityId box = Build.PlaceProp(BoxTemplate, Near(home, 0), null, 0, InBase);
        await t.Until(() => Items.Read(box) is { Initialized: true }, TimeSpan.FromSeconds(10), "the box's inventory");

        Assert.Equal(120, Items.Read(box)!.AvailableSlots);
        Assert.Equal(120, Items.Read(box)!.Slots.Count);
        await t.Ticks(120);
        Assert.False(IsProtected(box), "an empty box must not be protected");
        Assert.True(Bases.Storage(Bases.Of(box)!.Id).Contains(box), "stations of the base must craft from it");
    }

    [KilnTest(Order = 2, TimeoutSeconds = 120)]
    public async Task Before2_120_stacks_fit_and_the_box_is_protected(TestContext t)
    {
        EntityId box = FindBox();
        ItemInfo sword = Items.Search("sword").First(i => i.IsGear);
        // The same swords go in one of the game's own chests, to compare after the restart.
        EntityId gameChest = Build.PlaceProp(GameChest, Near(World.Position(box)!.Value, 0), null, 0, InBase);
        await t.Until(() => Items.Read(gameChest) is { Initialized: true }, TimeSpan.FromSeconds(10), "a chest's inventory");
        foreach (EntityId owner in new[] { box, gameChest })
        {
            for (int i = 0; i < 3; i++)
            {
                var made = await Items.Give(owner, sword.Id, 1, new Gear(10 + i, ItemRarity.Epic) { Unlocked = 1 + i, GemSlot = true });
                Assert.True(made.Ok, made.Reason ?? "sword");
            }
        }
        await t.Ticks(3);
        Assert.True(IsProtected(box), "the box must be protected as soon as it holds something");
        Assert.True(IsProtected(Build.Bases.Single().Altar), "the only altar around a filled box must be protected");

        ItemInfo logs = Items.Lookup(Logs)!;
        ItemInfo stone = Items.Lookup("Material_T1_Stone_Raw") ?? Items.Search("stone").First(i => !i.IsGear && i.MaxStack > 100);
        for (int i = 0; i < 10; i++) Assert.Equal(1000, (await Items.Give(box, logs.Id, 1000)).Done); // 4 times the normal size
        while (Items.Read(box)!.UsedSlots < 120)
        {
            var given = await Items.Give(box, stone.Id, 7, null, GiveOptions.NoMerge);
            Assert.True(given.Done > 0, $"no more room at {Items.Read(box)!.UsedSlots} slots: {given.Reason}");
        }
        Assert.Equal(120, Items.Read(box)!.UsedSlots);

        Directory.CreateDirectory(Context.DataDirectory);
        File.WriteAllText(SnapshotFile, JsonSerializer.Serialize(Snapshot(box)));
        Assert.Equal(string.Join("; ", Snapshot(gameChest)), string.Join("; ", Snapshot(box).Take(3)));
        t.Log.Info($"box {box}: 120 stacks, sword {sword.Name}");
        Assert.True((await Saves.Request()).Success, "the world must save");
    }

    // ---------------------------------------------------------------- after the restart

    [KilnTest(Order = 3, TimeoutSeconds = 60)]
    public async Task After1_every_stack_is_unchanged_and_protected_again(TestContext t)
    {
        await t.Ticks(120);
        EntityId box = FindBox();
        Assert.False(box.IsNone, "the box must come back");
        var before = JsonSerializer.Deserialize<List<SlotCopy>>(File.ReadAllText(SnapshotFile))!;
        var now = Snapshot(box);
        Assert.Equal(120, now.Count);

        // A restart clears the game's "IsNew" marker on gear, in its own chests too. So the swords' state is compared with
        // the ones in a game chest, and everything else with the time before the restart.
        EntityId gameChest = Items.FindInventories().First(c => c != box && Items.Read(c)?.UsedSlots == 3);
        Assert.Equal(string.Join("; ", Snapshot(gameChest)), string.Join("; ", now.Take(3)));
        t.Log.Info($"sword state before {before[0].State:x}, now {now[0].State:x}, in a game chest {Snapshot(gameChest)[0].State:x}");
        Assert.True(before.Select(s => s with { State = 0 }).SequenceEqual(now.Select(s => s with { State = 0 })), "stacks changed");
        Assert.True(IsProtected(box), "the box must be protected again");
        Assert.True(IsProtected(Build.Bases.Single().Altar), "the altar must be protected again");
    }

    [KilnTest(Order = 4, TimeoutSeconds = 300)]
    public async Task After2_empty_command_loses_nothing(TestContext t)
    {
        EntityId box = FindBox();
        foreach (EntityId old in Items.FindInventories().Where(c => c != box && Items.Read(c)?.UsedSlots == 3).ToList()) Build.RemoveProp(old, InBase);
        WorldPosition home = World.Position(box)!.Value;
        var before = Contents([box]);

        await RunEmpty(t, box);
        Assert.True(before.SequenceEqual(Contents([box])), "with no chest nothing may move");

        List<EntityId> chests = [];
        async Task AddChest(string template)
        {
            chests.Add(Build.PlaceProp(template, Near(home, chests.Count + 1), null, 0, InBase));
            await t.Until(() => Items.Read(chests[^1]) is { Initialized: true }, TimeSpan.FromSeconds(10), "a chest's inventory");
        }

        await AddChest(GameChest);
        await RunEmpty(t, box);
        t.Log.Info($"one small chest: {Items.Read(box)!.UsedSlots} stacks still in the box");
        Assert.True(Items.Read(box)!.UsedSlots > 0, "one small chest is not enough");
        Assert.True(before.SequenceEqual(Contents([box, .. chests])), "nothing may be lost or duplicated");
        Assert.True(IsProtected(box), "still protected");

        for (int i = 0; i < 6; i++) await AddChest(GameChest); // 10 big stacks come out as 40 normal ones
        await RunEmpty(t, box);
        Assert.Equal(0, Items.Read(box)!.UsedSlots);
        Assert.True(before.SequenceEqual(Contents(chests)), "nothing may be lost or duplicated");
        Assert.True(chests.SelectMany(c => Items.Read(c)!.Slots).All(s => s.IsEmpty || s.Count <= StackSizes.Normal(s.Item)), "only normal stack sizes");
        await t.Ticks(5);
        Assert.False(IsProtected(box), "an empty box may be picked up");
        Assert.False(IsProtected(Build.Bases.Single().Altar), "and so may the altar");
    }

    // ---------------------------------------------------------------- what if the Flame Altar goes? Run on a filled box.
    // Players cannot do this, a mod or an admin tool can. Known result: after the next restart the box is GONE.

    [KilnTest(Order = 5, TimeoutSeconds = 60)]
    public async Task Altar1_remove_it_with_a_full_box(TestContext t)
    {
        await t.Ticks(60);
        EntityId box = FindBox();
        foreach (var home in Build.Bases.ToList()) Assert.True(Build.RemoveProp(home.Altar, InBase), "the altar must go");
        await t.Ticks(300);
        t.Log.Info($"5 s without an altar: box exists {World.Exists(box)}, stacks {(World.Exists(box) ? Items.Read(box)?.UsedSlots : 0)}, bases {Build.Bases.Count}");
        Assert.True((await Saves.Request()).Success, "the world must save");
    }

    [KilnTest(Order = 6)]
    public async Task Altar2_restarted(TestContext t)
    {
        await t.Ticks(120);
        EntityId box = FindBox();
        t.Log.Info($"after a restart without an altar: box exists {!box.IsNone}, stacks {(box.IsNone ? 0 : Items.Read(box)?.UsedSlots)}");
    }

    // ---------------------------------------------------------------- helpers

    private static EntityId FindBox() =>
        Spawn.Lookup(BoxTemplate) is { } template ? Spawn.Find(template.Id).FirstOrDefault() : EntityId.None;

    /// <summary>May players not take this away?</summary>
    private static bool IsProtected(EntityId box) =>
        Gameplay.ProtectedObjects.Any(p => p.Object.Entity == box && p.Active && (p.Object.Deny & GameplayActions.Break) != 0);

    /// <summary>The slots players cannot touch on the game's own chest screen.</summary>
    private static List<int> LockedSlots(EntityId box) =>
        [.. Gameplay.ProtectedObjects.Single(p => p.Object.Entity == box && p.Active && (p.Object.Deny & GameplayActions.Transfer) != 0).Object.Slots!];

    private static List<SlotCopy> Snapshot(EntityId owner) =>
        [.. Items.Read(owner)!.Slots.Select((s, i) => (s, i)).Where(x => !x.s.IsEmpty).Select(x =>
            new SlotCopy($"{x.i}", x.s.Item.Value, x.s.Count, x.s.Level, $"{x.s.Rarity}", x.s.ItemState, x.s.IsBroken))];

    /// <summary>What several containers hold together, wherever it lies and however it is split.</summary>
    private static List<string> Contents(IEnumerable<EntityId> owners) =>
        [.. owners.SelectMany(Snapshot)
            .GroupBy(s => s with { Slot = "", Count = 0 })
            .Select(g => $"{g.Key} x{g.Sum(s => s.Count)}").Order()];

    /// <summary>Runs the command and waits until the box has stopped changing for 2 seconds.</summary>
    private static async Task RunEmpty(TestContext t, EntityId box)
    {
        CommandResult result = Commands.Execute(CommandSource.Console, "/reliquary empty");
        Assert.True(result.Ok, result.Text);
        for (int quiet = 0, used = -1; quiet < 120; quiet++)
        {
            int now = Items.Read(box)!.UsedSlots;
            if (now != used) (quiet, used) = (0, now);
            await t.Ticks(1);
        }
    }

    private static WorldPosition Near(WorldPosition at, int index) => new(at.X + 2.5 + 2.5 * (index % 4), at.Y, at.Z + 2.5 * (index / 4));

    /// <summary>A new world has no base, and the game keeps placed things only inside one.</summary>
    private static async Task<WorldPosition> EnsureBase(TestContext t)
    {
        if (Build.Bases.FirstOrDefault(b => !b.Abandoned) is { } home) return World.Position(home.Altar)!.Value;
        const double x = 3800, z = 1434;
        var column = Build.BoxBetween(new WorldPosition(x, 700, z), new WorldPosition(x, 1100, z));
        await Build.Load(column, TimeSpan.FromSeconds(60));
        var cells = await Build.ReadAsync(column);
        double ground = Enumerable.Range(0, column.SizeY).Reverse()
            .Where(y => cells[column.Index(0, y, 0)] is { Fill: > 0, Material: > 0 and < 128 })
            .Select(y => Build.CornerOf(new CellPos(column.X, column.Y + y, column.Z)).Y + 0.55).First();
        var altars = Spawn.Templates.Where(a => a.Name.Contains("Altar", StringComparison.OrdinalIgnoreCase)).Select(a => a.Name).Order().ToList();
        t.Log.Info($"altar templates: {string.Join(", ", altars)}");
        foreach (string name in altars)
        {
            var spot = new WorldPosition(x, ground, z);
            EntityId altar = Build.PlaceProp(name, spot, null, 0, new BuildOptions { Flags = BuildFlags.AllowAltars | BuildFlags.InBases });
            for (int i = 0; i < 240 && !Build.Bases.Any(b => b.Altar == altar); i++) await t.Ticks(1);
            if (Build.Bases.Any(b => b.Altar == altar)) return spot;
            Build.RemoveProp(altar, InBase);
        }
        throw new InvalidOperationException("no Flame Altar made a base");
    }
}
