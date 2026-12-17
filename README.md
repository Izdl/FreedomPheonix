# FreedomPheonix

An unofficial Windows installer for Discord Phoenix with the PhoeCord plugin engine.

Made by izdl - https://github.com/Izdl

> **Warning:** This is an unofficial mod. Client mods break Discord's Terms of Service and can lead to account action. Use it at your own risk.

## What it does

- Installs Discord Phoenix and the PhoeCord plugin engine into one folder: `%LOCALAPPDATA%\Programs\Discord`.
- Follows Discord Phoenix **Stable**: the installer downloads the newest Stable build, and the launcher keeps following newer builds in the background.
- Loads Vencord-compatible plugins on Phoenix. On first install every plugin is off; on a reinstall the earlier plugin choices are kept.
- Imports matching plugins and settings from Vencord, Vesktop or Equicord when found.
- Lets you choose the **FreedomPheonix** name and logo, or normal **Discord** styling.
- Adds a local proxy certificate for the current user (no administrator rights needed).
- Creates Desktop and Start Menu shortcuts and an entry in Settings > Apps.
- `Uninstall.exe` removes the app, shortcuts, certificate trust and data.

## Download and install

1. Open the **Releases** page of this repository.
2. Download `FreedomPheonixSetup.exe` from the newest release.
3. Run it, accept the notice, choose a style and plugins, then click **Install**.

Silent install:

```powershell
FreedomPheonixSetup.exe /S [/dir="C:\path"] [/noshortcuts] [/style=freedom|discord]
```

Silent uninstall:

```powershell
"%LOCALAPPDATA%\Programs\Discord\Uninstall.exe" /S
```

## How updates work

- **Discord Phoenix:** the launcher starts the newest Stable build that the bundled PhoeCord engine can check. If a newer build does not pass the check, it stays on the previous passing build. The installer writes a `[phoenix] build` pin only as a fallback when the newest build fails the check.
- **PhoeCord engine:** `AutoPatch.exe` checks the latest `Nanda070/phoecord` release on GitHub, verifies its signature and SHA-256, and installs it at the next Discord start.
- **This installer:** download the newest `FreedomPheonixSetup.exe` from Releases and run it. Your plugins, settings and login data stay in place.

## Build from source

Requirements on the build PC:

- Windows with .NET Framework 4.x (`csc.exe`)
- 7-Zip at `C:\Program Files\7-Zip\7z.exe`
- Discord Phoenix 2.0.101321 source folder (`PHOENIX_SRC`, or default `%LOCALAPPDATA%\PhoeCord\phoenix-2.0.101321`)
- PhoeCord 1.3.5 source folder (`PHOECORD_SRC`, or default `%LOCALAPPDATA%\PhoeCord`) with `phoecord.exe` and `loader\version.dll`

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File installer\build.ps1
```

The build creates `FreedomPheonixSetup.exe` in the project root. See [installer/README.md](installer/README.md) for technical details.

## Publishing a release

1. Make your changes and test the app.
2. Run the release script with a new version number:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File publish-release.ps1 1.0.1
```

The script rebuilds the installer, creates a git tag, pushes it, and creates a GitHub Release with `FreedomPheonixSetup.exe` attached. You need a GitHub repository with an `origin` remote and the GitHub CLI (`gh`) logged in.

You can also publish by hand on GitHub: open **Releases**, click **Draft a new release**, choose a new tag (for example `v1.0.1`), and upload `FreedomPheonixSetup.exe` as an asset.

## Project layout

- `installer/src/Installer.cs`, `InstallerUi.cs` - installer UI and install/uninstall logic
- `installer/src/Launcher.cs` - installed `Discord.exe` launcher
- `installer/src/AutoPatcher.cs` - installed `AutoPatch.exe` engine updater
- `installer/src/Uninstaller.cs` - installed `Uninstall.exe`
- `installer/assets/` - notice, icons, logos and generated plugin catalog
- `installer/vendor/` - Vencord plugin feed snapshot and 7-Zip extractor
- `installer/build.ps1` - builds `FreedomPheonixSetup.exe`
- `publish-release.ps1` - builds and publishes a GitHub Release

## Credits and licenses

- PhoeCord 1.3.5 - GPL-3.0-or-later, by Nanda070 and contributors: https://github.com/Nanda070/phoecord
- Vencord plugin catalog and plugin data - GPL-3.0: https://github.com/Vendicated/Vencord
- Discord Phoenix - Copyright Discord Inc., distributed under Discord's own terms
- 7-Zip extractor (`7zr.exe`) - public domain, by Igor Pavlov
- Installer, launcher and patcher - made by izdl, provided as-is without warranty
