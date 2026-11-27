# Stage 3 — WinUI 3 app with feature parity

> **For the implementer:** this stage needs Windows (Visual Studio 2022+ with the "WinUI application development" workload, or Rider). Use the latest **stable** Windows App SDK 1.x that supports .NET 10; check the release notes when starting. Each task ends with a manual check, listed in its steps.

**Goal:** Replace the WinForms UI with a Windows 11–style WinUI 3 app with the same features, then delete the WinForms project.

**Architecture:**
```
src/RdpPortal.App/
  App.xaml(.cs)                 composition root: creates Core services, single MainWindow
  MainWindow.xaml(.cs)          Mica backdrop, custom title bar, hosts MainPage
  Views/MainPage.xaml           two-pane layout: profile list | profile details
  Views/AboutDialog.xaml        ContentDialog
  ViewModels/MainViewModel.cs   profiles collection, selection, commands, settings
  ViewModels/ProfileEditorViewModel.cs  editable copy of a profile, IsDirty, Save/Discard
  Services/DialogService.cs     ContentDialog helpers (needs XamlRoot)
  Services/WindowStateService.cs remembers window size/position in config
  Assets/                       app icon (.ico + PNG), reuse Resources/icon.ico
```
MVVM via `CommunityToolkit.Mvvm` 8.x (`[ObservableProperty]`, `[RelayCommand]`). The view models depend only on `RdpPortal.Core`.

**Branch:** `stage-3-winui`

---

### Task 3.1: Create the WinUI 3 project (unpackaged, self-contained, portable)

- [ ] **Step 1:** Create from the "Blank App, Packaged (WinUI 3 in Desktop)" template as `src/RdpPortal.App`, then convert it to unpackaged:
  ```xml
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows10.0.19041.0</TargetFramework>
    <TargetPlatformMinVersion>10.0.17763.0</TargetPlatformMinVersion>
    <UseWinUI>true</UseWinUI>
    <WindowsPackageType>None</WindowsPackageType>
    <WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained>
    <SelfContained>true</SelfContained>
    <RuntimeIdentifiers>win-x64;win-arm64</RuntimeIdentifiers>
    <AssemblyName>RDP-Portal</AssemblyName>
    <ApplicationIcon>Assets\icon.ico</ApplicationIcon>
    <ApplicationManifest>app.manifest</ApplicationManifest>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  ```
  Remove `Package.appxmanifest` and the MSIX-related items.
- [ ] **Step 2:** Reference `RdpPortal.Core`, `Microsoft.WindowsAppSDK`, `Microsoft.Windows.SDK.BuildTools` and `CommunityToolkit.Mvvm`.
- [ ] **Step 3:** Verify: `dotnet publish src/RdpPortal.App -c Release -r win-x64` produces a folder that runs on a clean Windows 11 VM by double-clicking `RDP-Portal.exe`. Note the folder size in the PR.
- [ ] **Step 4:** Add the App project to CI. Upload the published folder as an artifact. If `dotnet publish` has XAML compiler problems on the runner, switch the step to `msbuild /restore /t:Publish` via `microsoft/setup-msbuild`.
- [ ] **Step 5:** Commit: `feat(app): scaffold unpackaged WinUI 3 app`

### Task 3.2: Window chrome — Mica, title bar, icon, size

**Files:** `MainWindow.xaml(.cs)`, `Services/WindowStateService.cs`

- [ ] **Step 1:** Set `SystemBackdrop = new MicaBackdrop()`, falling back to `DesktopAcrylicBackdrop` or a solid background where Mica isn't supported (Windows 10).
- [ ] **Step 2:** Turn on `ExtendsContentIntoTitleBar = true`. Use the app icon + "RDP Portal" as the drag region via `SetTitleBar(...)`, and reserve space in the title bar for the search box (Stage 5).
- [ ] **Step 3:** Call `AppWindow.SetIcon("Assets/icon.ico")`. Set the default size to about 960×600 and the minimum to about 720×480 (via `OverlappedPresenter`). The window is resizable and maximizable, unlike today.
- [ ] **Step 4:** Persist the window size and position in `config.json` (`"Window": {…}`) and restore them on start. Clamp the position to a visible monitor.
- [ ] **Step 5:** The theme follows the system (light/dark) automatically. Verify both.
- [ ] **Step 6:** Commit: `feat(app): Windows 11 window chrome`

### Task 3.3: View models (testable without UI)

**Files:** `ViewModels/*.cs`. Optionally move them to a `RdpPortal.Presentation` net10.0 library so they can be unit tested on Linux.

