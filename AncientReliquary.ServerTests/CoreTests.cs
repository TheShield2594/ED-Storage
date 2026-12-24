using System.Text.Json;
using AncientReliquary.Rules;
using Kiln;
using Kiln.Testing;
using Assert = Kiln.Testing.Assert;

namespace AncientReliquary.ServerTests;

/// <summary>Milestone 4 on a real server: Keeping Cores and the room they make. A chest stands in for the backpack.</summary>
public sealed partial class ServerTestsMod
{
    private static CoreKind Kindled => KeepingCores.Kinds[0];
    private static CoreKind Radiant => KeepingCores.Kinds[1];

    private static uint Id(CoreKind kind) => KeepingCores.IdOf(kind).Value;

    private string CoreFile => Path.Combine(Context.DataDirectory, "cores.json");

    [KilnTest(Order = 20)]
    public async Task Core1_items_and_recipes_exist(TestContext t)
    {
        await t.Ticks(120);
        var recipes = Gameplay.WorkshopRecipes(Convert.ToUInt32(StationKind.Workbench.Workshop, 16)).Select(id => Gameplay.Recipe(id)!).ToList();
        foreach (CoreKind kind in KeepingCores.Kinds)
        {
            ItemInfo item = Items.Get(KeepingCores.IdOf(kind)) ?? throw new InvalidOperationException($"{kind.Name} is not in the game");
            t.Log.Info($"{item.Name}: {item.DisplayName}, stack {item.MaxStack}, room {KeepingCores.RoomOf(item.Id.Value)}");
            Assert.Equal(1, item.MaxStack);
            Assert.Equal(kind.Room, KeepingCores.RoomOf(item.Id.Value));
            Assert.True(recipes.Any(r => r.Outputs.Any(o => o.ItemId == item.Id.Value)), $"a recipe for {kind.Name}");
            t.Log.Info($"recipe of {kind.Name}: {string.Join(", ", recipes.First(r => r.Outputs.Any(o => o.ItemId == item.Id.Value)).Inputs.Select(i => $"{i.Count} {Items.Get(new ItemId(i.ItemId))?.DisplayName}"))}");
        }
    }

