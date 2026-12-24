using Kiln.TestKit;
using Xunit;

namespace AncientReliquary.Tests;

public sealed class LoadTests
{
    [Fact]
    public void The_mod_loads_on_a_server_and_logs_its_messages()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<ReliquaryMod>();

        kiln.Step();

        Assert.True(mod.IsLoaded, mod.Error ?? kiln.DumpLogs());
        Assert.True(kiln.HasLog("loaded on the dedicated server", mod.Id), kiln.DumpLogs());
        Assert.True(kiln.HasLog("the world is running", mod.Id), kiln.DumpLogs());
    }

    /// <summary>The test kit has no kiln.gameplay, like a server after a game patch. If the mod failed to load then, every box and
    /// its items would drop out of the world.</summary>
    [Fact]
    public void The_mod_still_loads_when_Kiln_features_are_off()
    {
        using var kiln = new KilnHarness();
        var mod = kiln.Load<ReliquaryMod>();

        kiln.Step(700);

        Assert.True(mod.IsLoaded, mod.Error ?? kiln.DumpLogs());
        Assert.True(kiln.HasLog("Off on this game version", mod.Id), kiln.DumpLogs());
        Assert.True(kiln.HasLog("Boxes are NOT protected", mod.Id), kiln.DumpLogs());
        Assert.False(kiln.HasLog("may be filled", mod.Id), kiln.DumpLogs());
    }

    [Fact]
    public async Task With_no_box_near_the_commands_say_so()
    {
        var requests = new ReliquaryRequests(new ReliquaryGuard(null!), null!);
        Assert.Null(requests.Nearest(default));
        Assert.Equal("No Ancient Reliquary is close enough.", await requests.AddCore(default));
    }
}
