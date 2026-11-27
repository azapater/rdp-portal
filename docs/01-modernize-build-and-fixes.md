# Stage 1 — Modernize build to .NET 10 and fix known bugs

> **For the implementer:** work task by task, tick the checkboxes, and commit after each task. The UI stays WinForms in this stage; the user should notice only fixes.

**Goal:** Build the existing app on .NET 10 with an SDK-style project, remove dead tooling, fix the known bugs, stop the UI freezing during RDP sessions, and get CI producing builds.

**Architecture:** No structural changes. Same files, same UI. The project file is rewritten; `Config`/`Profile`/`MainForm` get targeted fixes.

**Tech stack:** .NET 10 SDK, `net10.0-windows`, WinForms, Newtonsoft.Json (kept for now; replaced in Stage 2), GitHub Actions.

**Branch:** `stage-1-modernize`

---

### Task 1.1: SDK-style project on .NET 10

**Files:**
- Replace: `rdp-portal.csproj`
- Delete: `packages.config`, `FodyWeavers.xml`, `FodyWeavers.xsd`, `Properties/AssemblyInfo.cs`, `App.config`
- Modify: `rdp-portal.sln` (project type GUID → SDK-style `9A19103F-16F7-4668-BE54-9A1E7A4F7556`), `.gitignore` (add `bin/`, `obj/`, `publish/`, `*.user`)
- Delete from repo: `rdp-portal.sln.DotSettings.user` (per-user file; add `*.DotSettings.user` to `.gitignore`)

- [x] **Step 1:** Write the new `rdp-portal.csproj`:
  ```xml
  <Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup>
      <OutputType>WinExe</OutputType>
      <TargetFramework>net10.0-windows</TargetFramework>
      <UseWindowsForms>true</UseWindowsForms>
      <RootNamespace>RDP_Portal</RootNamespace>
      <AssemblyName>RDP-Portal</AssemblyName>
      <Nullable>enable</Nullable>
      <ImplicitUsings>disable</ImplicitUsings>
      <ApplicationIcon>Resources\icon.ico</ApplicationIcon>
      <ApplicationManifest>app.manifest</ApplicationManifest>
      <ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>
      <Version>1.1.0</Version>
      <Product>RDP Portal</Product>
      <!-- Portable single exe (replaces Costura.Fody) -->
      <RuntimeIdentifier>win-x64</RuntimeIdentifier>
      <SelfContained>true</SelfContained>
      <PublishSingleFile>true</PublishSingleFile>
      <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
      <EnableWindowsTargeting>true</EnableWindowsTargeting>
    </PropertyGroup>
    <ItemGroup>
      <PackageReference Include="Newtonsoft.Json" Version="13.*" />
    </ItemGroup>
  </Project>
  ```
  Notes:
  - **Strong-name signing is removed.** `..\visual-studio-sign-key.snk` is not in the repo, so nobody else can build it, and strong naming has no benefit for an exe.
  - `EnableWindowsTargeting` lets the project at least compile on Linux.
  - Check that `Properties/Resources.resx` / `Resources.Designer.cs` still generate (`rdp_portal.Properties.Resources.icon` is used by `MainForm.listBox_DrawItem`) and that `Properties/Settings.*` is either still used or deleted.
- [x] **Step 2:** Remove the `<dpiAware>`/`<dpiAwareness>` elements from `app.manifest`. .NET 10 WinForms uses `ApplicationHighDpiMode` and warns (WFAC010) about manifest DPI settings. Keep the `supportedOS` entries.
- [x] **Step 3:** Make `About` read the version from `Assembly.GetEntryAssembly()!.GetName().Version` or `AssemblyInformationalVersionAttribute`. `Assembly.Location` is empty in single-file apps, so the current `FileVersionInfo.GetVersionInfo(assembly.Location)` breaks.
- [x] **Step 4:** Verify:
  - `dotnet build` succeeds (Linux: compile only).
  - On Windows, `dotnet publish -c Release` produces a single `RDP-Portal.exe`.
- [x] **Step 5:** Commit: `build: migrate to SDK-style project targeting .NET 10`

### Task 1.2: Store data next to the exe, not in the working directory

**Files:** Modify `src/Config.cs`, `src/Profile.cs`

- [x] **Step 1:** In `Config`, add `public static string BaseDir => AppContext.BaseDirectory;` and build `filename` / `rdpDir` with `Path.Combine(BaseDir, …)`.
- [x] **Step 2:** Keep `Profile.Filename` stored **relative** in JSON (`rdp-files\XXXX.rdp`) so the folder stays portable. Resolve it with `Path.Combine(Config.BaseDir, Filename)` when reading or writing the file and when passing it to mstsc. Existing configs already contain relative paths, so no migration is needed.
- [x] **Step 3:** Quote the path in mstsc arguments (`$"\"{fullPath}\""`). Today a folder with spaces breaks `/edit`.
- [ ] **Step 4:** Manual test on Windows: launch from a shortcut whose "Start in" is a different folder. The existing profiles must still appear.
- [x] **Step 5:** Commit: `fix: resolve config and rdp files relative to the exe`

