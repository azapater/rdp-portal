using System.ComponentModel;
using System.Diagnostics;
using RdpPortal.Core.Launch;
using RdpPortal.Core.Models;
using RdpPortal.Core.Rdp;
using RdpPortal.Core.Security;
using RdpPortal.Core.Storage;

namespace RdpPortal.Core.Services;

public sealed record ProfileEdit(
    string? Name,
    string? Computer,
    string? Username,
    string? Password,
    string? Domain);

public sealed class ProfileValidationException : Exception {
    public ProfileValidationException(string message) : base(message) {
    }
}

public sealed class ProfileService {
    private readonly IConfigStore _store;
    private readonly PortalConfig _config;
    private readonly RdpFileService _files;
    private readonly IRdpPasswordProtector _protector;
    private readonly IPasswordCipher _cipher;
    private readonly IMstscLauncher _launcher;

    public ProfileService(
        IConfigStore store,
        RdpFileService files,
        IRdpPasswordProtector protector,
        IPasswordCipher cipher,
        IMstscLauncher launcher) {
        _store = store;
        _files = files;
        _protector = protector;
        _cipher = cipher;
        _launcher = launcher;
        _config = store.Load();
        Profiles = new BindingList<Profile>(_config.Profiles);
    }

    public BindingList<Profile> Profiles { get; }

    public bool KeepOpening {
        get => _config.KeepOpening;
        set => _config.KeepOpening = value;
    }

    public Profile Add() {
        var draft = Profiles.FirstOrDefault(profile => profile.IsDraft);
        if (draft != null) {
            return draft;
        }

        draft = new Profile { IsDraft = true };
        Profiles.Add(draft);
        return draft;
    }

    public void Discard(Profile profile) {
        if (profile.IsDraft) {
            Profiles.Remove(profile);
        }
    }

    public void Update(Profile profile, ProfileEdit edit) {
        var name = edit.Name?.Trim() ?? "";
        if (name == Profile.LegacyPlaceholderName) {
            name = "";
        }

        profile.Name = name;
        profile.Computer = edit.Computer?.Trim() ?? "";
        profile.Username = edit.Username ?? "";
        profile.Domain = edit.Domain ?? "";
        profile.EncryptedPassword = string.IsNullOrEmpty(edit.Password) ? "" : _cipher.Encrypt(edit.Password);
        profile.IsDraft = false;
        PrepareFile(profile);
        Save();
    }

    public string ReadPassword(Profile profile) {
        if (string.IsNullOrEmpty(profile.EncryptedPassword)) {
            return "";
        }

        return _cipher.Decrypt(profile.EncryptedPassword);
    }

    public void Delete(Profile profile) {
        _files.DeleteIfExists(profile.Filename);
        Profiles.Remove(profile);
        Save();
    }

    public void Save() => _store.Save(_config);

    public async Task<Process> ConnectAsync(Profile profile) {
        if (string.IsNullOrWhiteSpace(profile.Computer)) {
            throw new ProfileValidationException("Please enter a computer name.");
        }

        var path = PrepareFile(profile);
        return await _launcher.ConnectAsync(path);
    }

    public Task EditAsync(Profile profile) {
        var path = PrepareFile(profile);
        return _launcher.EditAsync(path);
    }

    private string PrepareFile(Profile profile) {
        string? hex = null;
        if (!string.IsNullOrEmpty(profile.EncryptedPassword)) {
            var plain = _cipher.Decrypt(profile.EncryptedPassword);
            if (!string.IsNullOrWhiteSpace(plain)) {
                hex = _protector.Protect(plain);
            }
        }

        return _files.Prepare(profile, new RdpTarget(profile.Computer, profile.Username, profile.Domain, hex));
    }
}
