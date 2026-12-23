using AncientReliquary.Rules;
using Kiln;
using Kiln.Testing;
using Assert = Kiln.Testing.Assert;

namespace AncientReliquary.ServerTests;

/// <summary>Milestone 3 on a real server: the code behind deposit and withdraw, with chests standing in for backpacks.</summary>
public sealed partial class ServerTestsMod
{
    private static ItemInfo Wood => Items.Lookup(Logs)!;

    [KilnTest(Order = 10)]
    public async Task Stock1_materials_stack_4_times_higher(TestContext t) // needs materialStackMultiplier 4
    {
        await t.Ticks(120);
        var raised = Items.All.Where(i => i.MaxStack > StackSizes.Normal(i.Id)).ToList();
        t.Log.Info($"raised: {string.Join(", ", raised.GroupBy(i => i.Category).Select(g => $"{g.Count()} {g.Key}"))}; logs {StackSizes.Normal(Wood.Id)} -> {Wood.MaxStack}");
        Assert.Equal(4 * StackSizes.Normal(Wood.Id), Wood.MaxStack);
        Assert.True(raised.All(i => i.Category == ItemCategory.Materials), "only materials");
    }

    [KilnTest(Order = 11, TimeoutSeconds = 120)]
    public async Task Stock2_deposit_merges_and_withdraw_counts_right(TestContext t)
    {
        var (box, bag, _) = await Setup(t);
        foreach (int n in new[] { 100, 50, 30 }) await Give(bag, Wood.Id, n, null, GiveOptions.NoMerge);
        Assert.Equal(3, Items.Read(bag)!.UsedSlots);

        Assert.Equal(new Moved(120, false), await Storage.Move(Side.Backpack(bag), Side.Boxes(box), Plain(Wood), 120, () => true));
        Assert.Equal(1, Storage.SpaceOf(box)!.Used);
        Assert.Equal(60, Items.Read(bag)!.Count(Wood.Id));
        Assert.Equal(1, Items.Read(bag)!.UsedSlots);

        Assert.Equal(new Moved(120, false), await Storage.Move(Side.Boxes(box), Side.Backpack(bag), Plain(Wood), 9999, () => true));
        Assert.Equal((0, 180), (Storage.SpaceOf(box)!.Used, Items.Read(bag)!.Count(Wood.Id)));

        Assert.Equal(new Moved(0, false), await Storage.Move(Side.Backpack(bag), Side.Boxes(box), Plain(Wood), 50, () => false));
        Assert.Equal(180, Items.Read(bag)!.Count(Wood.Id));

        // big stacks: a part (the game splits off 128 at most), then a whole one onto another
        await Give(box, Wood.Id, Wood.MaxStack);
        long half = Wood.MaxStack / 2;
        Assert.Equal(new Moved(half, false), await Storage.Move(Side.Boxes(box), Side.Backpack(bag), Plain(Wood), half, () => true));
        Assert.Equal((half, 180 + half), ((long)Items.Read(box)!.Count(Wood.Id), (long)Items.Read(bag)!.Count(Wood.Id)));
        await Give(box, Wood.Id, Wood.MaxStack);
        long all = Items.Read(box)!.Count(Wood.Id);
        Assert.Equal(new Moved(all, false), await Storage.Move(Side.Boxes(box), Side.Backpack(bag), Plain(Wood), all, () => true));
        Assert.Equal(180 + half + all, (long)Items.Read(bag)!.Count(Wood.Id));
    }

    [KilnTest(Order = 12, TimeoutSeconds = 120)]
    public async Task Stock3_two_at_once_never_double(TestContext t)
    {
        var (box, one, two) = await Setup(t);
        await Give(box, Wood.Id, 500);
        for (int i = 0; i < 12; i++) await Give(box, Wood.Id, 20, null, GiveOptions.NoMerge);

        var a = Storage.Move(Side.Boxes(box), Side.Backpack(one), Plain(Wood), 600, () => true);
        var b = Storage.Move(Side.Boxes(box), Side.Backpack(two), Plain(Wood), 600, () => true);
        long moved = (await a).Count + (await b).Count;
        t.Log.Info($"two took {a.Result.Count} and {b.Result.Count} of 740");
        Assert.Equal(740L, moved);
        Assert.Equal((0, a.Result.Count, b.Result.Count),
            (Storage.SpaceOf(box)!.Used, (long)Items.Read(one)!.Count(Wood.Id), (long)Items.Read(two)!.Count(Wood.Id)));

        // and one putting in while the other takes out
        var c = Storage.Move(Side.Backpack(one), Side.Boxes(box), Plain(Wood), 9999, () => true);
        var d = Storage.Move(Side.Boxes(box), Side.Backpack(two), Plain(Wood), 300, () => true);
        await Task.WhenAll(c, d);
        Assert.Equal(740, new[] { box, one, two }.Sum(x => Items.Read(x)!.Count(Wood.Id)));
    }

