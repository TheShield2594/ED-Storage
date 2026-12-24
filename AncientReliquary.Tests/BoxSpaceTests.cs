using AncientReliquary.Rules;
using Xunit;

namespace AncientReliquary.Tests;

public class BoxSpaceTests
{
    private const uint Wood = 10, Stone = 11, Sword = 20, Small = 100, Big = 101;

    private static int RoomOf(uint item) => item switch { Small => 12, Big => 23, _ => 0 };

    /// <summary>A box with these stacks in its first slots and these cores in its sockets.</summary>
    private static BoxSpace Box(SlotUse[] stacks, params uint[] cores)
    {
        var slots = new SlotUse[BoxRules.MaxSlots];
        stacks.CopyTo(slots, 0);
        for (int i = 0; i < cores.Length; i++) if (cores[i] != 0) slots[BoxSpace.FirstSocket + i] = new SlotUse(cores[i], false, 1);
        return new BoxSpace(slots, RoomOf);
    }

    private static SlotUse[] Full(int stacks) => [.. Enumerable.Repeat(new SlotUse(Stone, false, 1000), stacks)];

    [Fact]
    public void Without_a_core_nothing_fits()
    {
        BoxSpace box = Box([]);
        Assert.Equal((0, 0), (box.Used, box.Capacity));
        Assert.Null(box.Place(Wood, false, 1000));
        Assert.Equal(BoxRules.MaxSlots, box.Locked().Count);
    }

    [Fact]
    public void Cores_add_up_and_do_not_count_as_stacks()
    {
        BoxSpace box = Box(Full(3), Small, 0, Big);
        Assert.Equal((3, 35), (box.Used, box.Capacity));
        Assert.Equal([Small, 0u, Big, 0u, 0u], box.Cores);
        Assert.Equal(BoxSpace.FirstSocket, Box([], Big, Big, Big, Big, Big).Capacity); // five of the best fill the box exactly
    }

    [Fact]
    public void A_core_outside_a_socket_is_just_an_item()
    {
        BoxSpace box = Box([new SlotUse(Small, false, 1)], Small);
        Assert.Equal((1, 12), (box.Used, box.Capacity));
    }

    [Fact]
    public void Items_top_up_a_stack_first_then_take_an_empty_slot()
    {
        BoxSpace box = Box([new(Stone, false, 5), new(Wood, false, 1000), new(Wood, false, 900)], Small);
        Assert.Equal((2, 100), box.Place(Wood, false, 1000));
        Assert.Equal((3, 1), box.Place(Sword, true, 1));
    }

    [Fact]
    public void A_full_box_still_tops_up_but_takes_no_new_stack()
    {
        SlotUse[] stacks = Full(12);
        stacks[4] = new SlotUse(Wood, false, 30);
        BoxSpace box = Box(stacks, Small);
        Assert.False(box.HasRoom);
        Assert.Equal((4, 970), box.Place(Wood, false, 1000));
        Assert.Null(box.Place(Sword, true, 1));
        Assert.DoesNotContain(4, box.Locked());
        Assert.Contains(12, box.Locked());
    }

    [Fact]
    public void Only_the_sockets_are_locked_while_there_is_room() =>
        Assert.Equal(Enumerable.Range(BoxSpace.FirstSocket, BoxSpace.Sockets), Box(Full(3), Small).Locked());

    [Theory]
    [InlineData(12, 0u, 0)]     // 24 with both, 12 without this one: exactly enough
    [InlineData(15, 0u, 3)]
    [InlineData(24, Big, 0)]    // a better one may always go in
    [InlineData(60, Big, 25)]   // a box from before the cores
    public void A_core_in_use_stays(int stacks, uint replacement, int inTheWay) =>
        Assert.Equal(inTheWay, Box(Full(stacks), Small, Small).StacksInTheWay(1, replacement));

    [Fact]
    public void Items_from_before_the_cores_stay_reachable()
    {
        BoxSpace box = Box(Full(120));
        Assert.Equal((120, 0), (box.Used, box.Capacity));
        Assert.True(box.IsBlocked(0));
        Assert.False(Box([], Small).IsBlocked(0));
    }

    [Fact]
    public void Requests_about_sockets_need_a_real_socket()
    {
        Assert.True(RequestRules.IsSensible(Wish.SetCore, Small, 1, 4));
        Assert.True(RequestRules.IsSensible(Wish.TakeCore, 0, 0, 0));
        Assert.False(RequestRules.IsSensible(Wish.SetCore, 0, 1, 0));
        Assert.False(RequestRules.IsSensible(Wish.TakeCore, 0, 0, 5));
        Assert.False(RequestRules.IsSensible(Wish.TakeCore, 0, 0, -1));
    }

    /// <summary>After a game patch that switched part of the protection off: nothing goes in, everything can come out.</summary>
    [Fact]
    public void When_storing_is_off_only_filled_slots_stay_open()
    {
        BoxSpace box = Box(Full(3), Small);
        Assert.Equal(BoxRules.MaxSlots - 3, box.Locked(mayStore: false).Count);
        Assert.DoesNotContain(2, box.Locked(mayStore: false));
    }
}
