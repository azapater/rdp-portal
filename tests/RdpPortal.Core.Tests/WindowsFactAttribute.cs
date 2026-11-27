namespace RdpPortal.Core.Tests;

public sealed class WindowsFactAttribute : FactAttribute {
    public WindowsFactAttribute() {
        if (!OperatingSystem.IsWindows()) {
            Skip = "Windows-only";
        }
    }
}
