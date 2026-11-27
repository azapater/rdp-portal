using RdpPortal.Core.Rdp;

namespace RdpPortal.Core.Tests;

public class RdpFileBuilderTests {
    private static readonly ScreenBounds Screen = new(1920, 1080);

    [Fact]
    public void Managed_keys_are_replaced_and_unknown_lines_stay_in_order() {
        var existing = new[] {
            "smart sizing:i:1",
            "full address:s:old",
            "username:s:old",
            "password 51:b:AA",
            "password extra",
            "domain:s:OLD",
            "winposstr:s:0,1,0,0,1,1",
            "audiomode:i:2",
        };

        var lines = RdpFileBuilder.Build(
            existing,
            new RdpTarget("host", "alice", "CORP", "BB"),
            Screen,
            isNewFile: false);

        Assert.Equal(new[] {
            "smart sizing:i:1",
            "audiomode:i:2",
            "full address:s:host",
            "username:s:alice",
            "password 51:b:BB",
            "domain:s:CORP",
            "winposstr:s:0,1,310,155,1610,925",
        }, lines);
    }

    [Fact]
    public void Empty_fields_do_not_emit_lines() {
        var lines = RdpFileBuilder.Build(
            Array.Empty<string>(),
            new RdpTarget("  ", null, "", null),
            Screen,
            isNewFile: false);

        Assert.DoesNotContain(lines, line => line.StartsWith("full address:", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.StartsWith("username:", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.StartsWith("password", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.StartsWith("domain:", StringComparison.Ordinal));
        Assert.Contains("winposstr:s:0,1,310,155,1610,925", lines);
    }

    [Fact]
    public void New_file_gets_defaults() {
        var lines = RdpFileBuilder.Build(
            Array.Empty<string>(),
            new RdpTarget("host", null, null, null),
            Screen,
            isNewFile: true);

        Assert.Contains("desktopwidth:i:1280", lines);
        Assert.Contains("desktopheight:i:720", lines);
        Assert.Contains("use multimon:i:0", lines);
        Assert.Contains("screen mode id:i:1", lines);
        Assert.Contains("authentication level:i:0", lines);
        Assert.Contains("prompt for credentials:i:0", lines);
        Assert.Contains("promptcredentialonce:i:0", lines);
    }

    [Fact]
    public void Winposstr_uses_desktop_size_from_the_file() {
        var lines = RdpFileBuilder.Build(
            new[] { "desktopwidth:i:800", "desktopheight:i:600" },
            new RdpTarget("host", null, null, null),
            Screen,
            isNewFile: false);

        Assert.Contains("desktopwidth:i:800", lines);
        Assert.Contains("winposstr:s:0,1,550,215,1370,865", lines);
    }

    [Fact]
    public void Malformed_desktop_size_falls_back_to_the_default() {
        var lines = RdpFileBuilder.Build(
            new[] { "desktopwidth:i:abc" },
            new RdpTarget("host", null, null, null),
            Screen,
            isNewFile: false);

        Assert.Contains("desktopwidth:i:abc", lines);
        Assert.Contains("winposstr:s:0,1,310,155,1610,925", lines);
    }
}
