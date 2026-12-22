# CopySyncGUI

[![Release](https://img.shields.io/github/v/release/kreaton/CopySyncGUI)](https://github.com/kreaton/CopySyncGUI/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows](https://img.shields.io/badge/platform-Windows-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![WPF](https://img.shields.io/badge/UI-WPF-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/CopySyncGUI?style=flat&logo=github&color=yellow)](https://github.com/kreaton/CopySyncGUI/stargazers)

⭐ If CopySyncGUI earns a place on your machine, [star it on GitHub](https://github.com/kreaton/CopySyncGUI) — it's free, made by one developer, and stars are how other people find it. I'd also be grateful if you <a href="https://www.buymeacoffee.com/phejndorf"><img src="https://img.shields.io/badge/buy%20me%20a%20coffee-FFDD00?style=flat&logo=buymeacoffee&logoColor=black" alt="buy me a coffee ☕" align="top"></a> to show your appreciation.

⬇️ **[Download the installer](https://github.com/kreaton/CopySyncGUI/releases/latest/download/CopySyncGUI-win-Setup.exe)** · [How to install](#install)

**Build, understand, save and run robocopy commands.**

Robocopy is built into Windows. It's fast, it resumes, it retries, and it copies only what has changed, so running the same backup again takes seconds. But it has more than 80 switches, a few of them delete files, and its defaults can surprise you (a locked file is retried a million times). CopySyncGUI puts every option in a window with a plain explanation, shows the exact command as you build it, warns before anything is deleted, and saves finished jobs as favorites you can run again with one click.

![CopySyncGUI](images/screenshot.png)

## Install

**[Download the installer](https://github.com/kreaton/CopySyncGUI/releases/latest/download/CopySyncGUI-win-Setup.exe)** and run it. If your PC doesn't have the .NET 10 Desktop Runtime yet, the installer adds it.

The installer isn't code-signed and not many people have downloaded it yet, so expect warnings along the way.

The [illustrated install guide](https://kreaton.github.io/WindowsApps/#install) shows each step, and also covers [other blockers](https://kreaton.github.io/WindowsApps/#blocked) such as Smart App Control, antivirus and work PCs.

**You only need to install it once: the app updates itself.** It checks for a newer version each time it starts, downloads it in the background and installs it when you close the app.

## What it does

- **Every option explained.** Options are grouped in *Mode and folders*, *Which files*, *What is copied*, *Speed and retries*, *Logging and output* and *Scheduling*. Select one to read what it does, what happens when it's off, and an example. Options that delete files or need care are marked. Search finds options by what they do, like *usb*, *hidden* or *delete*, and *Switched on* lists only the ones in the current job
- **Live command.** The robocopy command is rebuilt as you change anything; copy it into a script, or run it here
- **Safety checks** under the command: mirror and purge delete in the destination, move deletes in the source, no retry limit, source and destination the same or inside each other, options that conflict or need administrator rights. Jobs that delete files ask first, with **No** as the default
- **Dry run** runs the job with `/L`: you see what would be copied or deleted, and nothing changes
- **Run here or in a console.** Output streams into the window with errors and extra files highlighted, the current file's percentage drives a progress bar, and the exit code is explained when the job ends (0–7 success, 8 and up errors). **Run in console** starts the same command in a `cmd` window
- **Favorites.** Save a job with a name and description. A favorite stores the folders and every option, so loading it brings the whole job back exactly as it was. Run one straight from the list with ▶; each shows when it last ran and how it went. Rename, duplicate, reorder, delete, and export or import them as JSON
- **Scenarios** to start from: backup mirror, developer backup without `bin`, `obj` and `node_modules`, move to another drive, add new files only, many small files to USB, big files over the network, archive old files, copy with permissions, fast delete (mirror an empty folder over a big one) and folder structure only. Applying one keeps your folders
- **Import a command.** Paste a robocopy command from a script or a web page and the folders and options are filled in, so you can see what each switch does. Switches the app doesn't know are kept as extra arguments
- **Log files with `{date}`.** A log path like `D:\Backup\job_{date}.log` makes a new file for each run; `%TEMP%` and other environment variables work too
- Drag folders from Explorer onto the source and destination boxes. The last job is restored when you start the app. Light and dark mode follow Windows

## Keyboard shortcuts

| Key | Action |
| --- | --- |
| F5 | Run |
| Shift+F5 | Dry run |
| Ctrl+S, Ctrl+Shift+S | Save favorite, save as new favorite |
| Ctrl+N | New job |
| Ctrl+I | Import a command |
| Ctrl+Shift+C | Copy the command |
| Ctrl+C in the output | Copy the selected lines |
| F1 | About |

## Good to know

- CopySyncGUI runs `robocopy.exe` from Windows itself; it doesn't copy files on its own. What you see in the command box is exactly what runs.
- Check the order of source and destination before you mirror. A swapped pair mirrors the old copy over the new one and deletes your newer files. The dry run shows this.
- Copying to USB sticks, FAT/exFAT drives or a NAS: turn on **Allow 2-second time difference** (`/FFT`), or every file looks changed and is copied again each time. The scenarios do this for you.
- Owner, auditing and backup mode (`/COPYALL`, `/B`) need the app to run as administrator.
- Favorites and the last job are kept in `%APPDATA%\CopySyncGUI` (`favorites.json`, `state.json`); the folder button in the toolbar opens it. The only network traffic is the update check against this repository's releases.
- The version is shown in **About**, with the build time and commit.

## Credits

Made by Per Hejndorf, with Claude (Anthropic).

- Robocopy, by Microsoft, part of Windows
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) (MIT), for the view models
- [Velopack](https://velopack.io) (MIT), for installs and updates

© 2026 Per Hejndorf

---

## For developers

The app is built with WPF on .NET 10 and the Fluent theme. Installs and updates use Velopack.

| Folder | What's there |
|---|---|
| `Models/OptionCatalog.cs` | Every robocopy option: how it is written, its category, and the explanation shown in the app |
| `Models/Scenarios.cs` | The built-in scenarios, written as robocopy switches |
| `Models/JobSettings.cs` | A job (folders, options, extra arguments) and a favorite; this is what is saved |
| `Services/CommandBuilder.cs`, `CommandParser.cs` | Job → command line, and command line → job |
| `Services/JobValidator.cs` | The warnings shown under the command |
| `Services/RobocopyRunner.cs` | Runs robocopy and reads its output and per-file progress |
| `Services/FavoritesStore.cs` | Favorites and the last session as JSON |
| `Services/ExitCodes.cs` | Explains robocopy's exit code |
| `ViewModels/` | The main window's state and commands |
| `Views/` | Dialogs and converters |
| `CopySyncGUI.Tests` | xUnit tests: parsing, building, round trips, validation, storage |
| `tools/make_icon.py` | Draws `Resources/app.ico` and `Resources/app-512.png` (Python with Pillow) |

To add an option, add it to `OptionCatalog` with a new `Id`. The `Id` is what favorites store, so never rename one that has shipped.

### Build and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). You can also open `CopySyncGUI.slnx` in a Visual Studio version that supports .NET 10.

```powershell
dotnet build CopySyncGUI.slnx
```

```powershell
dotnet test CopySyncGUI.Tests
```

### Releases

Every push to `main` builds, tests and publishes the next version as a GitHub release (`.github/workflows/release.yml`, which runs `CopySyncGUI/BuildRelease.ps1` with [Velopack](https://velopack.io)). To push without releasing, add `[skip ci]` to the commit message. To build an installer locally without publishing, run `CopySyncGUI\BuildRelease.ps1 -LocalOnly`. It needs the vpk tool at the same version as the Velopack package:

```powershell
dotnet tool install -g vpk --version 1.3.39-g8d2844f
```

The repository must stay public, because the update check reads its releases without logging in.

### Versioning

`BuildRelease.ps1` continues from the latest GitHub release (the first was 0.0.1) and passes the version to the build; local builds are 1.0.0. The .NET SDK adds the git commit, and [`Directory.Build.props`](Directory.Build.props) stamps the build time.

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/CopySyncGUI/blob/changelog/CHANGELOG.md) for what changed in each release. It is rebuilt from the commit history after every release (`.github/workflows/changelog.yml`).

## License & Authorship

This project is distributed under the terms of the [MIT License](LICENSE).

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

CopySyncGUI is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by Microsoft, GitHub or any other rights holder. Product names and logos are trademarks of their respective owners and are used only to identify the services and tools the project works with.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library and service the project uses, with version, licence, source and whether it was modified. It also records where the icon and images came from and how they are licensed.
<!-- notices:end -->
