namespace RdpPortal.Core.Launch;

public sealed class LauncherOptions {
    public const string EnvironmentVariable = "RDP_PORTAL_MSTSC";

    public string MstscPath { get; init; } = "mstsc.exe";

    public static LauncherOptions FromEnvironment() {
        var configured = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(configured)) {
            return new LauncherOptions();
        }

        return new LauncherOptions { MstscPath = configured };
    }
}
