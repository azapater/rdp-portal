using System.Diagnostics;
using RdpPortal.Core.Launch;
using RdpPortal.Core.Models;
using RdpPortal.Core.Rdp;
using RdpPortal.Core.Security;
using RdpPortal.Core.Services;
using RdpPortal.Core.Storage;

namespace RdpPortal.Core.Tests;

public sealed class ProfileServiceTests : IDisposable {
    private readonly string _dir;
    private readonly PortalPaths _paths;
    private readonly JsonConfigStore _store;
    private readonly RecordingLauncher _launcher = new();

    public ProfileServiceTests() {
        _dir = Path.Combine(Path.GetTempPath(), "rdp-portal-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _paths = new PortalPaths(_dir);
        _store = new JsonConfigStore(_paths);
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Add_returns_one_unsaved_draft() {
        var service = Create();

        var first = service.Add();
        var second = service.Add();

        Assert.Same(first, second);
        Assert.Single(service.Profiles);
        service.Save();
        Assert.Empty(_store.Load().Profiles);
    }

    [Fact]
    public void Discard_removes_a_draft_and_save_never_persists_it() {
        var service = Create();
        var draft = service.Add();
        service.Profiles.Add(new Profile { Name = "Kept", Computer = "host" });

        service.Discard(draft);
        service.Save();

        var loaded = _store.Load();
        var profile = Assert.Single(loaded.Profiles);
        Assert.Equal("Kept", profile.Name);
    }

    [Fact]
    public void Update_saves_the_config_and_regenerates_the_rdp() {
        var service = Create();
        var profile = service.Add();

        service.Update(profile, new ProfileEdit("Office", "office.example", "alice", "", "CORP"));

        Assert.False(profile.IsDraft);
        Assert.False(string.IsNullOrEmpty(profile.Filename));
        var loaded = _store.Load();
        var saved = Assert.Single(loaded.Profiles);
        Assert.Equal("Office", saved.Name);
        Assert.Equal("office.example", saved.Computer);
        var text = File.ReadAllText(_paths.ToFullPath(saved.Filename));
        Assert.Contains("full address:s:office.example", text);
        Assert.Contains("username:s:alice", text);
        Assert.Contains("domain:s:CORP", text);
    }

    [Fact]
    public void Delete_removes_the_profile_and_tolerates_a_missing_file() {
        var service = Create();
        var profile = new Profile { Name = "Gone", Computer = "host", Filename = "rdp-files\\MISSING.rdp" };
        service.Profiles.Add(profile);

        service.Delete(profile);

        Assert.Empty(service.Profiles);
        Assert.Empty(_store.Load().Profiles);
    }

    [Fact]
    public async Task Connect_requires_a_computer_then_launches_the_rdp_file() {
        var service = Create();
        var profile = new Profile { Name = "Office", Computer = "office.example" };
        service.Profiles.Add(profile);

        await Assert.ThrowsAsync<ProfileValidationException>(() =>
            service.ConnectAsync(new Profile { Name = "Empty" }));

        var process = await service.ConnectAsync(profile);
        process.WaitForExit();

        Assert.Equal("mstsc.exe", _launcher.FileName);
        Assert.Contains(profile.Filename.Replace('\\', Path.DirectorySeparatorChar), _launcher.Arguments);
        var text = File.ReadAllText(_paths.ToFullPath(profile.Filename));
        Assert.Contains("full address:s:office.example", text);
    }

    [Fact]
    public async Task Connect_with_no_password_does_not_write_a_password_line() {
        var service = Create();
        var profile = new Profile { Computer = "host", EncryptedPassword = "" };

        await service.ConnectAsync(profile);

        var text = File.ReadAllText(_paths.ToFullPath(profile.Filename));
        Assert.DoesNotContain("password 51:", text);
    }

    private ProfileService Create() {
        return new ProfileService(
            _store,
            new RdpFileService(_paths, new FixedScreen()),
            new GuardProtector(),
            new PrefixCipher(),
            _launcher);
    }

    private sealed class FixedScreen : IScreenBoundsProvider {
        public ScreenBounds Current => new(1920, 1080);
    }

    private sealed class PrefixCipher : IPasswordCipher {
        public string Encrypt(string plaintext) => "enc:" + plaintext;
        public string Decrypt(string ciphertext) => ciphertext.StartsWith("enc:", StringComparison.Ordinal) ? ciphertext[4..] : ciphertext;
    }

    private sealed class GuardProtector : IRdpPasswordProtector {
        public string Protect(string password) => throw new InvalidOperationException("password protector should not run");
    }

    private sealed class RecordingLauncher : IMstscLauncher {
        public string? FileName { get; private set; }
        public string? Arguments { get; private set; }

        public Task<Process> ConnectAsync(string path) {
            FileName = "mstsc.exe";
            Arguments = "\"" + path + "\"";
            var process = Process.Start(new ProcessStartInfo("/bin/true") { UseShellExecute = false })!;
            return Task.FromResult(process);
        }

        public Task EditAsync(string path) => Task.CompletedTask;
    }
}
