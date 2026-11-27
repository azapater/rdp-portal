# Stage 4 — Secure, portable password vault

> **For the implementer:** security-sensitive. Use only .NET's built-in primitives (`AesGcm`, `Rfc2898DeriveBytes.Pbkdf2`, `RandomNumberGenerator`, `CryptographicOperations.ZeroMemory`). Don't invent constructions. The Core part (tasks 4.1–4.4) is TDD and runs on Linux.

**Problem:** `config.json` stores passwords as DES with a key and IV hardcoded in public source (`src/StringUtil.cs`, moved to `LegacyDesCipher` in Stage 2). Anyone with the file can decrypt every password. The design choice behind it, portability across PCs, is valid. The implementation isn't.

**Goal:** Passwords in `config.json` are encrypted with a key derived from a **master password**, so the folder stays portable and is useless to anyone without the password. Existing configs migrate automatically.

**Design:**

- **KDF:** PBKDF2-HMAC-SHA256, 600,000 iterations (OWASP guidance), 16-byte random salt, 32-byte key. Parameters are stored, so they can be raised later.
- **Cipher:** AES-256-GCM, a fresh 12-byte random nonce per secret, and a 16-byte tag. The **profile id is used as associated data**, so ciphertexts can't be swapped between profiles.
- **Verifier:** a GCM encryption of a constant (`"rdp-portal-vault-v1"`). Decrypting it confirms the master password without trying real secrets.
- **Profile ids:** add `Id` (GUID) to `Profile`. Existing profiles get one on load.
- **Format** (added to `config.json`; unknown readers ignore it):
  ```json
  {
    "Vault": {
      "Version": 1,
      "Kdf": "PBKDF2-SHA256",
      "Iterations": 600000,
      "Salt": "<base64 16B>",
      "Verifier": "<base64 nonce|ciphertext|tag>"
    },
    "Profiles": [
      { "Id": "…", "Name": "…", "Secret": "<base64 nonce|ciphertext|tag>", "...": "..." }
    ]
  }
  ```
  After migration `EncryptedPassword` is removed. Its presence means legacy mode.
- **Key lifetime:** the derived key is held in memory only (`byte[]`, zeroed on lock or exit) and is never written to disk.
- **Protection modes**, chosen during migration and changeable in Settings:
  1. **Master password (recommended).** Portable and secure.
  2. **This PC only (DPAPI, CurrentUser).** No password prompt, but not portable: copying the folder to another PC loses the passwords. Good for people who don't move the folder.
  3. **Legacy (no real protection).** Kept only so nobody is forced to migrate. The UI shows a persistent warning `InfoBar`.

**Branch:** `stage-4-vault`

---

### Task 4.1: `VaultCrypto` primitives

**Files:** `src/RdpPortal.Core/Security/VaultCrypto.cs`, tests.

- [ ] **Step 1 (tests):**
  - Same password + salt gives the same key; a different salt gives a different key.
  - Encrypt→decrypt round-trips (including empty strings and Unicode).
  - Two encryptions of the same plaintext differ (nonce).
  - A wrong key throws `AuthenticationTagMismatchException`, wrapped as `VaultLockedException`/`InvalidPasswordException`.
  - Flipping one ciphertext byte fails.
  - Different associated data (profile id) fails.
- [ ] **Step 2:** Implement `DeriveKey(ReadOnlySpan<char> password, VaultHeader)`, `Seal(key, plaintext, aad)` and `Open(key, blob, aad)`.
- [ ] **Step 3:** Commit: `feat(core): AES-GCM vault crypto primitives`

### Task 4.2: Password cipher implementations

**Files:** `Security/MasterPasswordCipher.cs`, `Security/DpapiCipher.cs` (Windows-only), `Security/LegacyDesCipher.cs` (existing)

- [ ] **Step 1:** Change `IPasswordCipher` to `string Encrypt(Guid profileId, string plain)` / `string Decrypt(Guid profileId, string blob)` with `bool IsUnlocked`.
- [ ] **Step 2:** `MasterPasswordCipher`:
  - `CreateNew(password)` creates the header and verifier.
  - `Unlock(password)` checks the verifier.
  - `Lock()` zeroes the key.
  - `ChangePassword(old, new)` returns the new header; the caller re-encrypts all secrets.
