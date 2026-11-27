# Stage 6 — Power features and release pipeline

> **For the implementer:** independent tasks, so pick by value. Task 6.1 (in-app RDP settings) is the highest value. Task 6.6 (release pipeline) should be done before the first public 2.x release, even if the rest waits.

**Goal:** Remove the need to open mstsc's own dialog for common settings, add convenience features, and automate releases.

**Branch:** one per task.

---

### Task 6.1: In-app RDP settings

Today "Options" opens `mstsc /edit`, which is clunky and easy to misuse (the README warns "click Save, don't click Connect"). Instead, show the common settings in the app and keep mstsc as an escape hatch.

**Core:**
- [ ] **Step 1:** `RdpSettings` model plus a mapping to and from `.rdp` keys, with tests for every key. Unknown keys are always preserved (the Stage 2 builder already guarantees this).

  | Section | Setting | `.rdp` key |
  |---|---|---|
  | Display | Full screen / window | `screen mode id:i:2/1` |
  | | Resolution (presets + custom) | `desktopwidth:i:`, `desktopheight:i:` |
  | | Use all monitors | `use multimon:i:` |
  | | Smart sizing | `smart sizing:i:` |
  | | Dynamic resolution | `dynamic resolution:i:` |
  | Local resources | Clipboard | `redirectclipboard:i:` |
  | | Drives (all / none) | `drivestoredirect:s:*` / empty |
  | | Printers | `redirectprinters:i:` |
  | | Audio playback | `audiomode:i:0/1/2` |
  | | Microphone | `audiocapturemode:i:` |
  | Advanced | Connect to admin session | `administrative session:i:` |
  | | RD Gateway host | `gatewayhostname:s:`, `gatewayusagemethod:i:` |
  | | Server authentication | `authentication level:i:` |

  Verify key names and values against Microsoft's "Supported RDP properties" docs during implementation.
- [ ] **Step 2:** `RdpFileService.ReadSettings` / `WriteSettings`.

**UI:**
- [ ] **Step 3:** The details pane gets `Expander` sections ("Display", "Local resources", "Advanced") below the credentials, using `ToggleSwitch` / `ComboBox` / `NumberBox`. They're part of the same dirty/save flow.
- [ ] **Step 4:** Keep "Open in Remote Desktop Connection…" as a link at the bottom. After it closes, re-read the settings so the UI reflects changes made there.
- [ ] **Step 5:** Commit: `feat: edit common RDP settings in-app`

### Task 6.2: Reachability indicator

- [ ] **Step 1:** Reuse `HostAddress` from Stage 2 (Task 2.4) to get the host and port (default 3389). No new parsing code.
- [ ] **Step 2 (Core):** `ReachabilityChecker.CheckAsync(address, timeout=1.5s)` uses a TCP connect (not ICMP, which is often blocked) and returns Reachable / Unreachable / Unknown.
- [ ] **Step 3 (UI):**
  - Check the selected profile on selection and all visible profiles on start and on a "Refresh" action.
  - Limit to 8 parallel checks.
  - Show a dot (green / grey) with the tooltip "Port 3389 reachable (23 ms)". Never block connecting.
  - The setting to disable it lives in Settings → General.
  - Skip profiles that use an RD Gateway, because a direct check is meaningless for them.
- [ ] **Step 4:** Commit: `feat: reachability indicator`

### Task 6.3: Import and export

- [ ] **Step 1 (Core tests):** `RdpImporter.Import(path)` reads `full address`, `username` (split `DOMAIN\user` into Domain + Username) and `domain`, and copies the file into `rdp-files/` (minus any `password 51:` line, since another user's or PC's DPAPI blob is useless). Use the file name as the default profile name.
- [ ] **Step 2 (UI):** Add "Import .rdp files…" (multi-select `FileOpenPicker`, which needs `InitializeWithWindow` with the HWND when unpackaged) and **drag-and-drop** `.rdp` files onto the window.
- [ ] **Step 3:** Export the selected profile as `.rdp` (without the password) via `FileSavePicker`.
- [ ] **Step 4:** Commit: `feat: import and export .rdp files`

### Task 6.4: System tray (optional)

- [ ] **Step 1:** Add the `H.NotifyIcon.WinUI` package. A setting "Minimize to tray / close to tray", default off.
- [ ] **Step 2:** The tray icon menu has Favorites and Recent (connect directly), Open RDP Portal, and Exit. Left click shows the window.
- [ ] **Step 3:** Commit: `feat: system tray icon`

### Task 6.5: Global hotkey (optional)

- [ ] **Step 1:** A setting to record a hotkey (default none; suggest Ctrl+Alt+R). Register it with `RegisterHotKey` P/Invoke on the main window's HWND and handle `WM_HOTKEY` via a subclassed window proc.
- [ ] **Step 2:** Pressing it shows and activates the window and focuses search, giving a launcher-like flow (hotkey → type → Enter).
- [ ] **Step 3:** Handle "already registered by another app" with a clear message.
- [ ] **Step 4:** Commit: `feat: global hotkey to open quick search`

### Task 6.6: Release pipeline

**Files:** `.github/workflows/release.yml`

- [ ] **Step 1:** On tag `v*`:
  - Run the Core tests.
  - Publish App for `win-x64` and `win-arm64` (self-contained, Release, trimmed if Task 6.7 is done).
  - Zip each as `RDP-Portal-<version>-<rid>.zip`.
  - Create a GitHub Release with auto-generated notes plus the upgrade instructions (copy `config.json` + `rdp-files/` from the old folder).
- [ ] **Step 2:** Version from the tag (`-p:Version=${GITHUB_REF_NAME#v}`).
- [ ] **Step 3 (optional):** Code signing. Unsigned exes trigger SmartScreen warnings. Options: Azure Trusted Signing or a purchased certificate. Decide based on cost and audience. Document the decision either way.
- [ ] **Step 4:** Commit: `ci: release workflow`

### Task 6.7: Size reduction (optional)

- [ ] **Step 1:** Measure the baseline published folder size.
- [ ] **Step 2:** Try `PublishTrimmed=true` (WinUI 3 + CsWinRT trimming support). Fix warnings, mainly in JSON (use a `JsonSerializerContext` source generator in Core, which is good practice anyway).
- [ ] **Step 3:** Try `PublishAot=true` (supported for WinUI 3 in recent Windows App SDK versions). Compare size, startup time and any broken features. Adopt it only if the full manual checklist passes.
- [ ] **Step 4:** Record the results in the PR, and commit the configuration that wins.

---

## Definition of done

- [ ] Common RDP settings are editable without opening mstsc, and settings made in mstsc are preserved.
- [ ] Tagging `v2.x.y` produces downloadable x64 and arm64 zips on GitHub Releases.
- [ ] README updated (features, screenshots, security, CLI, upgrade guide).
- [ ] Tag `v2.3.0`.