    [KilnTest(Order = 21, TimeoutSeconds = 120)]
    public async Task Core2_capacity_follows_the_cores(TestContext t)
    {
        var (box, bag, _) = await Setup(t);
        await t.Ticks(3);
        Assert.True(IsProtected(box), "a new box is noticed at once");
        Assert.Equal("Took out the core.", await Sockets.Take(bag, box, 0, Id(Radiant)));
        Assert.Equal(0, Storage.SpaceOf(box)!.Capacity);
        await t.Ticks(3);
        Assert.False(IsProtected(box), "an empty box may be picked up");
        Assert.Equal(BoxRules.MaxSlots, LockedSlots(box).Count);

        // Before the first core moves in, the empty box is protected at once, not a step later.
        var guard = new ReliquaryGuard(t.Log);
        guard.ExpectItems(box);
        Assert.True(IsProtected(box), "protected before the core moves");
        guard.StopExpecting(box);
        guard.Step();
        Assert.False(IsProtected(box), "and free again when nothing came");

        // The game drops whatever stands outside a base, so nothing may go into a box there.
        Assert.True(guard.WhyNotFill(box)?.StartsWith("Storing is off") == true, "nothing goes in while a base could be abandoned");
        guard.KeepsBases = true;
        Assert.True(guard.WhyNotFill(box)?.StartsWith("Storing is off") == true, "nor while moves on the chest's own screen go unseen");
        guard.Step();
        Assert.True(Gameplay.ProtectedObjects.Any(p => p.Object.Entity == box && p.Active && p.Object.Slots == null), "that screen is locked then");
        guard.SeesMoves = true;
        guard.Step();
        Assert.False(Gameplay.ProtectedObjects.Any(p => p.Object.Entity == box && p.Active && p.Object.Slots == null), "and open again");
        Assert.True(guard.WhyNotFill(box) == null, "a box in a base may be filled");
        PlayerBase home = Build.Bases.First(b => b.Contains(World.Position(box)!.Value));
        var outside = new WorldPosition(home.Center.X + home.Half.X + 10, World.Position(box)!.Value.Y, home.Center.Z);
        EntityId lost = Build.PlaceProp(BoxTemplate, outside, null, 0, InBase);
        await t.Until(() => Items.Read(lost) is { Initialized: true }, TimeSpan.FromSeconds(10), "the box outside");
        Assert.True(guard.WhyNotFill(lost)?.StartsWith("No Flame Altar covers") == true, "a box outside may not");
        Build.RemoveProp(lost, InBase);
        guard.Clear();
        await t.Ticks(3);

        await Give(bag, Wood.Id, 15, null, GiveOptions.NoMerge);
        Assert.Equal(new Moved(0, true), await Storage.Move(Side.Backpack(bag), Side.Boxes(box), Plain(Wood), 15, () => true));

        await AddCore(box, bag, 3, Kindled);
        Assert.Equal(Kindled.Room, Storage.SpaceOf(box)!.Capacity);
        await t.Ticks(3);
        Assert.True(IsProtected(box), "a core is worth protecting too");
        Assert.True(LockedSlots(box).SequenceEqual(Enumerable.Range(BoxSpace.FirstSocket, BoxSpace.Sockets)), "only the sockets are locked");

        // Fill it one stack too many. Different items, so that nothing merges.
        var kinds = Items.All.Where(i => i.Category == ItemCategory.Materials && i.MaxStack > 1 && i.Id != Wood.Id).Take(Kindled.Room + 1).ToList();
        foreach (ItemInfo kind in kinds.Take(Kindled.Room - 1)) await Give(bag, kind.Id, 2);
        long stored = 0;
        foreach (ItemInfo kind in kinds.Take(Kindled.Room - 1).Append(Wood))
            stored += (await Storage.Move(Side.Backpack(bag), Side.Boxes(box), Plain(kind), 10, () => true)).Count;
        Assert.Equal(2 * (Kindled.Room - 1) + 10, stored);
        Assert.Equal((Kindled.Room, false), (Storage.SpaceOf(box)!.Used, Storage.SpaceOf(box)!.HasRoom));

        await Give(bag, kinds[^1].Id, 2);
        Assert.Equal(new Moved(0, true), await Storage.Move(Side.Backpack(bag), Side.Boxes(box), Plain(kinds[^1]), 2, () => true));
        Assert.Equal(new Moved(5, false), await Storage.Move(Side.Backpack(bag), Side.Boxes(box), Plain(Wood), 9, () => true)); // tops up a stack
        await t.Ticks(3);
        Assert.Equal(BoxRules.MaxSlots - Kindled.Room, LockedSlots(box).Count);
    }

