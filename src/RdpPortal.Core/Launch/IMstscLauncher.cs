using System.Diagnostics;

namespace RdpPortal.Core.Launch;

public interface IMstscLauncher {
    Task<Process> ConnectAsync(string path);
    Task EditAsync(string path);
}
