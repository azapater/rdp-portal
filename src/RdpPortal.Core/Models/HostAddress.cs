namespace RdpPortal.Core.Models;

public readonly record struct HostParseResult(bool IsValid, string Host, int? Port, string? Error);

public static class HostAddress {
    public const int DefaultPort = 3389;

    public static HostParseResult Parse(string? input) {
        var text = (input ?? "").Trim();
        if (text.Length == 0) {
            return new HostParseResult(false, "", null, "A computer name is required.");
        }

        if (text.StartsWith('[')) {
            var end = text.IndexOf(']');
            if (end <= 1) {
                return new HostParseResult(false, "", null, "Invalid address.");
            }

            var host = text[1..end];
            if (end == text.Length - 1) {
                return new HostParseResult(true, host, null, null);
            }

            if (end + 1 < text.Length && text[end + 1] == ':') {
                if (!TryPort(text[(end + 2)..], out var port, out var error)) {
                    return new HostParseResult(false, host, null, error);
                }

                return new HostParseResult(true, host, port, null);
            }

            return new HostParseResult(false, host, null, "Invalid address.");
        }

        var colonCount = 0;
        foreach (var ch in text) {
            if (ch == ':') {
                colonCount++;
            }
        }

        if (colonCount == 0 || colonCount > 1) {
            return new HostParseResult(true, text, null, null);
        }

        var colon = text.IndexOf(':');
        var name = text[..colon];
        if (!TryPort(text[(colon + 1)..], out var parsedPort, out var portError)) {
            return new HostParseResult(false, name, null, portError);
        }

        return new HostParseResult(true, name, parsedPort, null);
    }

    public static string Join(string host, int? port) {
        host = host.Trim();
        var includePort = port is int value && value != DefaultPort;
        if (!includePort) {
            return host;
        }

        if (host.Contains(':')) {
            return "[" + host + "]:" + port;
        }

        return host + ":" + port;
    }

    private static bool TryPort(string text, out int port, out string? error) {
        if (!int.TryParse(text, out port) || port is < 1 or > 65535) {
            port = 0;
            error = "Invalid port.";
            return false;
        }

        error = null;
        return true;
    }
}
