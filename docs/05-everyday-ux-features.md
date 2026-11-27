# Stage 5 — Everyday UX features

> **For the implementer:** each task is an independent feature, so they can go in separate small PRs. Model and logic changes go in Core with tests first; then the UI.

**Goal:** Make daily use fast: find any connection in a keystroke, organize them, open several at once, and start connections from outside the app (taskbar, Start, scripts).

**Config additions** (all optional fields, older versions ignore them):
`Profile.Group` (string), `Profile.IsFavorite` (bool), `Profile.LastConnectedUtc` (DateTime?), `Profile.ConnectCount` (int), `Settings.SortMode`, `Settings.KeepOpening` (moved from the root, still read from the root for compatibility).

**Branch:** one branch per task, e.g. `stage-5-search`.

---

### Task 5.1: Search

- [ ] **Step 1 (Core tests):** `ProfileFilter.Matches(profile, query)`:
  - case-insensitive
  - matches name, computer, username, domain and group
  - multiple words must all match
  - an empty query matches everything
- [ ] **Step 2 (UI):**
  - An `AutoSuggestBox` in the title bar (reserved in Stage 3) filters the list live.
  - Suggestions show the top matches, and choosing one selects it. Enter on the box connects to the top match.
  - **Ctrl+F** and **Ctrl+E** focus the box, and Esc clears it.
- [ ] **Step 3:** Type-to-search: typing while the list has focus moves the text into the search box.
- [ ] **Step 4:** Commit: `feat: search connections`

### Task 5.2: Groups

- [ ] **Step 1 (Core):** add `Profile.Group`. Groups are implicit (the distinct values), so there's no separate group entity.
- [ ] **Step 2 (UI):**
  - The list is grouped with `CollectionViewSource IsSourceGrouped=true`; headers show the group name and count.
  - Ungrouped items go under "Ungrouped" (hidden when it's the only group).
  - The editor gets a `Group` field as an editable `ComboBox` with the existing groups.
  - Context menu → "Move to group".
- [ ] **Step 3:** Collapsible group headers are a stretch goal (`ListView` has no built-in collapse, so it would need a custom header with a toggle that filters the source).
- [ ] **Step 4:** Commit: `feat: group connections`

### Task 5.3: Favorites, recent and sorting

- [ ] **Step 1 (Core):** `IsFavorite`; `ProfileService.Connect` updates `LastConnectedUtc` and `ConnectCount`. Test both.
- [ ] **Step 2 (UI):**
  - A star toggle on each item (hover or context menu) and in the details header.
  - A "Favorites" section pinned at the top.
  - The sort menu `[⋯]` offers Name / Recently used / Most used, persisted in `Settings.SortMode`.
- [ ] **Step 3:** The details header shows "Last connected 2 hours ago".
- [ ] **Step 4:** Commit: `feat: favorites, recent and sort`

### Task 5.4: Duplicate profile

- [ ] **Step 1 (Core tests):**
  - Duplicating copies all fields and gets a new id and "(copy)" in the name.
  - The `.rdp` file is **copied** (keeping the mstsc display settings) under a new random name.
  - The password secret is re-encrypted for the new id, since the id is the associated data.
- [ ] **Step 2 (UI):** Context menu + **Ctrl+D**.
- [ ] **Step 3:** Commit: `feat: duplicate connection`

### Task 5.5: Parallel sessions and status

- [ ] **Step 1 (Core):** `SessionTracker` keeps the `Process` returned by `MstscLauncher.ConnectAsync` per profile id, raises `SessionStarted` / `SessionEnded` (via `Process.Exited`), and exposes `IsConnected(profileId)`.

  Caveat to verify: mstsc can hand off to an existing process or exit early (for example when the connection is redirected). If the process exits within about 2 s, treat it as "launched" rather than "connected" and don't show a misleading state.
- [ ] **Step 2 (UI):** a small green dot on list items with an active session, and a "Connected" chip in the header.
- [ ] **Step 3:** With "Keep open" off, the app closes after launch, as before. Tracking only matters while it stays open.
- [ ] **Step 4:** Commit: `feat: track active sessions`

### Task 5.6: Command line and single instance

- [ ] **Step 1 (Core tests):** `CommandLine.Parse(args)`:
  - `RDP-Portal.exe "<name or id>"` → Connect
  - `--connect <name|id>`, `--edit <name|id>`, `--list`
  - Unknown args → show the help text
  - A name match is exact first, then unique case-insensitive. An ambiguous match is an error listing the candidates.
- [ ] **Step 2 (App):**
  - Use `AppInstance.FindOrRegisterForKey("main")` (Windows App SDK) so a second launch redirects its arguments to the running instance, which connects or brings itself to the foreground.
  - With no instance running and `--connect`: start, unlock the vault if needed (unlock screen only), connect, and exit unless Keep open is on.
- [ ] **Step 3:** `--list` writes to the console. A WinExe has no console, so attach to the parent's console with `AttachConsole(-1)`.
- [ ] **Step 4:** Document this in the README (useful with PowerToys Run, Start-menu shortcuts and scripts).
- [ ] **Step 5:** Commit: `feat: command line and single instance`

### Task 5.7: Taskbar jump list

Right-click the taskbar or Start icon to see **Favorites** and **Recent** connections, and click one to connect.

- [ ] **Step 1 (spike, ½ day):** `Windows.UI.StartScreen.JumpList` (WinRT) requires package identity, so it's not usable unpackaged. Use the Win32 COM API instead: `ICustomDestinationList` + `IShellLinkW` + `IObjectCollection`, via `[GeneratedComInterface]`, each link pointing at `RDP-Portal.exe --connect <id>` with an AppUserModelID set on the process (`SetCurrentProcessExplicitAppUserModelID`). Confirm it works from a published unpackaged build.
- [ ] **Step 2:** `JumpListService.Update(favorites, recent)` runs on start and after each connect or favorite change. Use profile names as titles and the app icon.
- [ ] **Step 3:** Manual test: pin to the taskbar, connect to two hosts, and check that the jump list shows them and launching from it works with and without the app running.
- [ ] **Step 4:** Commit: `feat: taskbar jump list`

### Task 5.8: Settings page

- [ ] **Step 1:** A gear button in the title bar opens a `ContentDialog` or `Frame` page with:
  - **General:** Keep RDP Portal open after connecting; Theme (System/Light/Dark).
  - **Security:** from Stage 4.
  - **About:** move the About dialog here.
- [ ] **Step 2:** Commit: `feat: settings page`

---

## Definition of done

- [ ] All tasks merged; Core tests cover the filter, the command-line parser, duplicate and tracking.
- [ ] Manual run-through: 20+ profiles across 3 groups. Find and connect to any of them in under 3 keystrokes after Ctrl+F; jump list and CLI both work.
- [ ] Tag `v2.2.0`.
