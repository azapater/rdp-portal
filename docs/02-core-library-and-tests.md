# Stage 2 — Extract `RdpPortal.Core` and add tests

> **For the implementer:** TDD. For each Core task: write the failing test, run it, implement, run it, commit. Core and its tests must build and run with `dotnet test` on Linux (Windows-only tests are skipped there).

**Goal:** Move all non-UI logic out of the WinForms forms into a UI-agnostic class library with unit tests, so Stage 3 only has to build a new UI on top.

**Architecture:**
```
src/RdpPortal.Core/            net10.0
  Models/Profile.cs            plain data (no file I/O, no crypto)
  Models/PortalConfig.cs       Profiles + settings
  Models/HostAddress.cs        split/join "host[:port]" for the separate port field
  Storage/IConfigStore.cs      Load / Save
  Storage/JsonConfigStore.cs   System.Text.Json, same JSON shape as v1.0.4, backups
  Storage/PortalPaths.cs       base dir, config path, rdp dir (injectable for tests)
  Rdp/RdpFileBuilder.cs        pure function: existing lines + profile → new lines
  Rdp/IRdpPasswordProtector.cs
  Rdp/DpapiRdpPasswordProtector.cs   [SupportedOSPlatform("windows")], code from Mstscpw.cs
  Rdp/RdpFileService.cs        ensures file exists, reads/writes via RdpFileBuilder
  Launch/IMstscLauncher.cs     Task<Process> ConnectAsync(path), Task EditAsync(path)
  Launch/MstscLauncher.cs
  Security/IPasswordCipher.cs  encrypt/decrypt the password stored in config.json
  Security/LegacyDesCipher.cs  code from StringUtil.cs (read-compat only after Stage 4)
  Services/ProfileService.cs   add / update / delete / duplicate / connect orchestration
src/RdpPortal.WinForms/        the existing UI, moved, referencing Core
tests/RdpPortal.Core.Tests/    xUnit
```

**Tech stack:** .NET 10, xUnit, System.Text.Json. Newtonsoft.Json is removed at the end of the stage.

**Branch:** `stage-2-core`

---

### Task 2.1: Solution restructure

- [x] **Step 1:** `git mv` the existing project into `src/RdpPortal.WinForms/` and rename the csproj to `RdpPortal.WinForms.csproj`. Keep `AssemblyName` = `RDP-Portal`.
- [x] **Step 2:** `dotnet new classlib -n RdpPortal.Core -o src/RdpPortal.Core -f net10.0` and `dotnet new xunit -n RdpPortal.Core.Tests -o tests/RdpPortal.Core.Tests -f net10.0`. Add the project references.
- [x] **Step 3:** Create `RdpPortal.sln` at the root with all three projects, and delete the old `rdp-portal.sln`.
- [x] **Step 4:** Add `Directory.Build.props` with shared settings (`Nullable`, `LangVersion latest`, `TreatWarningsAsErrors` for Core only).
- [x] **Step 5:** Update CI to `dotnet test` the test project and publish the WinForms project.
- [x] **Step 6:** Commit: `build: split into Core, WinForms and test projects`

### Task 2.2: Config store with backward-compatible JSON

**Test fixture:** `tests/RdpPortal.Core.Tests/Fixtures/config-v1.0.4.json`, a hand-written file in the exact v1.0.4 shape (see roadmap), including a `"<New Profile>"` name, a profile with `null` Domain, and one with `EncryptedPassword: ""`.

- [x] **Step 1 (tests):**
  - `Load_v104_config_reads_all_profiles`
  - `Load_missing_file_returns_empty_config_and_creates_dirs`
  - `Save_then_Load_roundtrips`
  - `Save_preserves_unknown_json_properties`: use `[JsonExtensionData]` so newer or older versions don't drop fields.
  - `Save_writes_atomically`: write a temp file, then `File.Replace`/`Move`.
  - `Corrupt_json_throws_ConfigLoadException_and_does_not_overwrite`. Today a parse failure followed by a save can wipe your profiles.
  - `Load_drops_empty_placeholder_rows`. v1.0.4 auto-adds a blank `"<New Profile>"` and persists it whenever the config is saved (for example when toggling "Keep opening"). A profile is a placeholder when Name is empty or `"<New Profile>"` **and** Computer, Username, Domain, EncryptedPassword and Filename are all empty. Anything with real data is kept, even if unnamed.
  - `Save_never_writes_placeholder_rows`.
