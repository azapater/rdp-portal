using System.Diagnostics;

namespace RdpPortal.Core.Launch;

public sealed class MstscLauncher : IMstscLauncher {
    private readonly LauncherOptions _options;
    private readonly IProcessRunner _runner;

    public MstscLauncher(LauncherOptions options, IProcessRunner runner) {
        _options = options;
        _runner = runner;
    }

    public Task<Process> ConnectAsync(string path) {
        var process = _runner.Start(StartInfo("\"" + path + "\""));
        return Task.FromResult(process);
    }

    public async Task EditAsync(string path) {
        var process = _runner.Start(StartInfo("/edit \"" + path + "\""));
        await process.WaitForExitAsync();
    }

    private ProcessStartInfo StartInfo(string arguments) {
        return new ProcessStartInfo {
            FileName = _options.MstscPath,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = false,
        };
    }
}