    [KilnTest(Order = 13, TimeoutSeconds = 120)]
    public async Task Stock4_gear_moves_one_by_one_and_keeps_its_state(TestContext t)
    {
        var (box, bag, _) = await Setup(t);
        ItemInfo sword = Items.Search("sword").First(i => i.IsGear);
        for (int i = 0; i < 2; i++) await Give(box, sword.Id, 1, new Gear(10 + i, ItemRarity.Epic) { Unlocked = 1 + i, GemSlot = true });
        await t.Ticks(5); // the game sets level and rarity a moment later
        var before = Snapshot(box);

        var entries = Stock.Combine(Storage.Read(Side.Boxes(box)));
        Assert.Equal(2, entries.Count);
        Assert.Equal(new Moved(1, false), await Storage.Move(Side.Boxes(box), Side.Backpack(bag), entries[1], 1, () => true));
        Assert.Equal(before[1] with { Slot = "" }, Snapshot(bag).Single() with { Slot = "" });
        Assert.Equal(before[0], Snapshot(box)[0]);
        Assert.Equal(1, Storage.SpaceOf(box)!.Used);
    }

    [KilnTest(Order = 14, TimeoutSeconds = 120)]
    public async Task Stock5_a_full_backpack_takes_what_fits(TestContext t)
    {
        var (box, bag, _) = await Setup(t);
        int slots = Items.Read(bag)!.FreeSlots(), max = Wood.MaxStack;
        t.Log.Info($"the chest has {slots} free slots");
        for (int i = 0; i < slots - 1; i++) await Give(bag, Wood.Id, max);
        await Give(bag, Wood.Id, max - 40);
        await Give(box, Wood.Id, 100);
        Assert.Equal(new Moved(40, true), await Storage.Move(Side.Boxes(box), Side.Backpack(bag), Plain(Wood), 100, () => true));
        Assert.Equal((60, slots * max), (Items.Read(box)!.Count(Wood.Id), Items.Read(bag)!.Count(Wood.Id)));
        Assert.Equal(new Moved(0, true), await Storage.Move(Side.Boxes(box), Side.Backpack(bag), Plain(Wood), 60, () => true));

        t.Log.Info("ready for the removal test: " + string.Join("; ", StackSizes.Oversized()));
        Assert.True((await Saves.Request()).Success, "the world must save");
    }

    /// <summary>How the game splits a big stack: only reports. Kiln 0.2.0-dev.33.28 moved 128 at a time.</summary>
    [KilnTest(Order = 16, TimeoutSeconds = 120)]
    public async Task Split_how_many_leave_a_stack_at_once(TestContext t)
    {
        var (box, bag, _) = await Setup(t);
        await Give(box, Wood.Id, 1000);
        foreach (int n in new[] { 100, 128, 129, 200, 250, 300, 500 })
        {
            InventorySlot from = Items.Read(box)!.Slots.First(s => !s.IsEmpty);
            var free = await Items.MoveChecked(box, from, bag, n);
            t.Log.Info($"asked {n} of {from.Count}: {free.Status} {free.Done} {free.Message}; the chest holds {string.Join(",", Items.Read(bag)!.Slots.Where(s => !s.IsEmpty).Select(s => s.Count))}");
            foreach (InventorySlot s in Items.Read(bag)!.Slots.Where(s => !s.IsEmpty).ToList()) await Items.MoveChecked(bag, s, box, s.Count);
        }
        t.Log.Info($"box holds {Items.Read(box)!.Count(Wood.Id)}");
    }

