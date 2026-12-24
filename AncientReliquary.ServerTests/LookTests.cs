using Kiln;
using Kiln.Testing;
using Assert = Kiln.Testing.Assert;

namespace AncientReliquary.ServerTests;

/// <summary>Milestone 6: the game data names our models. A server never draws them, so what they look like needs a player.</summary>
public sealed partial class ServerTestsMod
{
    [KilnTest(Order = 5)]
    public async Task Look1_items_and_box_name_our_models(TestContext t)
    {
        await t.Ticks(120);
        static string Read(GameDataEntry e, string path) => e.GetJson(path)?["value"]?.ToString() ?? "";
        foreach (var (name, model) in new[] { ("reliquary", Looks.Box), (KeepingCores.Kinds[0].Name, Looks.Core1), (KeepingCores.Kinds[1].Name, Looks.Core2),
                                              (KeepingCores.SilentCore, Looks.SilentCore), (KeepingCores.Shard, Looks.Shard) })
        {
            GameDataEntry item = Content.ItemData.Get("ancient-reliquary." + name) ?? throw new InvalidOperationException($"{name} is not in the game");
            t.Log.Info($"{name}: icon model {Read(item, "iconModel")}, cursor {Read(item, "equipment.cursorModel")} / {Read(item, "equipment.cursorSkinnedModel")}");
            Assert.Equal(model, Read(item, "iconModel"));
            if (model == Looks.Box) Assert.Equal(model, Read(item, "equipment.cursorSkinnedModel"));
        }

        GameDataEntry box = Content.Templates.Get("ancient-reliquary.reliquary.prop")!, chest = Content.Templates.Get("Prop_Decoration_T6_Storage_72_Magic")!;
        Assert.Equal(Looks.Box, Read(box, "ModelResource.model"));
        // Everything else is still the game's chest: how it opens, and what players and arrows bump into.
        foreach (string same in new[] { "AnimationGraphResourceComponent2.animationGraph", "ToggleAnimation.animationStateOn",
                                        "ColliderResourceComponent.colliders[0].dataArray[0].shape.halfSize.y", "ColliderResourceComponent.colliders[0].joltObjects[0].hash" })
        {
            t.Log.Info($"{same}: {Read(box, same)}");
            Assert.True(Read(box, same).Length > 0, same + " is there");
            Assert.Equal(Read(chest, same), Read(box, same));
        }
    }
}
