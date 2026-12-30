# Contributing to Dosyaktar

Bug reports, feature ideas and pull requests are welcome. Turkish and English are both fine.

## Issues

- Search the [existing issues](https://github.com/muhammertasci11/Dosyaktar/issues) before opening a new one.
- Include the Dosyaktar version, Windows version, exact steps to reproduce, what you expected and what happened. A screenshot or a short log excerpt helps; remove personal paths, hostnames and IP addresses first.
- Please do not open a public issue for a security problem. Follow [SECURITY.md](SECURITY.md) instead.

## Development setup

Requirements: Windows 10 or 11 (x64) and the .NET 8 SDK.

```powershell
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar
Get-Process Dosyaktar -ErrorAction SilentlyContinue | Stop-Process -Force
dotnet build Dosyaktar\Dosyaktar.csproj -c Debug --nologo -v q
```

A successful build prints `0 Hata` (0 errors). Run the app from `Dosyaktar\bin\Debug\net8.0-windows\win-x64\Dosyaktar.exe`.

The default manifest requests administrator rights because the app manages the Windows Firewall rule. For unattended UI or screenshot checks, build an isolated copy with the non-elevated manifest instead:

```powershell
dotnet build Dosyaktar\Dosyaktar.csproj -c Debug --nologo -v q `
  -p:ApplicationManifest=app.asinvoker.manifest `
  -p:BaseOutputPath=C:\temp\dosyaktar-qa\
```

Keep the release manifest (`app.manifest`) as it is. QA builds accept `--lang`, `--page=games|send|settings`, `--offscreen`, `--shot=<folder>`, `--shot-delay`, `--shot-count` and `--shot-size=WxH` for screenshots; with `App.Ephemeral` enabled they do not write `%APPDATA%\Dosyaktar\settings.json`.

## UI and theme changes

- Text and icon colors use the `*InkBrush` / `*FillBrush` roles from `ThemeManager.cs`; raw `AccentBrush` stays in decorative fills. Check contrast with:

  ```powershell
  dotnet run --project tools\contrastcheck
  ```

  Every one of the eight palettes must stay at 4.5:1 or higher; the checker exits with code 1 otherwise.
- Every interactive control needs a visible keyboard focus state, and animations must respect `SystemParameters.ClientAreaAnimation` (reduced motion).
- Add a before/after screenshot to the pull request when the layout changes.

## Localization

UI strings live in `Dosyaktar/Resources/strings.json`. The key is the Turkish source text itself; there is no separate key namespace. When you add a string, add all six languages (`tr`, `en`, `de`, `fr`, `es`, `ja`) before using it. Missing translations fall back to Turkish, never to a raw key. In XAML use `{loc:T 'Turkish text'}`, in code use `Loc.S(...)` or `Loc.F(...)`.

## Pull requests

- Open an issue first for larger changes, then keep the pull request focused on one subject.
- Describe what changed and how you tested it; include the commands you ran and, for UI changes, screenshots.
- Do not commit build output, downloaded covers or `bin/` / `obj/` folders.
- Do not bump the version or create a release in a feature pull request; the maintainer handles releases and README size/hash updates.
- By contributing, you agree that your changes are licensed under the MIT license.