- [x] **Step 2:** Implement `PortalPaths` (ctor takes a base dir; default `AppContext.BaseDirectory`) and `JsonConfigStore` with `JsonSerializerOptions { WriteIndented = true }` and PascalCase (the default), matching Newtonsoft's output.
- [x] **Step 3:** `Profile.Name` becomes a plain property. The UI shows "New profile" when it's empty. While loading, map a stored `"<New Profile>"` to `""`.
- [x] **Step 4:** Commit: `feat(core): JSON config store compatible with v1.0.4`

### Task 2.3: `.rdp` file builder (pure, fully tested)

Port the logic of `Profile.PrepareRdpFile` into `RdpFileBuilder.Build(IReadOnlyList<string> existingLines, RdpTarget target, ScreenBounds screen, bool isNewFile)`, where `RdpTarget` = computer, username, domain, encryptedPasswordHex.

- [x] **Step 1 (tests):**
  - Managed keys are stripped and re-added once (`full address:`, `username:`, `password 51:`, `domain:`, `winposstr`).
  - Unknown lines are preserved in order (user settings from `mstsc /edit`).
  - Empty or null fields don't emit lines.
  - A new file gets the defaults (1280×720, `screen mode id:i:1`, `authentication level:i:0`, `prompt for credentials:i:0`, `promptcredentialonce:i:0`, `use multimon:i:0`).
  - `winposstr` is centred on the given screen, using `desktopwidth`/`desktopheight` from the file when present.
  - Malformed `desktopwidth:i:abc` falls back to the default.
  - Lines starting with `password` but not followed by ` 51:` are still stripped (matches current behaviour).
- [x] **Step 2:** Implement. No file I/O in the builder.
- [x] **Step 3:** `RdpFileService` handles creating the file in `rdp-files/` with a random name (`RandomNumberGenerator.GetString`), and reading and writing the file. **Encoding:** mstsc saves `.rdp` files as UTF-16 LE with a BOM (for example after `/edit`), while the current code rewrites them as UTF-8 via `StreamWriter`. mstsc accepts both today. Read with BOM detection and **write back in the encoding the file had**; for new files, keep today's behaviour unless testing shows a reason to change. Add a test for this.
- [x] **Step 4:** Commit: `feat(core): pure .rdp file builder with tests`

### Task 2.4: Host address and port

The UI (Stage 3) edits the hostname and port as separate fields. Storage doesn't change: `config.json` keeps a single `Computer` string and the `.rdp` keeps `full address:s:host[:port]`, so old versions and existing files are unaffected. (Idea taken from upstream's `golang` branch.)

- [x] **Step 1 (tests):** `HostAddress.Parse` → `(Host, Port?)`:
  - `"server"` → (`server`, null)
  - `"server:3390"` → (`server`, 3390)
  - `"10.0.0.5"`, `"10.0.0.5:3390"`
  - `"[fe80::1]:3390"` → (`fe80::1`, 3390); a bare IPv6 address `"fe80::1"` → no port
  - Surrounding whitespace is trimmed; an invalid or out-of-range port (`"x:abc"`, `"x:70000"`) is a validation error, not an exception
- [x] **Step 2 (tests):** `HostAddress.Join(host, port)`:
  - Omits the port when it's empty **or 3389**, so saving an untouched profile produces byte-identical `.rdp` output
  - Brackets IPv6 when a port is present
  - Round-trip: `Join(Parse(x))` equals `x` for every valid input above that has no explicit `:3389`
- [x] **Step 3:** Implement. `Port` is `int?`; the default is the constant `HostAddress.DefaultPort = 3389`. Stage 6's reachability check reuses this.
- [x] **Step 4:** Commit: `feat(core): host address parsing with separate port`

