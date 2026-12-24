using Kiln;

namespace AncientReliquary;

/// <summary>The mod's own models and icons. Each game makes the models once from assets/ before it starts ("cooking"). The ids are
/// the ones in assets/cook.json and assets/assets.json. How to change a look: art/README.md.</summary>
public static class Looks
{
    public const string
        Box = "4dd10ef7-c285-4b7c-be5b-0ae2310568c7",
        Core1 = "32f8a195-7e41-478b-b573-ed391c02c36e",
        Core2 = "ce8c2f48-82c8-414a-8704-8e0251062b25",
        SilentCore = "c9015d5b-0bc6-49a0-ae32-b9ba5ab7d0d5",
        Shard = "749fe08c-d040-44c6-a99f-63aaf1b5a852";

    /// <summary>The look of something carried. It lies on the ground as its model.</summary>
    public static VisualBlock Item(string model, string icon) => new() { Model = model, Icon = $"icons/{icon}.png" };
}
