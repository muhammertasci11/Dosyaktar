<div align="center">

<img src="Dosyaktar/Assets/icon.png" width="96" height="96" alt="Dosyaktar" />

# Dosyaktar

**Files, folders and installed games over your local network. No internet, no account, no ads.**

[![Latest release](https://img.shields.io/github/v/release/muhammertasci11/Dosyaktar?style=flat-square&logo=github&label=release)](https://github.com/muhammertasci11/Dosyaktar/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/muhammertasci11/Dosyaktar/total?style=flat-square&label=downloads)](https://github.com/muhammertasci11/Dosyaktar/releases)
[![License: MIT](https://img.shields.io/github/license/muhammertasci11/Dosyaktar?style=flat-square&label=license)](LICENSE)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4?style=flat-square&logo=dotnet)
![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d6?style=flat-square&logo=windows)
![Languages](https://img.shields.io/badge/languages-6-0bbfd6?style=flat-square)

[Website](https://muhammertasci11.github.io/Dosyaktar/) &nbsp;·&nbsp; [Download](https://github.com/muhammertasci11/Dosyaktar/releases/latest) &nbsp;·&nbsp; [Releases](https://github.com/muhammertasci11/Dosyaktar/releases) &nbsp;·&nbsp; [Issues](https://github.com/muhammertasci11/Dosyaktar/issues)

**English** &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

</div>

<p align="center">
  <img src="docs/shots/dosyaktar-demo.gif?v=2.5.4b" width="900" alt="Two Dosyaktar windows on one machine: a nearby device appears, a 6 GB file is sent, the other side accepts the 6-digit PIN, the progress bar fills and the status bar reads Transfer complete." />
</p>

<p align="center"><sub>Recorded from two Dosyaktar windows on one machine: pick the device, send, accept, done.</sub></p>

Dosyaktar moves files, folders and **installed games** between Windows computers on the same Wi‑Fi or Ethernet network. Nothing is uploaded to a cloud service, so there is no quota, no account and no server in the middle. Both computers run the same single `Dosyaktar.exe`; there is no installer and no runtime to install.

> **Official links**
>
> - Website: [muhammertasci11.github.io/Dosyaktar](https://muhammertasci11.github.io/Dosyaktar/)
> - Code: [github.com/muhammertasci11/Dosyaktar](https://github.com/muhammertasci11/Dosyaktar)
> - Downloads: only from the [Releases page](https://github.com/muhammertasci11/Dosyaktar/releases). The website links there too.

## Why Dosyaktar

- **Local by design.** Files travel directly over your Wi‑Fi or Ethernet network; nothing goes through a cloud service, an account or an upload quota.
- **Built for big files.** With Flash mode on, files are split into 4 MB chunks and carried over up to 32 parallel TCP channels (8 by default), so a transfer uses the link instead of a single socket.
- **Games arrive ready.** Dosyaktar scans Steam, Epic, GOG, Battle.net, Ubisoft, EA and Riot libraries, plus standalone game folders, and registers a received game on the target PC or keeps it as a folder.
- **Your phone joins in.** Open the Mobile page, scan the QR code and enter the PIN; the phone browser sends and receives files without installing an app.
- **Small, self-contained and yours.** One `.exe`, six languages, eight themes checked at WCAG AA contrast, and an update check that works without the GitHub API quota.

## Quick start

1. **Run** — open `Dosyaktar.exe` on both computers. Both need the same version.
2. **Discover** — the other computer appears in the device list within a few seconds.
3. **Pair** — click it and confirm the 6-digit PIN shown on both screens.
4. **Transfer** — drop files or folders, or pick a game on the Games page.
5. **Phone** — open the Mobile page, scan the QR code and enter the PIN; no app to install.

## Download

<p align="center">
  <a href="https://github.com/muhammertasci11/Dosyaktar/releases/latest/download/Dosyaktar.exe"><img src="https://img.shields.io/badge/Download-Dosyaktar.exe-6a3bff?style=for-the-badge&amp;logo=windows&amp;logoColor=white" alt="Download Dosyaktar.exe"></a>
</p>

- **File** — `Dosyaktar.exe`
- **Version** — [2.5.4](https://github.com/muhammertasci11/Dosyaktar/releases/tag/v2.5.4)
- **Size** — 77.4 MB (77,480,182 bytes)
- **SHA-256** — `624087DD1C1AB43BCF2E8E2BCE8BF5EB77E02F4B1FC3CB9B79249BBE0A3BFE3B`
- **System** — Windows 10 / 11 (x64)
- **License** — MIT

> Both computers must run the same version. The release build requests administrator rights at launch (UAC) so it can add the Windows Firewall rule for `Dosyaktar.exe`. The executable is not code-signed yet, so Windows SmartScreen may warn on first launch; check the SHA-256 listed above before running it.

### Check a download

Every release is built from the tagged source. After downloading `Dosyaktar.exe`, open PowerShell in the download folder and run:

```powershell
(Get-FileHash .\Dosyaktar.exe -Algorithm SHA256).Hash
```

The printed hash must match the SHA-256 above (case does not matter). If it differs, delete the file and download it again from the [Releases page](https://github.com/muhammertasci11/Dosyaktar/releases). Older versions are listed there with their own notes and hashes.

## How it works

```mermaid
flowchart LR
    A["PC A<br/>Dosyaktar.exe"] -.->|"UDP 5002 discovery"| B["PC B<br/>Dosyaktar.exe"]
    A -->|"TCP 5003 · 6-digit PIN pairing"| B
    A ==>|"TCP 5001 · 4 MB chunks, up to 32 channels"| B
    P["Phone browser"] -->|"HTTP 5050 · Mobile page"| A
    B --> R["Receive folder"]
    B --> G["Steam / Epic / library registration"]
```

- **Discovery** — every copy announces itself on UDP 5002 and keeps the freshest address for each peer, preferring Ethernet over Wi‑Fi and the local subnet when a device has several network cards. Devices appear within seconds and need no configuration.
- **Pairing** — before a transfer, both screens show the same 6-digit PIN. Nothing is accepted until you confirm it; there is no account and no cloud round trip.
- **Transfer** — files and folders go over TCP 5001. With Flash mode on, they are split into 4 MB chunks and streamed over up to 32 parallel channels (8 by default); the window shows progress and remaining time, and transfers can be cancelled. Recent transfers are listed in History.
- **Games** — Dosyaktar scans installed libraries (Steam, Epic, GOG, Battle.net, Ubisoft, EA, Riot) and standalone game folders. A received game is installed into the library with its metadata rewritten for the target path; you can register it with Steam/Epic or keep it as a folder, with no re-download.
- **Mobile** — the embedded HTTP server (default port 5050) serves the phone page. The phone receives files through the page with live progress and cancel; files over 256 MB fall back to the browser's own download.

## Features

| Feature | What it does |
|---|---|
| **Flash transfer** | 4 MB chunks over up to 32 parallel TCP channels (8 by default) — large files use the link instead of one socket |
| **Game transfer** | Steam, Epic, GOG, Battle.net, Ubisoft, EA and Riot libraries, plus standalone game discovery from fixed drives, Downloads and Desktop (Unity, Godot, Java, UWP and Unreal markers) |
| **Add folder** | Pick a game root or a folder containing games; it is added to your library |
| **One-click game install** | Received games appear in the library; register with Steam/Epic or keep as a folder, no re-download |
| **Game covers** | Provider-independent cover lookup from the Steam store and public CDN, cached locally; no API key |
| **Transfer history** | Filter by sent, received or games; search by game, device or folder; covers and file-type icons |
| **Auto-open received location** | The received file's location opens in Explorer automatically (toggle in Settings) |
| **PIN pairing** | 6-digit code shown on both screens; no account, no e-mail, no cloud round trip |
| **Mobile bridge** | Embedded HTTP server and phone UI; send and receive from a phone browser with in-page progress and cancel, nothing to install |
| **Avatars** | Each PC picks one; peers see it in discovery and a send plays the same plane animation on both screens |
| **Six languages** | TR, EN, DE, FR, ES, JA — switches instantly, no restart |
| **Eight themes** | Prism, Midnight, Nordic, Aurora, Sunset, Cyber, Forest, Graphite — all checked at WCAG AA contrast |
| **Quota-free updates** | Resolves the latest release through GitHub's release redirect and `releases.atom`, with the API only as a fallback; a failed check is reported instead of claiming the app is up to date |
| **Single file** | Self-contained win-x64 EXE, no installer and no runtime to install |

## Screenshots

| Game library | Transfer | Settings |
|:--:|:--:|:--:|
| ![Game library](docs/shots/en-games.jpg) | ![Transfer](docs/shots/en-send.jpg) | ![Settings](docs/shots/en-settings.jpg) |

<sub>The screenshots above are English; the interface ships in six languages.</sub>

## Architecture

| Component | Responsibility |
|---|---|
| `MainWindow.xaml` / `MainWindow.xaml.cs` | Single window: Send, Discover, Games, Mobile, History and Settings pages |
| `Services/NetworkDiscovery.cs` | UDP 5002 device discovery |
| `Services/PairingService.cs` | TCP 5003 PIN pairing |
| `Services/FileTransferService.cs` | TCP 5001, chunked transfer with an optional multi-channel pipeline |
| `Services/GameLibraryService.cs` | Provider-based game scan |
| `Services/GameTransferService.cs` | Game transfer and metadata rewrite |
| `Services/GameCoverService.cs` | Steam store/CDN cover lookup and local cache |
| `Services/MobileServer.cs` | Embedded HTTP server (default 5050) and phone UI |
| `Services/HistoryService.cs` | Transfer history |
| `Services/UpdateService.cs` | GitHub Releases update check (release redirect, atom feed, API fallback) |
| `Localization/Loc.cs` | Runtime strings for six languages |
| `ThemeManager.cs` | Eight theme palettes |

## What stays on your network

- **Your files never leave the LAN.** Transfers go directly between the two computers over TCP; nothing is uploaded to a cloud service or to this project. There is no telemetry and no account.
- **Outbound requests are limited.** The only connections outside your network are the optional update check to GitHub (`releases/latest`, `releases.atom`, and `api.github.com` as a last fallback) and game cover artwork from Steam's public store/CDN, cached under `%LOCALAPPDATA%\Dosyaktar\covers`. Transfers work offline.
- **Pairing is explicit.** A computer accepts a transfer only after the 6-digit PIN shown on both screens is confirmed.
- **Firewall rule is scoped.** On launch Dosyaktar ensures an inbound Windows Firewall rule for the running `Dosyaktar.exe` path; the rule is added again if the EXE moves to a new path.
- **Open source.** The full source is in this repository under the MIT license. Report security issues privately as described in [SECURITY.md](SECURITY.md).

## Build from source

Requires the .NET 8 SDK on Windows. Close any running Dosyaktar before building.

```powershell
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar
dotnet build Dosyaktar\Dosyaktar.csproj -c Debug --nologo -v q
dotnet publish Dosyaktar\Dosyaktar.csproj -c Release
```

The single-file EXE ends up under `Dosyaktar\bin\Release\net8.0-windows\win-x64\publish\Dosyaktar.exe`.

Theme contrast is verified with the repository's contrast checker; every palette must stay at WCAG AA (4.5:1) or higher:

```powershell
dotnet run --project tools\contrastcheck
```

## FAQ

**Is Dosyaktar free?** Yes. It is open source under the MIT license; there is no paid tier, account or subscription.

**Do I need internet?** No for transfers: both PCs only need to be on the same Wi‑Fi or Ethernet network. Internet is used only for the optional update check and for fetching game cover art.

**Which Windows versions are supported?** Windows 10 and Windows 11, 64-bit (x64).

**Do both computers need the same version?** Yes. Keep both on the latest release; the Settings page checks for updates.

**Why does Windows ask for administrator rights?** The app runs elevated so it can add an inbound Windows Firewall rule for `Dosyaktar.exe`; the rule is re-added automatically when the EXE moves to a new path.

**Where are received files saved?** To the folder configured in Settings (by default `Downloads\Dosyaktar` under your user profile). The received file's location can open automatically in Explorer (Settings → Open received file location automatically).

**How do game transfers work?** Dosyaktar scans Steam, Epic, GOG, Battle.net, Ubisoft, EA and Riot libraries plus standalone game folders. On the receiving PC the game appears in the library; you can register it with Steam/Epic or keep it as a folder, without downloading it again.

**Does it work with a phone?** Yes. Open the Mobile page, scan the QR code and enter the PIN. The phone page runs in the browser; files up to 256 MB are received in-page with progress and cancel, larger files use the browser's download manager.

**How does the update check work without hitting GitHub rate limits?** It reads the latest release through the `releases/latest` page redirect and the `releases.atom` feed first, so it keeps working when `api.github.com` is rate-limited; the API is only a fallback. If every path fails, the status bar reports a failed check instead of saying the app is up to date.

**Is there a macOS or Linux version?** No. Dosyaktar is a Windows 10/11 (x64) WPF application.

## Roadmap

There is no fixed release schedule. Shipped changes are listed on the [Releases page](https://github.com/muhammertasci11/Dosyaktar/releases). Ideas and bug reports are tracked in [Issues](https://github.com/muhammertasci11/Dosyaktar/issues); open one to shape the next version.

## Contributing

Pull requests and bug reports are welcome. Open an issue first for larger changes, keep each pull request focused, and describe how you tested it. Build with the .NET 8 SDK and confirm the build finishes with 0 errors. New UI strings must be added in all six languages in `Dosyaktar/Resources/strings.json` (EN, DE, FR, ES and JA are required; missing keys fall back to Turkish). For visual changes include a screenshot, and run `dotnet run --project tools\contrastcheck` to confirm contrast stays at 4.5:1 or higher. See [CONTRIBUTING.md](CONTRIBUTING.md) for the full checklist.

## Languages

The interface and these docs ship in six languages. Missing strings fall back to Turkish, never to a raw key.

**English** &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

## Author

**[Muhammer Taşçı](https://muhammertasci11.github.io/)** — Mechatronics Engineering student, software and automation developer.

## License

MIT — see [LICENSE](LICENSE).