### Task 2.5: Password protectors

- [x] **Step 1:** `IRdpPasswordProtector.Protect(string) → hex`. Move the P/Invoke from `Mstscpw.cs` into `DpapiRdpPasswordProtector`, modernized with `[LibraryImport]` and `SafeHandle`/`try/finally`, keeping the `"psw"` description and `CRYPTPROTECT_UI_FORBIDDEN`. Test (Windows-only): the output, unhex'd, decrypts with `ProtectedData.Unprotect` back to the input.
- [x] **Step 2:** `IPasswordCipher` + `LegacyDesCipher` (code from `StringUtil.cs`). Tests (Windows-only, because DES may be disabled in Linux OpenSSL 3): decrypt a known ciphertext produced by v1.0.4. Generate it once on Windows and store it in the fixture. Also test that encrypt→decrypt round-trips.
- [x] **Step 3:** Mark Windows-only tests with a custom `[WindowsFact]` attribute that skips on other OSes.
- [x] **Step 4:** Commit: `feat(core): DPAPI rdp password protector and legacy cipher`

### Task 2.6: mstsc launcher

- [x] **Step 1:** `MstscLauncher.ConnectAsync(path)` starts `mstsc.exe "<path>"` and returns the `Process` so callers can track sessions (used in Stage 5). `EditAsync(path)` runs `mstsc.exe /edit "<path>"` and awaits `WaitForExitAsync`.
- [x] **Step 1b:** The mstsc executable path comes from `LauncherOptions.MstscPath` (default `mstsc.exe`). The app sets it from the `RDP_PORTAL_MSTSC` environment variable when that's present. The end-to-end tests (Stage 3, Task 3.7) use this to substitute a fake mstsc that records its arguments, so **Connect and Options can be tested end to end**, which upstream's Go branch can't do.
- [x] **Step 2:** Tests through an `IProcessRunner` abstraction: assert the exact file name and quoted arguments.
- [x] **Step 3:** Commit: `feat(core): async mstsc launcher`

### Task 2.7: ProfileService

- [x] **Step 1 (tests):**
  - `Add` creates an **unsaved draft**. It appears in `Profiles` but isn't written to `config.json` until `Update` gives it real data. Calling `Add` again while a draft exists returns the same draft instead of stacking blank rows.
  - `Discard` on a draft removes it from `Profiles`; saving any other change never persists the draft.
  - `Update` saves the config and regenerates the `.rdp`.
  - `Delete` removes the profile and its `.rdp` file, and tolerates a missing file.
  - `Connect` validates that a computer is set, then prepares the `.rdp` and launches it.
  - `Connect` with no password does not write a `password 51:` line.
- [x] **Step 2:** Implement with constructor-injected store, rdp service, protector, cipher and launcher. Expose `ObservableCollection<Profile>` or events. Keep it simple; the view models in Stage 3 wrap it.
- [x] **Step 3:** Commit: `feat(core): profile service`

### Task 2.8: Rewire WinForms onto Core and remove old code

- [x] **Step 1:** `MainForm` creates the services in `Program.Main` (manual composition, no DI container needed yet) and calls `ProfileService` only.
- [x] **Step 2:** Delete `src/Config.cs`, `src/Profile.cs` (logic), `src/Mstscpw.cs`, `src/StringUtil.cs`, `src/RdpFile.cs` from the WinForms project. Remove the Newtonsoft.Json package.
- [ ] **Step 3:** Manual regression test on Windows with a copy of real v1.0.4 data: list, edit, save, connect, options, delete.
- [x] **Step 4:** Commit: `refactor: WinForms UI uses RdpPortal.Core`

---

## Definition of done

- [ ] `dotnet test` passes on Linux (Windows-only tests skipped) and on CI (all tests run).
- [ ] WinForms behaves exactly like Stage 1 with real data.
- [x] No logic left in `MainForm.cs` beyond binding and calling services.
- [ ] PR merged; tag `v1.2.0`.
