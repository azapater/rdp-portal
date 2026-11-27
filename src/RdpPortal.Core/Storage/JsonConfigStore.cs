using System.Text.Json;
using RdpPortal.Core.Models;

namespace RdpPortal.Core.Storage;

public sealed class JsonConfigStore : IConfigStore {
    private static readonly JsonSerializerOptions Options = new() {
        WriteIndented = true,
    };

    private readonly PortalPaths _paths;
    private bool _backupOnNextSave;

    public JsonConfigStore(PortalPaths paths) {
        _paths = paths;
    }

    public PortalConfig Load() {
        Directory.CreateDirectory(_paths.RdpDir);

        if (!File.Exists(_paths.ConfigPath)) {
            return new PortalConfig();
        }

        var json = File.ReadAllText(_paths.ConfigPath);
        PortalConfig? config;
        try {
            config = JsonSerializer.Deserialize<PortalConfig>(json, Options);
        } catch (JsonException ex) {
            throw new ConfigLoadException("Cannot read config.json", ex);
        }

        if (config == null) {
            throw new ConfigLoadException("Cannot read config.json", new InvalidDataException("config.json was empty."));
        }

        config.Profiles ??= new List<Profile>();
        var kept = new List<Profile>();
        foreach (var profile in config.Profiles) {
            Normalize(profile);
            if (profile.IsPlaceholder()) {
                _backupOnNextSave = true;
                continue;
            }

            if (profile.Name == Profile.LegacyPlaceholderName) {
                profile.Name = "";
                _backupOnNextSave = true;
            }

            kept.Add(profile);
        }

        config.Profiles = kept;
        return config;
    }

    public void Save(PortalConfig config) {
        Directory.CreateDirectory(_paths.BaseDir);
        Directory.CreateDirectory(_paths.RdpDir);

        var persisted = new PortalConfig {
            KeepOpening = config.KeepOpening,
            ExtensionData = config.ExtensionData,
            Profiles = config.Profiles
                .Where(profile => !profile.IsDraft && !profile.IsPlaceholder())
                .ToList(),
        };

        var json = JsonSerializer.Serialize(persisted, Options);
        var temp = _paths.ConfigPath + ".tmp";
        File.WriteAllText(temp, json);

        if (_backupOnNextSave && File.Exists(_paths.ConfigPath)) {
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            File.Copy(_paths.ConfigPath, _paths.ConfigPath + ".bak-" + stamp);
            _backupOnNextSave = false;
        }

        File.Move(temp, _paths.ConfigPath, overwrite: true);
    }

    private static void Normalize(Profile profile) {
        profile.Name ??= "";
        profile.Filename ??= "";
        profile.Computer ??= "";
        profile.Username ??= "";
        profile.EncryptedPassword ??= "";
        profile.Domain ??= "";
    }
}