- [ ] **Step 1:** `MainViewModel`:
  - `ObservableCollection<ProfileItemViewModel> Profiles`, `SelectedProfile`, `Editor`.
  - Commands: `NewProfile`, `DeleteProfile`, `Connect`, `OpenMstscOptions`.
  - `KeepOpening` property.
- [ ] **Step 2:** `ProfileEditorViewModel`:
  - Fields: Name, Host, Port, Username, Password, Domain. Host and Port come from `HostAddress.Parse(profile.Computer)` and are saved with `HostAddress.Join` (Stage 2, Task 2.4). An empty Port means 3389.
  - `IsDirty` (any field differs from the saved profile), `CanConnect` (host not empty, port valid), `Save`, `Discard`.
  - `IsDraft` for a profile created with New and not yet saved (Stage 2, Task 2.7).
  - **No edit mode.** Fields are always editable; Save/Discard are visible only when `IsDirty`.
- [ ] **Step 3:** Switching selection while dirty asks the view (via `DialogService`): *Save / Don't save / Cancel*.
- [ ] **Step 4:** Connecting while dirty saves first.
- [ ] **Step 5 (tests):**
  - dirty tracking, `CanConnect`, and discard restores values
  - New selects the draft with the name field focused (via an event or flag), and pressing New again reselects the same draft
  - discarding a draft, or leaving it without typing anything, removes it with no prompt
  - Port: empty and `3389` save the same `Computer` string; `abc` or `70000` disables Save and shows a validation message
- [ ] **Step 6:** Commit: `feat(app): main and editor view models`

### Task 3.4: Main page layout

**Files:** `Views/MainPage.xaml`

Target layout:
```
┌───────────────────────┬──────────────────────────────────────┐
│ [+ New]          [⋯]  │  <Name>                  [▶ Connect] │
│ ───────────────────── │  <computer>                          │
│ 🖥 Prod-SQL-01         │  ──────────────────────────────────  │
│ 🖥 Jump host           │  Name       [                     ]  │
│ 🖥 NAS                 │  Computer   [               ] [3389] │
│                       │  User name  [                     ]  │
│                       │  Password   [•••••••••         👁 ]  │
│                       │  Domain     [                     ]  │
│                       │                                      │
│ ☐ Keep RDP Portal open│  [Advanced options in mstsc…]        │
│                       │              [Discard] [Save]        │
└───────────────────────┴──────────────────────────────────────┘
```

- [ ] **Step 1:** Left pane, a `ListView`:
  - The item template has an icon (`FontIcon` glyph `&#xE7F4;` or the app icon) plus the name, and the computer in secondary text.
  - Double-click or Enter connects.
  - Context menu (`MenuFlyout`): Connect, Delete.
- [ ] **Step 2:** Right pane:
  - Header with the name (`TitleTextBlockStyle`) and computer, and an accent-styled Connect button.
  - A form using `TextBox` / `PasswordBox` (`PasswordRevealMode="Peek"`) with `Header` labels.
  - Next to the computer field, a narrow port `TextBox` with placeholder text `3389`. Use a `TextBox` with numeric validation rather than `NumberBox`, so "empty" stays distinct from a value.
  - Give every interactive element an `AutomationProperties.AutomationId` (`ProfileList`, `NameBox`, `HostBox`, `PortBox`, `UserBox`, `PasswordBox`, `DomainBox`, `ConnectButton`, `SaveButton`, `DiscardButton`, `NewButton`, `DeleteButton`, `OptionsButton`, `KeepOpenToggle`). The end-to-end tests in Task 3.7 depend on these.
- [ ] **Step 3:** Use an empty-state placeholder when there are no profiles ("Add your first connection" + button), replacing today's auto-created "<New Profile>". The draft from New shows in the list in italics as "New connection" until it's saved.
- [ ] **Step 4:** Make it responsive: below about 720 px wide, collapse to a single pane (list → details with a back button) using `VisualStateManager` + `AdaptiveTrigger`.
- [ ] **Step 5:** Commit: `feat(app): two-pane main page`

### Task 3.5: Dialogs and feedback

- [ ] **Step 1:** Confirm deletes with a `ContentDialog`: "Delete 'Prod-SQL-01'?" with the primary button "Delete" (`DefaultButton=Close`).
- [ ] **Step 2:** Show errors (mstsc failed to start, config save failed) in an `InfoBar` at the top of the details pane, not as modal message boxes.
- [ ] **Step 3:** About as a `ContentDialog`: app name, version (from the assembly informational version), a link to the GitHub repo (`HyperlinkButton`), and credits (the Flaticon attribution from the README).
- [ ] **Step 4:** "Keep RDP Portal open": a toggle at the bottom of the left pane (it moves to Settings in Stage 5).
- [ ] **Step 5:** Commit: `feat(app): dialogs, info bar and about`

