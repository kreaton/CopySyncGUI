# Third-party notices

**CopySyncGUI** is © 2026 Per Hejndorf and is licensed under the [MIT License](LICENSE), except where stated below. This file lists the third-party components and assets it uses, each under its own licence. Licence texts and copyright notices are kept by the upstream projects at the *Source* links; where a licence requires its notice to travel with binaries, the upstream package already carries it.

_Last reviewed: 2026-12-17. Versions are the ones resolved in this repository at that date; Dependabot keeps them current, so check the project files for the exact version of a given release._

## Libraries included in the application

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| CommunityToolkit.Mvvm | 8.4.2 | MIT | [NuGet](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2) · [source](https://github.com/CommunityToolkit/dotnet) | No |
| Velopack | 1.3.39-g8d2844f | MIT | [NuGet](https://www.nuget.org/packages/Velopack/1.3.39-g8d2844f) · [source](https://github.com/velopack/velopack) | No |

## Assets

| Asset | Licence | Notes |
|---|---|---|
| App icon (`CopySyncGUI/Resources/app.ico`, `app-512.png`) | MIT, as this repository | Drawn by `tools/make_icon.py` |
| Buy Me a Coffee button (`CopySyncGUI/Resources/bmc-button.png`) | Buy Me a Coffee brand asset | Used as a link to the author's page |
| Screenshot (`images/screenshot.png`) | MIT, as this repository | Taken of the app itself |
| Icons in the interface | Segoe Fluent Icons, part of Windows | Not included; the font installed with Windows is used |

## Runtime requirements, not included

| Component | Licence | Source |
|---|---|---|
| .NET 10 Desktop Runtime | MIT | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0); the installer adds it when missing |
| Robocopy (`robocopy.exe`) | Part of Microsoft Windows | Built into Windows; the app runs the copy that comes with it |

## Development tools, not included

| Tool | Licence | Used for |
|---|---|---|
| xUnit, Microsoft.NET.Test.Sdk, coverlet | Apache-2.0 / MIT | The test project |
| Pillow | MIT-CMU (HPND) | `tools/make_icon.py` |
| vpk (Velopack CLI) | MIT | Packing releases |
