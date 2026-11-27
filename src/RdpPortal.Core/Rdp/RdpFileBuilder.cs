namespace RdpPortal.Core.Rdp;

public static class RdpFileBuilder {
    private static readonly string[] ManagedPrefixes = {
        "full address:",
        "username:",
        "password",
        "domain:",
        "winposstr",
    };

    public static IReadOnlyList<string> Build(
        IReadOnlyList<string> existingLines,
        RdpTarget target,
        ScreenBounds screen,
        bool isNewFile) {
        var result = new List<string>();
        var width = 1280;
        var height = 720;

        foreach (var line in existingLines) {
            if (line.StartsWith("desktopwidth:i:", StringComparison.Ordinal)
                && int.TryParse(line["desktopwidth:i:".Length..], out var parsedWidth)) {
                width = parsedWidth;
            }

            if (line.StartsWith("desktopheight:i:", StringComparison.Ordinal)
                && int.TryParse(line["desktopheight:i:".Length..], out var parsedHeight)) {
                height = parsedHeight;
            }

            var managed = false;
            foreach (var prefix in ManagedPrefixes) {
                if (line.StartsWith(prefix, StringComparison.Ordinal)) {
                    managed = true;
                    break;
                }
            }

            if (!managed) {
                result.Add(line);
            }
        }

        if (!string.IsNullOrWhiteSpace(target.Computer)) {
            result.Add("full address:s:" + target.Computer);
        }

        if (!string.IsNullOrWhiteSpace(target.Username)) {
            result.Add("username:s:" + target.Username);
        }

        if (!string.IsNullOrWhiteSpace(target.EncryptedPasswordHex)) {
            result.Add("password 51:b:" + target.EncryptedPasswordHex);
        }

        if (!string.IsNullOrWhiteSpace(target.Domain)) {
            result.Add("domain:s:" + target.Domain);
        }

        const int xBuffer = 10;
        const int yBuffer = 25;
        var left = screen.Width / 2 - width / 2 - xBuffer;
        var top = screen.Height / 2 - height / 2 - yBuffer;
        var right = screen.Width / 2 + width / 2 + xBuffer;
        var bottom = screen.Height / 2 + height / 2 + yBuffer;
        result.Add($"winposstr:s:0,1,{left},{top},{right},{bottom}");

        if (isNewFile) {
            result.Add("desktopwidth:i:1280");
            result.Add("desktopheight:i:720");
            result.Add("use multimon:i:0");
            result.Add("screen mode id:i:1");
            result.Add("authentication level:i:0");
            result.Add("prompt for credentials:i:0");
            result.Add("promptcredentialonce:i:0");
        }

        return result;
    }
}
