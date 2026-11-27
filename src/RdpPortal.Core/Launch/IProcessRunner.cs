using System.Diagnostics;

namespace RdpPortal.Core.Launch;

public interface IProcessRunner {
    Process Start(ProcessStartInfo startInfo);
}

public sealed class SystemProcessRunner : IProcessRunner {
    public Process Start(ProcessStartInfo startInfo) {
        return Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start process.");
    }
}
