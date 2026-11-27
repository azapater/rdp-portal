using System.Text;
using RdpPortal.Core.Models;
using RdpPortal.Core.Rdp;
using RdpPortal.Core.Storage;

namespace RdpPortal.Core.Tests;

public sealed class RdpFileServiceTests : IDisposable {
    private readonly string _dir;
    private readonly PortalPaths _paths;

    public RdpFileServiceTests() {
        _dir = Path.Combine(Path.GetTempPath(), "rdp-portal-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _paths = new PortalPaths(_dir);
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Prepare_creates_a_relative_rdp_file_and_writes_the_address() {
        var service = new RdpFileService(_paths, new FixedScreen());
        var profile = new Profile { Computer = "host" };

        var fullPath = service.Prepare(profile, new RdpTarget("host", null, null, null));

        Assert.StartsWith("rdp-files\\", profile.Filename);
        Assert.EndsWith(".rdp", profile.Filename);
        Assert.True(File.Exists(fullPath));
        var text = File.ReadAllText(fullPath);
        Assert.Contains("full address:s:host", text);
        Assert.Contains("screen mode id:i:1", text);
    }

    [Fact]
    public void Prepare_preserves_utf16_encoding() {
        Directory.CreateDirectory(_paths.RdpDir);
        var relative = "rdp-files\\UTF16.rdp";
        var fullPath = _paths.ToFullPath(relative);
        var original = "smart sizing:i:1\r\ndesktopwidth:i:800\r\n";
        File.WriteAllText(fullPath, original, new UnicodeEncoding(bigEndian: false, byteOrderMark: true));
        var profile = new Profile { Filename = relative };

        new RdpFileService(_paths, new FixedScreen()).Prepare(profile, new RdpTarget("host", null, null, null));

        var bytes = File.ReadAllBytes(fullPath);
        Assert.Equal(0xFF, bytes[0]);
        Assert.Equal(0xFE, bytes[1]);
        var text = new UnicodeEncoding(false, true).GetString(bytes);
        Assert.Contains("smart sizing:i:1", text);
        Assert.Contains("full address:s:host", text);
        Assert.Contains("desktopwidth:i:800", text);
        Assert.DoesNotContain("screen mode id:i:1", text);
    }

    private sealed class FixedScreen : IScreenBoundsProvider {
        public ScreenBounds Current => new(1920, 1080);
    }
}
