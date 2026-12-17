# FreedomPheonix Installer (unofficial Phoenix + plugins installer)

Made by izdl - https://github.com/Izdl

`FreedomPheonixSetup.exe` in the project root is a single-file, per-user installer that:

- installs a bundled, unmodified Discord Phoenix 2.0.101321 client and a hidden plugin engine into one folder (`%LOCALAPPDATA%\Programs\Discord`);
- follows Discord Phoenix Stable: at install time it asks Discord's Phoenix update manifest for the newest Stable build and downloads it with the bundled engine's verified updater (SHA-256 checked against Discord's manifest); if that fails, the bundled 2.0.101321 client is used. The launcher starts the newest Stable build on this PC that the engine's check accepts. If a newer build does not pass, it uses an older passing build; only then does the installer write the `[phoenix] build` pin as a fallback;
- lets the user choose a style on the welcome page: FreedomPheonix (new name and logo) or normal Discord styling (name, logo and shortcuts). Reinstalls keep the style saved in `style.txt`, and silent installs accept `/style=freedom` or `/style=discord` (default is FreedomPheonix);
- shows the full Vencord plugin list (from Vencord's official feed used by vencord.dev). On a first install every plugin is off and nothing is selected; on a reinstall the installer keeps the plugins that were enabled in the earlier PhoeCord config (target folder `data\phoecord\config.toml`, or `%APPDATA%\phoecord\config.toml`);
- imports plugins and matching settings from Vencord, Vesktop or Equicord (`settings.json`) when found;
- adds the local proxy certificate to the Current User trusted root store (no admin);
- copies earlier Phoenix data from `%LOCALAPPDATA%\DiscordPhoenixData` / `%APPDATA%\DiscordPhoenix` when present;
- creates "Discord" shortcuts on the Desktop and Start Menu and a "Discord" entry in Settings > Apps;
- opens Discord Phoenix (not PhoeCord) when launched, with no console window.

Everything is stored in that folder (portable engine mode): engine config, plugins, certificate files, logs and Discord login data live under `data\`. No registry Run key or scheduled task is added. `Uninstall.exe` removes the app, shortcuts, uninstall entry, local certificate trust and data.

## Usage

- Normal install: run `FreedomPheonixSetup.exe`, accept the terms notice, pick the style and plugins, click Install, then Open Discord.
- Silent install: `FreedomPheonixSetup.exe /S [/dir="C:\path"] [/noshortcuts] [/style=freedom|discord]`
- Silent uninstall: `"%LOCALAPPDATA%\Programs\Discord\Uninstall.exe" /S`
- Preview pages for UI checks: `FreedomPheonixSetup.exe /preview=welcome|plugins|progress|done`

## Files

- `installer/src/Installer.cs`, `InstallerUi.cs` - WPF installer UI and install/uninstall logic (C#, .NET Framework 4.x, compiled with the in-box `csc.exe`).
- `installer/src/Launcher.cs` - the installed `Discord.exe` launcher; it runs `AutoPatch.exe`, picks the newest Stable Phoenix build that `engine.exe check` accepts, starts a background `engine.exe phoenix-update --release stable`, then starts `engine\engine.exe launch --channel phoenix --build <version>` hidden.
- `installer/src/AutoPatcher.cs` - the installed `AutoPatch.exe`; it keeps the PhoeCord engine up to date (see "Automatic updates").
- `installer/src/Uninstaller.cs` - the installed `Uninstall.exe`.
- `installer/assets/notice.txt` - terms and license notice shown in the UI and bundled.
- `installer/assets/app.ico`, `logo.png` - Discord icon used by the Discord style.
- `installer/assets/freedom.ico`, `freedom-logo.png` - FreedomPheonix logo used by the FreedomPheonix style and as the installer icon.
- `installer/assets/catalog.tsv` - generated plugin catalog (Vencord feed + engine mapping).
- `installer/vendor/vencord-plugins.json` - Vencord's official plugin feed snapshot.
- `installer/vendor/7zr.exe` - 7-Zip standalone extractor (public domain).
- `installer/build.ps1` - rebuilds everything.

## Rebuild

Requirements on the build PC: .NET Framework 4.x (`csc.exe`), 7-Zip, and:
- `PHOENIX_SRC` (or default `%LOCALAPPDATA%\PhoeCord\phoenix-2.0.101321`) - the unmodified official Phoenix 2.0.101321 folder. The script checks `Discord.exe` SHA-256 (`fac6bd3e...46d1bc`).
- `PHOECORD_SRC` (or default `%LOCALAPPDATA%\PhoeCord`) - PhoeCord 1.3.5 with `phoecord.exe` and `loader\version.dll`. The script checks `phoecord.exe --version` reports 1.3.5.
- Internet access is optional; the build refreshes Vencord's plugin list from `https://raw.githubusercontent.com/Vencord/builds/main/plugins.json` and falls back to the bundled copy.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File installer\build.ps1
```

Useful switches: `-CompileOnly` (UI compile check only), `-ReusePayload` (reuse `%TEMP%\discord-installer-build\payload.7z`).

## How it works

- The installer exe carries the compiled launcher/uninstaller, 7zr, the logos and the Vencord catalog as .NET resources, and the compressed engine + Phoenix payload appended after a 16-byte footer (`DCSETUP1` + payload length).
- After extracting the payload, the installer runs `engine\engine.exe phoenix-update --release stable`, which downloads Discord's newest Stable Phoenix build from Discord's manifest, checks its SHA-256 and keeps it beside the bundled client (`phoenix\DiscordPhoenix\phoecord-builds\<version>`). Network failures log a line and the bundled client is used.
- On install, files extract to the target folder; the engine (`PhoeCord 1.3.5`, renamed `engine.exe`) runs in its portable mode because `portable.txt` sits one level above `engine\`. Its own paths become `<install>\data\phoecord` and `<install>\data\phoenix\{local,roaming}`, and the Phoenix client is found at `<install>\phoenix\DiscordPhoenix\app`.
- The config keeps `[phoenix] release = "stable"` without a `build` pin when the newest Stable build passes `engine.exe check`. If it fails, the installer writes `[phoenix] build = "<newest passing version>"` (normally `2.0.101321`) as a fallback.
- The launcher picks the newest Stable build that passes `engine.exe check` and passes it with `launch --channel phoenix --build <version>` (PhoeCord 1.3.5's own follow check requires a signature table, which Discord 2.0.x builds do not have). A newer downloaded build that fails the check is held back to the previous passing build. It also starts `engine.exe phoenix-update --release stable` hidden so newer Stable builds arrive in the background.
- Plugin selection uses `engine.exe enable/disable <id>`; Vencord settings are copied with `engine.exe import-vencord --path <settings.json>`.
- PhoeCord 1.3.5 is GPL-3.0-or-later (source: https://github.com/Nanda070/phoecord). Its license files are installed under `engine\licenses`.

## Automatic updates

`AutoPatch.exe` updates the PhoeCord engine (the patcher) without a new installer:

- The launcher runs it on every Discord start. It installs a verified update that was downloaded earlier, then starts a background check (at most one check per hour).
- The check reads the latest published release of `Nanda070/phoecord` on GitHub (API, with the non-rate-limited `releases/latest/download` files as fallback). A newer version must have `SHA256SUMS` signed with PhoeCord's release key (`SHA256SUMS.minisig`, checked in `AutoPatch.exe`; trusted comment must name the release), and the `phoecord-<version>-windows-x86_64.zip` download must match its SHA-256.
- The verified archive is unpacked into `data\autopatch\pending` (new `engine\engine.exe`, `engine\loader\version.dll`, licenses). At the next Discord start, when no Discord or engine process is running, `AutoPatch.exe` swaps the files, keeps the previous engine in `data\autopatch\backup`, and Discord starts on the new version. Config, plugins and login data stay where they are.
- The installer and launcher follow Stable Phoenix builds. AutoPatch updates the PhoeCord engine only; the launcher's background `phoenix-update` downloads newer Stable Phoenix builds.
- Activity is logged in `data\autopatch\autopatch.log`. Network failures only log a line and never stop Discord from starting. `Uninstall.exe` removes the whole folder, so it removes AutoPatch with it.

## Notes

- This is an unofficial mod. Client mods violate Discord's Terms of Service and can lead to account action. The installer shows this notice and requires acceptance.
- The installer is unsigned, so Windows SmartScreen may warn on first run.
- Actual Vencord JavaScript plugins cannot run on Phoenix (a compiled Rust client). The installer maps Vencord's catalog to Phoenix-compatible plugin builds; unsupported Vencord plugins are shown as "Not on Phoenix".
