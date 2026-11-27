namespace RdpPortal.Core.Storage;

public sealed class ConfigLoadException : Exception {
    public ConfigLoadException(string message, Exception innerException)
        : base(message, innerException) {
    }
}