    /// <summary>Goes on with the full box of the test before.</summary>
    [KilnTest(Order = 22, TimeoutSeconds = 120)]
    public async Task Core3_a_core_in_use_stays_but_can_be_swapped(TestContext t)
    {
        EntityId box = FindBox();
        EntityId bag = Items.FindInventories().First(c => Spawn.Inspect(c)?.TemplateName == GameChestTemplate && Items.Read(c)!.UsedSlots > 0);
        var before = Contents([box, bag]);

        string refused = await Sockets.Take(bag, box, 3, Id(Kindled));
        Assert.Equal($"This core is keeping your items. Take out {Kindled.Room} stacks first.", refused);
        Assert.Equal(Kindled.Room, Storage.SpaceOf(box)!.Capacity);

        Assert.True(Items.Read(bag)!.Count(KeepingCores.IdOf(Radiant)) == 1, "the core from the setup is in the chest");
        // What the player saw is no longer true: nothing happens.
        Assert.Equal("Someone else changed that socket. Look again.", await Sockets.Set(bag, box, 3, Id(Radiant), seen: 0));
        Assert.Equal("Someone else changed that socket. Look again.", await Sockets.Take(bag, box, 3, Id(Radiant)));

        // The new core is gone before the swap is done: the old one goes back.
        var race = await Task.WhenAll(Sockets.Set(bag, box, 3, Id(Radiant), Id(Kindled)), Sockets.Set(bag, box, 1, Id(Radiant), seen: 0));
        t.Log.Info($"swap without its core: {string.Join(" / ", race)}");
        Assert.True(race[0].StartsWith("The new core did not go in, so the old one is back."), race[0]);
        Assert.Equal((Id(Kindled), Id(Radiant)), (Storage.SpaceOf(box)!.Cores[3], Storage.SpaceOf(box)!.Cores[1]));
        Assert.Equal("Took out the core.", await Sockets.Take(bag, box, 1, Id(Radiant)));
        Assert.True(before.SequenceEqual(Contents([box, bag])), "nothing may be lost or duplicated");

        Assert.Equal("Swapped the core.", await Sockets.Set(bag, box, 3, Id(Radiant), Id(Kindled)));
        Assert.Equal((Radiant.Room, 1), (Storage.SpaceOf(box)!.Capacity, Items.Read(bag)!.Count(KeepingCores.IdOf(Kindled))));

        Assert.Equal("That core is no longer in your backpack.", await Sockets.Set(bag, box, 0, Id(Radiant), seen: 0));
        Assert.Equal("Only Keeping Cores fit in a socket.", await Sockets.Set(bag, box, 0, Wood.Id.Value, seen: 0));
        Assert.Equal("The core is set.", await Sockets.Set(bag, box, 0, Id(Kindled), seen: 0));
        Assert.Equal("Took out the core.", await Sockets.Take(bag, box, 0, Id(Kindled)));
        Assert.True(before.SequenceEqual(Contents([box, bag])), "nothing may be lost or duplicated");

        // Two take the same core at once: one gets it.
        await Sockets.Set(bag, box, 0, Id(Kindled), seen: 0);
        var both = await Task.WhenAll(Sockets.Take(bag, box, 0, Id(Kindled)), Sockets.Take(bag, box, 0, Id(Kindled)));
        t.Log.Info($"two at once: {string.Join(" / ", both)}");
        Assert.Equal(1, both.Count(b => b == "Took out the core."));
        Assert.True(before.SequenceEqual(Contents([box, bag])), "still nothing lost or duplicated");

        await Sockets.Set(bag, box, 4, Id(Kindled), seen: 0);
        Directory.CreateDirectory(Context.DataDirectory);
        File.WriteAllText(CoreFile, JsonSerializer.Serialize(Snapshot(box)));
        Assert.True((await Saves.Request()).Success, "the world must save");
    }

    [KilnTest(Order = 23, TimeoutSeconds = 60)]
    public async Task Reloaded_sockets_keep_everything(TestContext t)
    {
        await t.Ticks(120);
        EntityId box = FindBox();
        Assert.Equal(File.ReadAllText(CoreFile), JsonSerializer.Serialize(Snapshot(box)));
        Assert.Equal((Kindled.Room, Radiant.Room + Kindled.Room), (Storage.SpaceOf(box)!.Used, Storage.SpaceOf(box)!.Capacity));
        Assert.True(IsProtected(box), "protected again");
        Assert.Equal(BoxSpace.Sockets, LockedSlots(box).Count);
        Assert.True(Bases.Storage(Bases.Of(box)!.Id).Contains(box), "stations still craft from it");
    }

    /// <summary>Puts a new core into a socket, by way of a chest.</summary>
    private static async Task AddCore(EntityId box, EntityId by, int socket, CoreKind kind)
    {
        await Give(by, KeepingCores.IdOf(kind), 1);
        Assert.Equal("The core is set.", await Sockets.Set(by, box, socket, Id(kind), seen: 0));
    }
}
