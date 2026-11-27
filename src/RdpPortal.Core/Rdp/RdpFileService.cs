using System.Security.Cryptography;
using System.Text;
using RdpPortal.Core.Models;
using RdpPortal.Core.Storage;

namespace RdpPortal.Core.Rdp;

public sealed class RdpFileService {
    private readonly PortalPaths _paths;
    private readonly IScreenBoundsProvider _screens;

    public RdpFileService(PortalPaths paths, IScreenBoundsProvider screens) {
        _paths = paths;
        _screens = screens;
    }

    public string Prepare(Profile profile, RdpTarget target) {
        Directory.CreateDirectory(_paths.RdpDir);
        var created = false;

        if (string.IsNullOrEmpty(profile.Filename)) {
            string relative;
            do {
                var id = RandomNumberGenerator.GetString("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789", 8);
                relative = PortalPaths.NewRelativeRdpPath(id);
            } while (File.Exists(_paths.ToFullPath(relative)));

            profile.Filename = relative;
            created = true;
        }

        var fullPath = _paths.ToFullPath(profile.Filename);
        IReadOnlyList<string> existing;
        Encoding encoding;
        if (!File.Exists(fullPath)) {
            created = true;
            existing = Array.Empty<string>();
            encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        } else {
            (existing, encoding) = Read(fullPath);
        }

        var lines = RdpFileBuilder.Build(existing, target, _screens.Current, created);
        Write(fullPath, lines, encoding);
        return fullPath;
    }

    public void DeleteIfExists(string? relativePath) {
        if (string.IsNullOrEmpty(relativePath)) {
            return;
        }

        var fullPath = _paths.ToFullPath(relativePath);
        if (File.Exists(fullPath)) {
            File.Delete(fullPath);
        }
    }

    private static (IReadOnlyList<string> Lines, Encoding Encoding) Read(string path) {
        using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        var encoding = Preserve(reader.CurrentEncoding);
        if (text.Length == 0) {
            return (Array.Empty<string>(), encoding);
        }

        var lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        if (lines.Length > 0 && lines[^1].Length == 0) {
            lines = lines[..^1];
        }

        return (lines, encoding);
    }

    private static void Write(string path, IReadOnlyList<string> lines, Encoding encoding) {
        using var writer = new StreamWriter(path, append: false, encoding);
        foreach (var line in lines) {
            writer.WriteLine(line);
        }
    }

    private static Encoding Preserve(Encoding encoding) {
        return encoding.CodePage switch {
            1200 => new UnicodeEncoding(bigEndian: false, byteOrderMark: true),
            1201 => new UnicodeEncoding(bigEndian: true, byteOrderMark: true),
            65001 when encoding.GetPreamble().Length > 0 => new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
            _ => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        };
    }
}
