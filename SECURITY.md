# Security Policy

## Supported versions

Security fixes are released for the latest version on the `main` branch. Please reproduce a problem on the latest release before reporting it.

## Reporting a vulnerability

Please do not open a public issue for a vulnerability.

Use GitHub's private vulnerability reporting on this repository: open the **Security** tab and choose **Report a vulnerability**. If that option is unavailable, open a minimal issue asking for a private contact channel, without technical details or exploit steps.

Include the affected version, Windows version, steps to reproduce, the impact you expect and, if you have one, a suggested fix. We will acknowledge the report as soon as possible and keep you updated until it is resolved.

## Scope and design

Dosyaktar is a local-network file and game transfer tool for Windows. Its security model:

- **Direct LAN transfers.** Files and folders move over TCP between peers on the same network; no project-operated server or cloud storage stores them.
- **Explicit pairing.** A transfer requires confirming a 6-digit PIN displayed on both screens before data is accepted.
- **Discovery on the local network.** Peers announce themselves with UDP broadcast on port 5002; pairing uses TCP 5003 and transfers use TCP 5001. The embedded phone server listens on HTTP port 5050 (configurable).
- **No accounts or telemetry.** There is no login, analytics or tracking. The app stores settings in `%APPDATA%\Dosyaktar\settings.json`, covers in `%LOCALAPPDATA%\Dosyaktar\covers` and history locally.
- **Limited outbound requests.** Outbound connections are the update check to GitHub (`releases/latest`, `releases.atom` and, only as a fallback, `api.github.com`) and game cover art from Steam's public store/CDN.
- **Administrator rights.** The release manifest requests `requireAdministrator` because launching it ensures an inbound Windows Firewall rule scoped to the running `Dosyaktar.exe` path. Review builds may use `app.asinvoker.manifest` for unattended UI checks; release builds must keep `app.manifest`.
- **Unsigned binary.** The release executable is not code-signed yet. Verify the SHA-256 published in the README or release notes before running a download, and only download from the official [Releases page](https://github.com/muhammertasci11/Dosyaktar/releases).

Reports about the local network protocol, pairing flow, mobile server, update check or the game metadata rewrite are all in scope. Out-of-scope reports include vulnerabilities that require an already compromised machine or physical access to an unlocked, elevated session, and findings in third-party Windows components themselves.
