using System.Diagnostics;
using RdpPortal.Core.Launch;

namespace RdpPortal.Core.Tests;

public class MstscLauncherTests {
    [Fact]
    public async Task Connect_and_edit_use_the_configured_executable_and_quoted_path() {
        var runner = new RecordingRunner();
        var launcher = new MstscLauncher(new LauncherOptions { MstscPath = "/opt/fake-mstsc" }, runner);

        var process = await launcher.ConnectAsync(@"C:\Portals\My PC.rdp");
        process.WaitForExit();

        Assert.Equal("/opt/fake-mstsc", runner.Last!.FileName);
        Assert.Equal("\"C:\\Portals\\My PC.rdp\"", runner.Last.Arguments);

        await launcher.EditAsync(@"C:\Portals\My PC.rdp");

        Assert.Equal("/edit \"C:\\Portals\\My PC.rdp\"", runner.Last.Arguments);
    }

    [Fact]
    public void FromEnvironment_reads_RDP_PORTAL_MSTSC() {
        var previous = Environment.GetEnvironmentVariable(LauncherOptions.EnvironmentVariable);
        try {
            Environment.SetEnvironmentVariable(LauncherOptions.EnvironmentVariable, "/tmp/fake-mstsc");
            Assert.Equal("/tmp/fake-mstsc", LauncherOptions.FromEnvironment().MstscPath);

            Environment.SetEnvironmentVariable(LauncherOptions.EnvironmentVariable, "  ");
            Assert.Equal("mstsc.exe", LauncherOptions.FromEnvironment().MstscPath);
        } finally {
            Environment.SetEnvironmentVariable(LauncherOptions.EnvironmentVariable, previous);
        }
    }

    private sealed class RecordingRunner : IProcessRunner {
        public ProcessStartInfo? Last { get; private set; }

        public Process Start(ProcessStartInfo startInfo) {
            Last = startInfo;
            return Process.Start(new ProcessStartInfo("/bin/true") { UseShellExecute = false })!;
        }
    }
}