    /// <summary>Run after Stock5 with the reliquary mod REMOVED: what does the game do to stacks that are too big? Only reports.</summary>
    [KilnTest(Order = 15, TimeoutSeconds = 120)]
    public async Task Removed_what_happens_to_big_stacks(TestContext t)
    {
        await t.Ticks(120);
        string Counts(EntityId c) => string.Join(",", Items.Read(c)!.Slots.Where(s => !s.IsEmpty).Select(s => s.Count));
        var holders = Items.FindInventories().Where(c => Items.Read(c)!.Count(Wood.Id) > 0).ToList();
        t.Log.Info($"max stack now {Wood.MaxStack}; after the restart: {string.Join("; ", holders.Select(c => $"{Spawn.Inspect(c)?.TemplateName}: {Counts(c)}"))}");
        EntityId bag = holders.MaxBy(c => Items.Read(c)!.UsedSlots);
        EntityId other = Build.PlaceProp(GameChest, Near(World.Position(bag)!.Value, 2), null, 0, InBase);
        await t.Until(() => Items.Read(other) is { Initialized: true }, TimeSpan.FromSeconds(10), "a chest's inventory");
        var moved = await Items.MoveChecked(bag, Items.Read(bag)!.Slots.First(s => !s.IsEmpty), other, 1);
        await t.Ticks(5);
        t.Log.Info($"after moving 1 ({moved.Status}): {Counts(bag)} | {Counts(other)}");
    }

    /// <summary>Taking an empty box away once switched the whole mod off, and with it the protection of every other box.</summary>
    [KilnTest(Order = 9, TimeoutSeconds = 60)]
    public async Task Stock0_removing_a_box_harms_no_other(TestContext t)
    {
        var (box, _, _) = await Setup(t);
        EntityId second = Build.PlaceProp(BoxTemplate, Near(World.Position(box)!.Value, 3), null, 0, InBase);
        await t.Until(() => Items.Read(second) is { Initialized: true }, TimeSpan.FromSeconds(10), "the second box");
        await Give(second, Wood.Id, 5);
        await t.Ticks(400); // several searches with two boxes: sorting them once failed
        Assert.True(IsProtected(second), "with two boxes the filled one must be protected");
        foreach (InventorySlot s in Items.Read(box)!.Slots.Where(s => !s.IsEmpty).ToList()) Assert.True((await Items.Take(box, s.Item, s.Count, s.Slot)).Ok, "emptying");
        await t.Ticks(5);
        Assert.False(IsProtected(box), "an empty box is not protected");
        Assert.True(Build.RemoveProp(box, InBase), "an empty box may go");
        await t.Ticks(30); // the guard has not searched again yet
        Assert.True(IsProtected(second), "the other box must stay protected");
        await t.Ticks(120);
        Assert.True(IsProtected(second), "and still");
    }

    // ---------------------------------------------------------------- helpers

    private static async Task Give(EntityId to, ItemId item, int count, Gear? gear = null, GiveOptions options = GiveOptions.None)
    {
        var given = await Items.Give(to, item, count, gear, options);
        Assert.True(given.Ok && given.Done == count, $"giving {count}: {given.Reason}");
    }

    private static Entry Plain(ItemInfo item) => new(item.Id.Value, 0, 0, 0, 0, item.MaxStack);

    /// <summary>A box with one Radiant core and nothing else, and two empty small chests, in a base.</summary>
    private static async Task<(EntityId Box, EntityId One, EntityId Two)> Setup(TestContext t)
    {
        WorldPosition home = await EnsureBase(t);
        foreach (EntityId old in Items.FindInventories().Where(c => Spawn.Inspect(c)?.TemplateName is BoxTemplate or GameChestTemplate).ToList())
        {
            foreach (InventorySlot s in Items.Read(old)!.Slots.Where(s => !s.IsEmpty).ToList())
                Assert.True((await Items.Take(old, s.Item, s.Count, s.Slot)).Ok, "clearing");
            await t.Ticks(5); // the guard lets go of an empty box
            Build.RemoveProp(old, InBase);
        }
        await t.Ticks(10);
        EntityId[] made = [Build.PlaceProp(BoxTemplate, Near(home, 0), null, 0, InBase), Build.PlaceProp(GameChest, Near(home, 1), null, 0, InBase),
            Build.PlaceProp(GameChest, Near(home, 2), null, 0, InBase)];
        await t.Until(() => made.All(m => Items.Read(m) is { Initialized: true }), TimeSpan.FromSeconds(10), "the inventories");
        await AddCore(made[0], made[1], 0, Radiant);
        return (made[0], made[1], made[2]);
    }
}
