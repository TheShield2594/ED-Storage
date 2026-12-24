using AncientReliquary.Rules;
using Xunit;

namespace AncientReliquary.Tests;

public sealed class RulesTests
{
    [Theory]
    [InlineData(0, FormatCheck.New)]
    [InlineData(SaveFormat.Version, FormatCheck.Current)]
    [InlineData(SaveFormat.Version - 2, FormatCheck.Older)]
    [InlineData(SaveFormat.Version + 1, FormatCheck.Newer)]
    public void Saved_data_versions_are_recognized(int saved, FormatCheck expected) =>
        Assert.Equal(expected, SaveFormat.Check(saved));

    [Theory]
    [InlineData("Prop_Storage_24_T1_Box", true)]
    [InlineData("Prop_Decoration_T1_Storage_24", true)]
    [InlineData("Prop_Storage_72_T6_Magic", true)]
    [InlineData("Prop_Storage_Loot_Drop_Station_16x16", false)]
    [InlineData("Craftingstation_Workbench", false)]
    [InlineData("ancient-reliquary.reliquary.prop", false)]
    [InlineData("", false)]
    public void Only_game_chests_receive_items(string template, bool expected) =>
        Assert.Equal(expected, BoxRules.IsGameChest(template));

    [Fact]
    public void A_box_id_ignores_tiny_differences_but_not_another_spot()
    {
        Assert.Equal(BoxRules.IdAt(10.5, 800, -3.25), BoxRules.IdAt(10.51, 800.01, -3.249));
        Assert.NotEqual(BoxRules.IdAt(10.5, 800, -3.25), BoxRules.IdAt(11.5, 800, -3.25));
    }

    [Fact]
    public void A_box_never_asks_for_more_slots_than_Kiln_allows() =>
        Assert.InRange(BoxSpace.FirstSocket + BoxSpace.Sockets, 1, BoxRules.MaxSlots);
}