### Task 3.6: Keyboard and accessibility basics

- [ ] **Step 1:** Add `KeyboardAccelerator`s:
  - Ctrl+N new, Del delete (when the list has focus), Ctrl+S save, Esc discard, Enter connect (list).
  - F1 About is optional.
- [ ] **Step 2:** Set a logical tab order. Every input has a `Header` (read by Narrator) and every icon button has `ToolTipService.ToolTip` + `AutomationProperties.Name`.
- [ ] **Step 3:** Commit: `feat(app): keyboard shortcuts and accessibility`

### Task 3.7: End-to-end tests against the real exe

Automated tests that launch the published `RDP-Portal.exe`, drive its real UI, and check both what's on screen and what gets written to disk. (Idea taken from upstream's `golang` branch, which does this over WebView2's devtools protocol. A native app uses Windows UI Automation instead.)

**Files:** `tests/RdpPortal.E2E/` (xUnit + `FlaUI.UIA3`, `net10.0-windows`), `tests/RdpPortal.E2E/FakeMstsc/` (a tiny console app).

- [ ] **Step 1:** `FakeMstsc.exe` appends its command line to `mstsc-calls.log` next to itself and exits with code 0. The fixture sets `RDP_PORTAL_MSTSC` to its path (see Stage 2, Task 2.6).
- [ ] **Step 2:** The test fixture, per test:
  - Copies the published app folder into a fresh temp folder, optionally with a seeded `config.json` and `rdp-files/` (reuse the v1.0.4 fixture from Stage 2).
  - Launches it with a **different working directory**, to keep the portable-path fix covered.
  - Attaches FlaUI and finds elements by the AutomationIds from Task 3.4.
  - Kills the process and deletes the folder afterwards.
- [ ] **Step 3:** Scenarios:
  - **First run:** empty folder → empty state shown; `config.json` and `rdp-files/` created.
  - **Legacy data:** the v1.0.4 fixture loads every profile, and the blank `"<New Profile>"` row is gone after the first save.
  - **New + save:** New → type host, user, password → Save. `config.json` has exactly one new profile, and its `.rdp` has `full address:s:<host>`, `username:s:`, and a `password 51:b:` line.
  - **Draft not persisted:** New → toggle "Keep open" → close the app. `config.json` contains no empty profile.
  - **Port:** port `3390` → `.rdp` has `full address:s:host:3390`. Port cleared → back to `full address:s:host`.
  - **Connect:** `mstsc-calls.log` contains the quoted `.rdp` path. With Keep open off, the app process exits.
  - **Options:** the log contains `/edit "<path>"`, and Options is disabled while it runs.
  - **Delete:** after confirming, the profile and its `.rdp` file are both gone.
- [ ] **Step 4:** Add an E2E job to CI after publish. GitHub's Windows runners have an interactive desktop, which UI Automation needs. If it turns out flaky there, keep the job but mark it `continue-on-error` and run it locally before each release.
- [ ] **Step 5:** Commit: `test: end-to-end UI tests with FlaUI and a fake mstsc`

### Task 3.8: Parity check and remove WinForms

- [ ] **Step 1:** Parity checklist against v1.2.0 using a **copy of real data**:
  - [ ] existing profiles listed
  - [ ] create / edit / save
  - [ ] passwords decrypt and connect without a prompt
  - [ ] Options opens `mstsc /edit` and its settings survive the next connect
  - [ ] delete removes the `.rdp`
  - [ ] the Keep-open off/on behaviour
  - [ ] runs from any working directory
  - [ ] works on 100% / 150% / 200% DPI and with two monitors
- [ ] **Step 2:** `git rm -r src/RdpPortal.WinForms`. Remove it from the sln and CI, and delete the root `Resources/banner.png` (no banner in the new design) and `extra/` if unused. Keep the icon.
- [ ] **Step 3:** Update the README screenshot and the "Development" section (WinUI 3, Windows App SDK, how to publish).
- [ ] **Step 4:** Commit: `feat!: replace WinForms UI with WinUI 3`

---

## Definition of done

- [ ] The parity checklist is fully ticked.
- [ ] The end-to-end suite (Task 3.7) passes locally and in CI.
- [ ] The published zip runs on a clean Windows 11 machine (and Windows 10 22H2, with no Mica).
- [ ] PR merged; tag `v2.0.0`. Release notes say "distributed as a folder/zip, extract and run `RDP-Portal.exe`; copy your old `config.json` and `rdp-files/` into it".
