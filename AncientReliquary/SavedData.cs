using AncientReliquary.Rules;
using Kiln;

namespace AncientReliquary;

/// <summary>What this mod saves with the world. Items are never in here: they stay in the box, in the game's own save.</summary>
public sealed class SavedData
{
    private const string Key = "reliquary";

    public int Version { get; set; }

    public static async Task CheckVersion(Logger log)
    {
        if (!Capabilities.Is("kiln.saves")) return;
        var data = WorldData.Get<SavedData>(Key);
        log.Info($"Saved data version {data.Version} (0: none yet). This mod writes version {SaveFormat.Version}.");

        switch (SaveFormat.Check(data.Version))
        {
            case FormatCheck.New:
                data.Version = SaveFormat.Version;
                break;
            case FormatCheck.Older:
                try
                {
                    BackupInfo backup = await Saves.Backup("reliquary-format");
                    log.Info($"Backed up the world before changing the data format: {backup}");
                    data.Version = SaveFormat.Version; // future upgrade steps go here, after the backup
                }
                catch (Exception error)
                {
                    log.Error($"The backup failed, so the saved data stays at version {data.Version}: {error.Message}");
                }
                break;
            case FormatCheck.Newer:
                log.Error("This world was saved by a newer Ancient Reliquary. Update the mod.");
                break;
        }
    }
}
