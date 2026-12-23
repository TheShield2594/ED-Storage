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
}
