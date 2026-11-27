# RDP Portal modernization — Roadmap

> Status: **planned**. Each stage has its own plan in this folder. Do them in order; every stage ends with a working, releasable app.

## Goal

Turn RDP Portal from a .NET Framework 4.7.2 WinForms app into a Windows 11–native **WinUI 3** app on **.NET 10 (LTS)**, while:

- keeping it **portable** (a folder you can copy/back up, config stored next to the exe),
- keeping **existing `config.json` and `rdp-files/` working** (no lost profiles),
- fixing the **insecure password storage** (DES with a key hardcoded in public source),
- adding the everyday features that make a connection manager pleasant (search, groups, jump list, CLI, …).

## Target architecture

```
rdp-portal/
├─ RdpPortal.sln
├─ src/
│  ├─ RdpPortal.Core/          net10.0 class library — models, config store, .rdp builder,
│  │                           mstsc launcher, crypto/vault. No UI references.
│  ├─ RdpPortal.App/           net10.0-windows WinUI 3 app (unpackaged, self-contained)
│  └─ RdpPortal.WinForms/      the legacy UI, kept only until Stage 3 reaches parity
├─ tests/
│  ├─ RdpPortal.Core.Tests/    xUnit tests for Core (most run on Linux too)
│  └─ RdpPortal.E2E/           FlaUI tests driving the real exe, with a fake mstsc (Windows only)
├─ docs/                       these plans
└─ .github/workflows/          CI on windows-latest
```

- **MVVM** with `CommunityToolkit.Mvvm` (source-generated `ObservableProperty` / `RelayCommand`).
- **System.Text.Json** replaces Newtonsoft.Json, but reads/writes the same JSON shape.
- **Distribution:** unpackaged (`WindowsPackageType=None`), self-contained Windows App SDK, shipped as a zip (`win-x64`, optionally `win-arm64`). This is a folder, not a single exe; that is the accepted trade-off for WinUI 3.

## Stages

| # | Plan | Outcome | Depends on |
|---|------|---------|------------|
| 1 | [01-modernize-build-and-fixes.md](01-modernize-build-and-fixes.md) | Same WinForms UI, on .NET 10, SDK-style project, known bugs fixed, UI no longer freezes, CI builds on GitHub | — |
| 2 | [02-core-library-and-tests.md](02-core-library-and-tests.md) | All logic in `RdpPortal.Core` with unit tests; UI is a thin shell | 1 |
| 3 | [03-winui3-app-parity.md](03-winui3-app-parity.md) | New WinUI 3 app (Mica, two-pane, dark mode) with feature parity; WinForms removed | 2 |
| 4 | [04-secure-password-vault.md](04-secure-password-vault.md) | Master-password vault (AES-GCM + PBKDF2), automatic migration from legacy DES | 2 (UI parts need 3) |
| 5 | [05-everyday-ux-features.md](05-everyday-ux-features.md) | Search, groups, favorites/recent, duplicate, shortcuts, CLI, jump list, parallel sessions | 3 |
| 6 | [06-power-features-and-release.md](06-power-features-and-release.md) | In-app RDP settings, reachability, import/export, tray, release pipeline | 3, 5 |

Stage 4 can be done before or after Stage 3. Doing its Core part right after Stage 2 is recommended because it is the most important fix.

## Upstream's `golang` branch

The original author started a Go rewrite (Wails v3 + Vue, web UI in WebView2, unmerged as of 2026-11-24). It keeps the old look and the DES storage, so this fork stays on .NET with a **native** WinUI 3 UI and will diverge from upstream. Three ideas from it are adopted:

1. **A separate port field** that only writes `:port` when it isn't 3389 (Stage 2 Task 2.4, Stage 3 Task 3.3).
2. **Never saving empty "new profile" rows**, and cleaning up the ones v1.0.4 saved (Stage 2 Tasks 2.2 and 2.7).
3. **End-to-end tests against the real exe** that check the files written to disk (Stage 3 Task 3.7). Here they use UI Automation plus a fake mstsc, so Connect and Options are covered too.

## Ground rules for every stage

1. **One branch and one PR per stage** (`stage-1-modernize`, `stage-2-core`, …). `master` is always releasable.
2. **Backward compatibility of user data.** Any change to `config.json` must:
   - read the previous format,
   - write a backup (`config.json.bak-<timestamp>`) before the first migrating save,
   - be covered by a test using a fixture copied from the current format.
3. **Never write plaintext passwords to disk.** The `.rdp` files keep using DPAPI (`password 51:b:`), the same as mstsc.exe.
4. **TDD for Core:** write the failing test, make it pass, commit. UI work is verified with the manual checklist in each plan.
5. **Small commits** with the messages given in each task.

## Development environment

| Task | Where |
|------|-------|
| `RdpPortal.Core` + tests | Anywhere with the .NET 10 SDK, **including the Linux dev box**. Windows-only tests (DPAPI, legacy DES) are marked so they are skipped elsewhere. |
| WinForms / WinUI 3 build & run | **Windows 10 1809+/Windows 11** with the .NET 10 SDK and Visual Studio 2022+ ("WinUI application development" workload) or Rider. |
| CI | GitHub Actions `windows-latest` (added in Stage 1), so every push gets a downloadable build even when working from Linux. |

## Current-state facts the plans rely on

- `config.json` shape (Newtonsoft, default PascalCase):
  ```json
  {
    "Profiles": [
      { "Name": "…", "Filename": "rdp-files\\ABCD1234.rdp", "Computer": "…",
        "Username": "…", "EncryptedPassword": "<base64 DES>", "Domain": "…" }
    ],
    "KeepOpening": true
  }
  ```
  `Name` may literally be `"<New Profile>"`, because the getter returns that for empty names and it gets serialized.
- `EncryptedPassword` = DES (key/IV hardcoded in `src/StringUtil.cs`) over UTF-16 text, base64.
- The `.rdp` password is DPAPI (`CryptProtectData`, description `"psw"`), hex-encoded, in `password 51:b:` (`src/Mstscpw.cs`).
- The `.rdp` file is regenerated before every connect: managed keys are stripped (`full address:`, `username:`, `password`, `domain:`, `winposstr`), other lines are preserved, and new files get sensible defaults (`src/Profile.cs`).
- Paths are relative to the **working directory** (bug, fixed in Stage 1).

## Out of scope

- Embedding RDP sessions inside the app (tabs / ActiveX MsRdpClient). This is a different product, and the README's promise is "same experience as mstsc".
- MSIX / Microsoft Store packaging. It could be added later; it conflicts with "portable folder".

## Risks

| Risk | Mitigation |
|------|------------|
| WinUI 3 unpackaged output is large (≈ tens of MB to 100+ MB) | Trimming, then optional Native AOT in Stage 6. Accept a zip-a-folder distribution. |
| Some WinRT APIs need package identity (e.g. `Windows.UI.StartScreen.JumpList`) | Stage 5 uses the Win32 `ICustomDestinationList` COM API for jump lists. A spike task is included. |
| Users forget the new master password | Clear warnings, an explicit "export unencrypted backup" option, and the vault being opt-in during migration with an explicit choice. |
| DES may be unavailable on Linux OpenSSL 3 | Legacy-DES tests are Windows-only. |
| WinUI 3 + `dotnet build` quirks in CI | Fall back to `msbuild` via `microsoft/setup-msbuild` if needed. |
