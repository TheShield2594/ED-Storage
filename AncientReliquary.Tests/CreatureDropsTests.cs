using System.Text.Json;
using AncientReliquary.Rules;
using Xunit;

namespace AncientReliquary.Tests;

public class CreatureDropsTests
{
    [Theory]
    [InlineData("Enemy_Skeleton_Heavy_Cyclops_Dungeon02_healthbar", 0.99, 3, 0)] // the last fight of a Hollow Halls always pays
    [InlineData("Enemy_Skeleton_Elite_Melee01_Dungeon", 0.24, 1, 0)]
    [InlineData("Enemy_Skeleton_Elite_Melee01_Dungeon", 0.25, 0, 0)]
    [InlineData("Enemy_Skeleton_Elite_Melee01", 0, 0, 0)]                        // the same enemy outside the halls
    [InlineData("Enemy_AncientConstruct_Modular01_Grunt", 0.05, 1, 1)]
    [InlineData("Enemy_AncientConstruct_Modular01_Grunt", 0.3, 1, 0)]
    [InlineData("Enemy_AncientConstruct_Modular01_Grunt", 0.499, 1, 0)]
    [InlineData("Enemy_AncientConstruct_Modular01_Grunt", 0.5, 0, 0)]
    [InlineData("Enemy_AncientConstruct_Heavy01", 0.99, 3, 1)]
    [InlineData("Enemy_AncientConstruct_CritterSpider01", 0, 0, 0)]
    [InlineData("Enemy_Vukah_Melee", 0, 0, 0)]
    public void Only_Ancient_creatures_leave_pieces(string creature, double luck, int shards, int cores) =>
        Assert.Equal((shards, cores), CreatureDrops.Roll(creature, () => luck));

    /// <summary>A recipe that asks for knowledge nobody declares would never open.</summary>
    [Fact]
    public void Every_recipe_knowledge_is_declared()
    {
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "quests", "recipes.json")));
        var declared = file.RootElement.GetProperty("knowledge").EnumerateObject().Select(k => k.Name);
        Assert.Equal(KeepingCores.Kinds.Select(k => k.Knowledge).Order(), declared.Order());
    }
}
