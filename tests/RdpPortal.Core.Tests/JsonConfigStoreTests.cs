using System.Text.Json;
using RdpPortal.Core.Models;
using RdpPortal.Core.Storage;

namespace RdpPortal.Core.Tests;

public sealed class JsonConfigStoreTests : IDisposable {
    private readonly string _dir;

    public JsonConfigStoreTests() {
        _dir = Path.Combine(Path.GetTempPath(), "rdp-portal-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    public void Dispose() {
        Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Load_v104_config_reads_all_profiles() {
        CopyFixture();

        var config = Store().Load();

        Assert.Equal(3, config.Profiles.Count);
        Assert.True(config.KeepOpening);
        Assert.Equal("Office", config.Profiles[0].Name);
        Assert.Equal("office.example", config.Profiles[0].Computer);
        Assert.Equal("alice", config.Profiles[0].Username);
        Assert.Equal("", config.Profiles[0].EncryptedPassword);
        Assert.Equal("CORP", config.Profiles[0].Domain);
        Assert.Equal("rdp-files\\ABCD1234.rdp", config.Profiles[0].Filename);

        Assert.Equal("", config.Profiles[1].Name);
        Assert.Equal("kept.example", config.Profiles[1].Computer);
        Assert.Equal("", config.Profiles[1].Domain);

        Assert.Equal("Lab", config.Profiles[2].Name);
        Assert.Equal("keep-me", config.Profiles[2].ExtensionData!["CustomField"].GetString());
        Assert.Equal(1, config.ExtensionData!["FutureFlag"].GetInt32());
    }

    [Fact]
    public void Load_missing_file_returns_empty_config_and_creates_dirs() {
        var config = Store().Load();

        Assert.Empty(config.Profiles);
        Assert.True(config.KeepOpening);
        Assert.True(Directory.Exists(Path.Combine(_dir, "rdp-files")));
        Assert.False(File.Exists(Path.Combine(_dir, "config.json")));
    }

    [Fact]
    public void Save_then_Load_roundtrips() {
        var store = Store();
        var config = new PortalConfig {
            KeepOpening = false,
            Profiles = {
                new Profile {
                    Name = "Office",
                    Filename = "rdp-files\\ABCD1234.rdp",
                    Computer = "office.example",
                    Username = "alice",
                    EncryptedPassword = "abc",
                    Domain = "CORP",
                },
            },
        };

        store.Save(config);
        var loaded = store.Load();

        Assert.False(loaded.KeepOpening);
        var profile = Assert.Single(loaded.Profiles);
        Assert.Equal("Office", profile.Name);
        Assert.Equal("rdp-files\\ABCD1234.rdp", profile.Filename);
        Assert.Equal("office.example", profile.Computer);
        Assert.Equal("alice", profile.Username);
        Assert.Equal("abc", profile.EncryptedPassword);
        Assert.Equal("CORP", profile.Domain);
    }

    [Fact]
    public void Save_preserves_unknown_json_properties() {
        CopyFixture();
        var store = Store();
        var config = store.Load();

        store.Save(config);
        var loaded = store.Load();

        Assert.Equal("keep-me", loaded.Profiles[2].ExtensionData!["CustomField"].GetString());
        Assert.Equal(1, loaded.ExtensionData!["FutureFlag"].GetInt32());
    }

    [Fact]
    public void Save_writes_atomically() {
        var store = Store();
        store.Save(new PortalConfig());

        Assert.False(File.Exists(Path.Combine(_dir, "config.json.tmp")));
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(_dir, "config.json")));
        Assert.True(document.RootElement.TryGetProperty("Profiles", out _));
    }

    [Fact]
    public void Corrupt_json_throws_ConfigLoadException_and_does_not_overwrite() {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, "{");

        var ex = Assert.Throws<ConfigLoadException>(() => Store().Load());

        Assert.IsType<JsonException>(ex.InnerException);
        Assert.Equal("{", File.ReadAllText(path));
    }

    [Fact]
    public void Load_drops_empty_placeholder_rows() {
        CopyFixture();

        var config = Store().Load();

        Assert.DoesNotContain(config.Profiles, profile => profile.IsPlaceholder());
        Assert.DoesNotContain(config.Profiles, profile => profile.Name == Profile.LegacyPlaceholderName);
    }

    [Fact]
    public void Save_never_writes_placeholder_rows() {
        var store = Store();
        var config = new PortalConfig {
            Profiles = {
                new Profile { Name = Profile.LegacyPlaceholderName },
                new Profile { Name = "Real", Computer = "host" },
                new Profile { Name = "Draft", Computer = "draft", IsDraft = true },
            },
        };

        store.Save(config);
        var json = File.ReadAllText(Path.Combine(_dir, "config.json"));

        Assert.DoesNotContain("<New Profile>", json);
        Assert.DoesNotContain("draft", json);
        Assert.Contains("Real", json);
    }

    [Fact]
    public void Save_backs_up_existing_file_before_first_migrating_save() {
        CopyFixture();
        var store = Store();
        var original = File.ReadAllText(Path.Combine(_dir, "config.json"));
        store.Load();

        store.Save(new PortalConfig {
            Profiles = { new Profile { Name = "Office", Computer = "office.example" } },
        });

        var backup = Directory.GetFiles(_dir, "config.json.bak-*");
        var bak = Assert.Single(backup);
        Assert.Equal(original, File.ReadAllText(bak));
        Assert.DoesNotContain("<New Profile>", File.ReadAllText(Path.Combine(_dir, "config.json")));
    }

    private JsonConfigStore Store() => new(new PortalPaths(_dir));

    private void CopyFixture() {
        var source = Path.Combine(AppContext.BaseDirectory, "Fixtures", "config-v1.0.4.json");
        File.Copy(source, Path.Combine(_dir, "config.json"));
    }
}
