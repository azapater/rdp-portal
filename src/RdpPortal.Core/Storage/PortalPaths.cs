namespace RdpPortal.Core.Storage;

public sealed class PortalPaths {
    public PortalPaths(string? baseDir = null) {
        BaseDir = baseDir ?? AppContext.BaseDirectory;
    }

    public string BaseDir { get; }
    public string ConfigPath => Path.Combine(BaseDir, "config.json");
    public string RdpDir => Path.Combine(BaseDir, "rdp-files");

    public string ToFullPath(string relative) {
        var normalized = relative
            .Replace('\\', Path.DirectorySeparatorChar)
            .Replace('/', Path.DirectorySeparatorChar);
        return Path.GetFullPath(Path.Combine(BaseDir, normalized));
    }

    public static string NewRelativeRdpPath(string id) => "rdp-files\\" + id + ".rdp";
}