### Task 1.3: Fix validation and null-handling bugs

**Files:** Modify `src/MainForm.cs`, `src/Profile.cs`

- [x] **Step 1:** `MainForm.buttonConnect_Click` checks `Computer` twice. Validate only `Computer`, because an empty username is legitimate (mstsc prompts). Show `"Please enter a computer name."`.
- [x] **Step 2:** In `Profile.PrepareRdpFile`, replace `!= ""` checks with `!string.IsNullOrWhiteSpace(...)` for Computer/Username/Password/Domain. This stops empty `username:s:` / `full address:s:` lines being written for null fields.
- [x] **Step 3:** `Profile.Password` getter: treat `null` like `""` (old configs may lack the field).
- [x] **Step 4:** `buttonDelete_Click` / `buttonOptions` / `buttonConnect`: do nothing if `listBox.SelectedItem` is null.
- [x] **Step 5:** Replace empty `catch (Exception ex) {}` blocks:
  - The width/height parse becomes `int.TryParse`.
  - A failed delete is shown in a message box.
- [x] **Step 6:** Commit: `fix: input validation and null handling in profiles`

### Task 1.4: Don't block the UI while a session is open

**Files:** Modify `src/MainForm.cs`

- [x] **Step 1:** Make `buttonConnect_Click` `async void`:
  - Start mstsc.
  - If `KeepOpening` is false, close the window **immediately after a successful start**. There's no reason to wait for the session to end.
  - If true, don't wait at all, so the user can start more connections.
- [x] **Step 2:** `buttonMoreOptions_Click` (mstsc `/edit`): use `await process.WaitForExitAsync()` so the UI stays responsive, and keep `buttonOptions` disabled until it exits. Re-read nothing; the next connect regenerates managed keys anyway.
- [x] **Step 3:** Show errors with `ex.Message`, not `ex.ToString()`.
- [ ] **Step 4:** Manual test: with "Keep opening" on, connect to two hosts back to back. The window stays responsive.
- [x] **Step 5:** Commit: `fix: launch mstsc without blocking the UI thread`

### Task 1.5: Small modern-.NET adjustments

**Files:** Modify `src/About.cs`, `src/Profile.cs`, `src/StringUtil.cs`

- [x] **Step 1:** `About.linkLabel1_LinkClicked`: `Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })`. On .NET Core+ the old call throws.
- [x] **Step 2:** `Profile` window position: use `Screen.FromPoint(Cursor.Position)` (or the main form's screen) instead of `Screen.PrimaryScreen`, so mstsc opens on the monitor you're working on.
- [x] **Step 3:** `StringUtil.GenerateName`: use `Random.Shared`.
- [x] **Step 4:** Leave the DES code as is (Stage 4 replaces it), but add `// LEGACY: insecure, see docs/04-secure-password-vault.md`.
- [x] **Step 5:** Commit: `chore: modern .NET API adjustments`

### Task 1.6: CI on GitHub Actions

**Files:** Create `.github/workflows/build.yml`

- [x] **Step 1:**
  ```yaml
  name: build
  on: [push, pull_request]
  jobs:
    build:
      runs-on: windows-latest
      steps:
        - uses: actions/checkout@v4
        - uses: actions/setup-dotnet@v4
          with: { dotnet-version: '10.0.x' }
        - run: dotnet publish rdp-portal.csproj -c Release -o publish
        - uses: actions/upload-artifact@v4
          with: { name: RDP-Portal-win-x64, path: publish/ }
  ```
- [ ] **Step 2:** Push the branch and confirm the run is green and the artifact downloads and runs.
- [x] **Step 3:** Commit: `ci: build and publish on windows-latest`

### Task 1.7: Update README "Development" section

- [x] Replace ".NET Framework 4.7.2 / Rider" with ".NET 10 SDK; `dotnet publish -c Release`". Link `docs/00-roadmap.md`.
- [x] Commit: `docs: update development instructions`

---

## Definition of done

- [ ] CI green; the published exe runs on a clean Windows 11 machine without .NET installed.
- [ ] An **existing `config.json` + `rdp-files/` from v1.0.4** loads, connects and saves correctly. Test with a copy of your real data.
- [ ] Launching from a different working directory still finds the config.
- [ ] Connect does not freeze the window; with "Keep opening" off, the portal closes as soon as mstsc starts.
- [ ] PR `stage-1-modernize` → `master` merged; tag `v1.1.0`.
