namespace AncientReliquary.Rules;

/// <summary>What to do with the data version found in a world's save.</summary>
public enum FormatCheck
{
    /// <summary>Nothing saved yet: write the current version.</summary>
    New,
    /// <summary>Made by this version of the mod.</summary>
    Current,
    /// <summary>Made by an older version: back up the world, then upgrade.</summary>
    Older,
    /// <summary>Made by a newer version: change nothing.</summary>
    Newer,
}

/// <summary>The version number of the mod's own saved data. Raise <see cref="Version"/> when that data changes shape.</summary>
public static class SaveFormat
{
    public const int Version = 1;

    public static FormatCheck Check(int saved) => saved switch
    {
        0 => FormatCheck.New,
        Version => FormatCheck.Current,
        < Version => FormatCheck.Older,
        _ => FormatCheck.Newer,
    };
}