- [ ] **Step 3:** `DpapiCipher` uses `ProtectedData` with `DataProtectionScope.CurrentUser` and the profile id as entropy.
- [ ] **Step 4 (tests):** each cipher round-trips; `MasterPasswordCipher` rejects use while locked.
- [ ] **Step 5:** Commit: `feat(core): master-password and DPAPI ciphers`

### Task 4.3: Migration from legacy configs

**Files:** `Security/VaultMigrator.cs`, tests with the `config-v1.0.4.json` fixture.

- [ ] **Step 1 (tests):**
  - Migrating to master-password mode decrypts every `EncryptedPassword` with `LegacyDesCipher`, re-encrypts it into `Secret`, removes `EncryptedPassword`, adds `Vault`, and assigns ids.
  - A backup `config.json.bak-<timestamp>` is written **before** the first migrated save.
  - A failure halfway (simulate a throw) leaves the original file untouched (atomic save from Stage 2).
  - Profiles with an empty password get no `Secret`.
  - `.rdp` files are untouched. They hold DPAPI blobs regenerated at connect time.
- [ ] **Step 2:** Implement.
- [ ] **Step 3:** Commit: `feat(core): migrate legacy DES passwords to the vault`

### Task 4.4: Change password and switch protection mode

- [ ] **Step 1 (tests):**
  - Changing the password re-encrypts all secrets, which then decrypt with the new password and fail with the old one.
  - Switching master ↔ DPAPI ↔ (never back to) legacy. Legacy is not offered as a target.
- [ ] **Step 2:** Implement in a `VaultService` used by the UI.
- [ ] **Step 3:** Commit: `feat(core): change master password and protection mode`

### Task 4.5: UI — unlock, migration wizard, settings (WinUI 3)

- [ ] **Step 1:** **Unlock screen** (master-password mode):
  - Shown on launch, before the main page, as a full-window page.
  - Contains a `PasswordBox`, Unlock, and the error "Wrong password".
  - No lockout. It's local and PBKDF2 already slows guessing.
  - Unlock runs off the UI thread with a `ProgressRing`, because PBKDF2 takes about 0.3–1 s.
- [ ] **Step 2:** **Migration wizard**, shown once when legacy `EncryptedPassword` fields are detected:
  - It explains why ("passwords in your config can currently be decrypted by anyone who has the file").
  - Options: *Set a master password* (recommended) / *Protect for this PC only* / *Remind me later*.
  - Master password requires confirmation, with a strength hint, and the warning "If you forget it, saved passwords can't be recovered".
- [ ] **Step 3:** **Settings → Security:** change master password, switch mode, "Lock now", and auto-lock after N minutes of inactivity (default off).
- [ ] **Step 4:** In legacy mode, show a persistent warning `InfoBar` with a "Secure now" button.
- [ ] **Step 5:** Manual test with a copy of real data through each path:
  - migrate → restart → unlock → connect
  - wrong password
  - change password
  - copy the folder to another PC (master works, DPAPI doesn't, and the DPAPI failure is explained, not a crash)
- [ ] **Step 6:** Commit: `feat(app): vault unlock, migration wizard and security settings`

### Task 4.6 (spike, optional): Windows Hello quick unlock

Goal: on a given PC, unlock with Windows Hello instead of typing the master password.

- [ ] **Step 1:** Research spike, time-boxed to 1 day. Answer two questions:
  - Is the `KeyCredentialManager` (WinRT) flow usable from an **unpackaged** WinUI 3 app?
  - Can we derive or wrap the vault key so that Hello is **cryptographically** required, rather than just a prompt? For example: sign a fixed challenge with the Hello key, then HKDF the signature into a wrapping key.

  A DPAPI blob plus a `UserConsentVerifier` prompt is only a UI gate. That's acceptable if documented as such, but say so.
- [ ] **Step 2:** If it's feasible, store a machine-local wrapped copy of the vault key in `%LOCALAPPDATA%\RDP-Portal\hello.bin`. Never put it in the portable folder.
- [ ] **Step 3:** Write the decision in `docs/adr/0001-windows-hello.md`.

---

## Definition of done

- [ ] No code path writes a DES-encrypted password any more; `LegacyDesCipher` is used only to read during migration.
- [ ] A v1.0.4 config migrates without data loss, and a backup exists.
- [ ] `config.json` in master-password mode reveals nothing without the password; verify by trying `LegacyDesCipher` on it and by inspection.
- [ ] README has a "Security" section explaining the modes and that a forgotten master password can't be recovered.
- [ ] PR merged; tag `v2.1.0`.
