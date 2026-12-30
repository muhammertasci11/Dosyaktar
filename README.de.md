<div align="center">

<img src="Dosyaktar/Assets/icon.png" width="96" height="96" alt="Dosyaktar" />

# Dosyaktar

**Dateien, Ordner und installierte Spiele im lokalen Netz. Kein Internet, kein Konto, keine Werbung.**

[![Latest release](https://img.shields.io/github/v/release/muhammertasci11/Dosyaktar?style=flat-square&logo=github&label=release)](https://github.com/muhammertasci11/Dosyaktar/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/muhammertasci11/Dosyaktar/total?style=flat-square&label=downloads)](https://github.com/muhammertasci11/Dosyaktar/releases)
[![License: MIT](https://img.shields.io/github/license/muhammertasci11/Dosyaktar?style=flat-square&label=license)](LICENSE)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4?style=flat-square&logo=dotnet)
![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d6?style=flat-square&logo=windows)
![Languages](https://img.shields.io/badge/languages-6-0bbfd6?style=flat-square)

[Webseite](https://muhammertasci11.github.io/Dosyaktar/) &nbsp;·&nbsp; [Download](https://github.com/muhammertasci11/Dosyaktar/releases/latest) &nbsp;·&nbsp; [Releases](https://github.com/muhammertasci11/Dosyaktar/releases) &nbsp;·&nbsp; [Issues](https://github.com/muhammertasci11/Dosyaktar/issues)

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; **Deutsch** &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

</div>

<p align="center">
  <img src="docs/shots/dosyaktar-demo.gif?v=2.5.4b" width="900" alt="Zwei Dosyaktar-Fenster auf einem Rechner: ein Gerät in der Nähe erscheint, eine 6-GB-Datei wird gesendet, die Gegenseite bestätigt die 6-stellige PIN, der Fortschrittsbalken füllt sich und die Statusleiste zeigt „Transfer complete“." />
</p>

<p align="center"><sub>Aufgenommen mit zwei Dosyaktar-Fenstern auf einem Rechner: Gerät wählen, senden, annehmen, fertig.</sub></p>

Dosyaktar überträgt Dateien, Ordner und **installierte Spiele** zwischen Windows-Rechnern im selben WLAN- oder Ethernet-Netz. Nichts wird in einen Cloud-Dienst hochgeladen, also gibt es kein Kontingent, kein Konto und keinen Server dazwischen. Auf beiden Rechnern läuft dieselbe einzelne `Dosyaktar.exe`; es gibt keinen Installer und keine Runtime zu installieren.

> **Offizielle Links**
>
> - Webseite: [muhammertasci11.github.io/Dosyaktar](https://muhammertasci11.github.io/Dosyaktar/)
> - Code: [github.com/muhammertasci11/Dosyaktar](https://github.com/muhammertasci11/Dosyaktar)
> - Downloads: nur über die [Releases-Seite](https://github.com/muhammertasci11/Dosyaktar/releases). Die Webseite verlinkt ebenfalls dorthin.

## Warum Dosyaktar

- **Lokal konzipiert.** Dateien wandern direkt über Ihr WLAN- oder Ethernet-Netz; nichts läuft über einen Cloud-Dienst, ein Konto oder ein Upload-Kontingent.
- **Für große Dateien gebaut.** Bei aktivem Flash-Modus werden Dateien in 4-MB-Blöcke geteilt und über bis zu 32 parallele TCP-Kanäle (standardmäßig 8) übertragen, damit ein Transfer die Leitung statt eines einzelnen Sockets nutzt.
- **Spiele kommen fertig an.** Dosyaktar durchsucht Steam-, Epic-, GOG-, Battle.net-, Ubisoft-, EA- und Riot-Bibliotheken sowie eigenständige Spielordner und trägt ein empfangenes Spiel am Ziel-PC ein oder behält es als Ordner.
- **Ihr Telefon macht mit.** Mobil-Seite öffnen, QR-Code scannen und PIN eingeben; der Handy-Browser sendet und empfängt Dateien, ohne dass eine App installiert wird.
- **Klein, eigenständig und Ihres.** Eine `.exe`, sechs Sprachen, acht auf WCAG-AA-Kontrast geprüfte Designs und eine Update-Prüfung, die ohne das GitHub-API-Kontingent funktioniert.

## Schnellstart

1. **Starten** — `Dosyaktar.exe` auf beiden Rechnern öffnen. Beide brauchen dieselbe Version.
2. **Finden** — der andere Rechner erscheint innerhalb weniger Sekunden in der Geräteliste.
3. **Koppeln** — darauf klicken und die auf beiden Bildschirmen angezeigte 6-stellige PIN bestätigen.
4. **Übertragen** — Dateien oder Ordner ablegen oder auf der Spiele-Seite ein Spiel wählen.
5. **Telefon** — Mobil-Seite öffnen, QR-Code scannen und PIN eingeben; keine App nötig.

## Download

<p align="center">
  <a href="https://github.com/muhammertasci11/Dosyaktar/releases/latest/download/Dosyaktar.exe"><img src="https://img.shields.io/badge/Download-Dosyaktar.exe-6a3bff?style=for-the-badge&amp;logo=windows&amp;logoColor=white" alt="Dosyaktar.exe herunterladen"></a>
</p>

- **Datei** — `Dosyaktar.exe`
- **Version** — [2.5.4](https://github.com/muhammertasci11/Dosyaktar/releases/tag/v2.5.4)
- **Größe** — 77,4 MB (77.480.182 Bytes)
- **SHA-256** — `624087DD1C1AB43BCF2E8E2BCE8BF5EB77E02F4B1FC3CB9B79249BBE0A3BFE3B`
- **System** — Windows 10 / 11 (x64)
- **Lizenz** — MIT

> Auf beiden Rechnern muss dieselbe Version laufen. Die Release-Version fragt beim Start Administratorrechte ab (UAC), damit sie die Windows-Firewall-Regel für `Dosyaktar.exe` hinzufügen kann. Die ausführbare Datei ist noch nicht code-signiert; Windows SmartScreen kann daher beim ersten Start warnen. Prüfen Sie vor dem Ausführen die oben aufgeführte SHA-256.

### Download prüfen

Jede Version wird aus dem getaggten Quellcode gebaut. Öffnen Sie nach dem Herunterladen von `Dosyaktar.exe` PowerShell im Download-Ordner und führen Sie aus:

```powershell
(Get-FileHash .\Dosyaktar.exe -Algorithm SHA256).Hash
```

Der ausgegebene Hash muss mit der SHA-256 oben übereinstimmen (Groß-/Kleinschreibung egal). Weicht er ab, löschen Sie die Datei und laden Sie sie erneut von der [Releases-Seite](https://github.com/muhammertasci11/Dosyaktar/releases) herunter. Ältere Versionen stehen dort mit eigenen Hinweisen und Hashes.

## So funktioniert es

```mermaid
flowchart LR
    A["PC A<br/>Dosyaktar.exe"] -.->|"UDP 5002 Erkennung"| B["PC B<br/>Dosyaktar.exe"]
    A -->|"TCP 5003 · 6-stellige PIN-Kopplung"| B
    A ==>|"TCP 5001 · 4-MB-Blöcke, bis zu 32 Kanäle"| B
    P["Handy-Browser"] -->|"HTTP 5050 · Mobil-Seite"| A
    B --> R["Empfangsordner"]
    B --> G["Steam- / Epic- / Bibliothekseintrag"]
```

- **Erkennung** — jede Kopie meldet sich per UDP 5002 an und hält für jeden Peer die frischeste Adresse; hat ein Gerät mehrere Netzwerkkarten, werden Ethernet vor WLAN und das lokale Subnetz bevorzugt. Geräte erscheinen innerhalb von Sekunden und brauchen keine Konfiguration.
- **Kopplung** — vor einer Übertragung zeigen beide Bildschirme dieselbe 6-stellige PIN. Nichts wird angenommen, bis Sie sie bestätigen; es gibt kein Konto und keinen Umweg über die Cloud.
- **Übertragung** — Dateien und Ordner laufen über TCP 5001. Bei aktivem Flash-Modus werden sie in 4-MB-Blöcke geteilt und über bis zu 32 parallele Kanäle (standardmäßig 8) gestreamt; das Fenster zeigt Fortschritt und Restzeit, Übertragungen lassen sich abbrechen. Aktuelle Übertragungen stehen im Verlauf.
- **Spiele** — Dosyaktar durchsucht installierte Bibliotheken (Steam, Epic, GOG, Battle.net, Ubisoft, EA, Riot) und eigenständige Spielordner. Ein empfangenes Spiel wird mit für den Zielpfad neu geschriebenen Metadaten in die Bibliothek installiert; Sie können es bei Steam/Epic registrieren oder als Ordner behalten, ohne erneuten Download.
- **Mobil** — der eingebettete HTTP-Server (Standardport 5050) liefert die Handy-Seite. Das Telefon empfängt Dateien über die Seite mit Live-Fortschritt und Abbruch; Dateien über 256 MB fallen auf den Download-Manager des Browsers zurück.

## Funktionen

| Funktion | Wirkung |
|---|---|
| **Flash-Übertragung** | 4-MB-Blöcke über bis zu 32 parallele TCP-Kanäle (standardmäßig 8) — große Dateien nutzen die Leitung statt eines Sockets |
| **Spiele übertragen** | Steam-, Epic-, GOG-, Battle.net-, Ubisoft-, EA- und Riot-Bibliotheken sowie eigenständige Spielerkennung auf festen Laufwerken, in Downloads und auf dem Desktop (Unity-, Godot-, Java-, UWP- und Unreal-Marker) |
| **Ordner hinzufügen** | Einen Spielstamm oder einen Ordner mit Spielen wählen; er wird der Bibliothek hinzugefügt |
| **Spiel mit einem Klick installieren** | Empfangene Spiele erscheinen in der Bibliothek; bei Steam/Epic registrieren oder als Ordner behalten, kein erneuter Download |
| **Spiel-Cover** | Anbieterunabhängige Cover-Suche im Steam-Store und öffentlichen CDN, lokal zwischengespeichert; kein API-Schlüssel |
| **Übertragungsverlauf** | Nach Gesendet, Empfangen oder Spielen filtern; nach Spiel, Gerät oder Ordner suchen; Cover und Dateityp-Symbole |
| **Empfangenen Speicherort automatisch öffnen** | Der Speicherort der empfangenen Datei öffnet sich automatisch im Explorer (in den Optionen umschaltbar) |
| **PIN-Kopplung** | 6-stelliger Code auf beiden Bildschirmen; kein Konto, keine E-Mail, kein Umweg über die Cloud |
| **Mobil-Brücke** | Eingebetteter HTTP-Server und Handy-Oberfläche; vom Handy-Browser mit Fortschritt in der Seite und Abbruch senden und empfangen, nichts zu installieren |
| **Avatare** | Jeder PC wählt einen; Peers sehen ihn bei der Erkennung und beim Senden läuft auf beiden Bildschirmen dieselbe Flugzeug-Animation |
| **Sechs Sprachen** | TR, EN, DE, FR, ES, JA — wechselt sofort, ohne Neustart |
| **Acht Designs** | Prism, Midnight, Nordic, Aurora, Sunset, Cyber, Forest, Graphite — alle auf WCAG-AA-Kontrast geprüft |
| **Kontingentfreie Updates** | Ermittelt die neueste Version über die Release-Weiterleitung von GitHub und `releases.atom`, die API dient nur als Rückfall; eine fehlgeschlagene Prüfung wird gemeldet, statt die App als aktuell auszugeben |
| **Eine Datei** | Eigenständige win-x64-EXE, kein Installer und keine Runtime-Installation |

## Ansichten

| Spielebibliothek | Übertragung | Optionen |
|:--:|:--:|:--:|
| ![Spielebibliothek](docs/shots/de-games.jpg) | ![Übertragung](docs/shots/de-send.jpg) | ![Optionen](docs/shots/de-settings.jpg) |

<sub>Die Screenshots oben sind auf Deutsch; die Oberfläche gibt es in sechs Sprachen.</sub>

## Architektur

| Komponente | Aufgabe |
|---|---|
| `MainWindow.xaml` / `MainWindow.xaml.cs` | Ein Fenster: Seiten Senden, Entdecken, Spiele, Mobil, Verlauf und Optionen |
| `Services/NetworkDiscovery.cs` | UDP 5002 Gerätesuche |
| `Services/PairingService.cs` | TCP 5003 PIN-Kopplung |
| `Services/FileTransferService.cs` | TCP 5001, blockweise Übertragung mit optionaler Mehrkanal-Pipeline |
| `Services/GameLibraryService.cs` | anbieterbasierte Spielesuche |
| `Services/GameTransferService.cs` | Spielübertragung und Metadaten-Neuschreibung |
| `Services/GameCoverService.cs` | Cover-Suche im Steam-Store/CDN und lokaler Cache |
| `Services/MobileServer.cs` | eingebetteter HTTP-Server (standardmäßig 5050) und Handy-Oberfläche |
| `Services/HistoryService.cs` | Übertragungsverlauf |
| `Services/UpdateService.cs` | Update-Prüfung über GitHub Releases (Release-Weiterleitung, Atom-Feed, API-Rückfall) |
| `Localization/Loc.cs` | Laufzeittexte für sechs Sprachen |
| `ThemeManager.cs` | acht Design-Paletten |

## Was im eigenen Netz bleibt

- **Ihre Dateien verlassen das LAN nie.** Übertragungen laufen direkt zwischen den beiden Rechnern über TCP; nichts wird in einen Cloud-Dienst oder an dieses Projekt hochgeladen. Es gibt keine Telemetrie und kein Konto.
- **Ausgehende Anfragen sind begrenzt.** Die einzigen Verbindungen außerhalb Ihres Netzes sind die optionale Update-Prüfung bei GitHub (`releases/latest`, `releases.atom` und als letzter Rückfall `api.github.com`) sowie Spiel-Cover-Grafiken aus dem öffentlichen Steam-Store/CDN, zwischengespeichert unter `%LOCALAPPDATA%\Dosyaktar\covers`. Übertragungen funktionieren offline.
- **Kopplung ist ausdrücklich.** Ein Rechner nimmt eine Übertragung erst an, nachdem die auf beiden Bildschirmen gezeigte 6-stellige PIN bestätigt wurde.
- **Firewall-Regel ist eingegrenzt.** Beim Start stellt Dosyaktar sicher, dass eine eingehende Windows-Firewall-Regel für den laufenden `Dosyaktar.exe`-Pfad existiert; wird die EXE an einen neuen Pfad verschoben, wird die Regel erneut angelegt.
- **Open Source.** Der vollständige Quellcode liegt unter der MIT-Lizenz in diesem Repository. Sicherheitsprobleme bitte privat melden, wie in [SECURITY.md](SECURITY.md) beschrieben.

## Aus dem Quellcode bauen

Erfordert das .NET 8 SDK unter Windows. Schließen Sie vor dem Bau eventuell laufende Dosyaktar-Instanzen.

```powershell
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar
dotnet build Dosyaktar\Dosyaktar.csproj -c Debug --nologo -v q
dotnet publish Dosyaktar\Dosyaktar.csproj -c Release
```

Die Einzeldatei-EXE liegt danach unter `Dosyaktar\bin\Release\net8.0-windows\win-x64\publish\Dosyaktar.exe`.

Der Theme-Kontrast wird mit dem Kontrastprüfer des Repositorys geprüft; jede Palette muss bei WCAG AA (4,5:1) oder höher bleiben:

```powershell
dotnet run --project tools\contrastcheck
```

## FAQ

**Ist Dosyaktar kostenlos?** Ja. Es ist unter der MIT-Lizenz Open Source; es gibt keine Bezahlstufe, kein Konto und kein Abonnement.

**Brauche ich Internet?** Für Übertragungen nein: Beide PCs müssen nur im selben WLAN- oder Ethernet-Netz sein. Das Internet wird nur für die optionale Update-Prüfung und das Laden von Spiel-Cover-Grafiken genutzt.

**Welche Windows-Versionen werden unterstützt?** Windows 10 und Windows 11, 64 Bit (x64).

**Müssen beide Rechner dieselbe Version haben?** Ja. Halten Sie beide auf der neuesten Version; die Optionsseite prüft auf Updates.

**Warum fragt Windows nach Administratorrechten?** Die App läuft erhöht, damit sie eine eingehende Windows-Firewall-Regel für `Dosyaktar.exe` hinzufügen kann; die Regel wird automatisch neu angelegt, wenn die EXE an einen neuen Pfad verschoben wird.

**Wohin werden empfangene Dateien gespeichert?** In den in den Optionen eingestellten Ordner (standardmäßig `Downloads\Dosyaktar` in Ihrem Benutzerprofil). Der Speicherort der empfangenen Datei kann automatisch im Explorer geöffnet werden (Optionen → Speicherort der empfangenen Datei automatisch öffnen).

**Wie funktioniert die Spielübertragung?** Dosyaktar durchsucht Steam-, Epic-, GOG-, Battle.net-, Ubisoft-, EA- und Riot-Bibliotheken sowie eigenständige Spielordner. Auf dem Empfangs-PC erscheint das Spiel in der Bibliothek; Sie können es bei Steam/Epic registrieren oder als Ordner behalten, ohne es erneut herunterzuladen.

**Funktioniert es mit einem Telefon?** Ja. Mobil-Seite öffnen, QR-Code scannen und PIN eingeben. Die Handy-Seite läuft im Browser; Dateien bis 256 MB werden mit Fortschritt und Abbruch direkt in der Seite empfangen, größere Dateien nutzen den Download-Manager des Browsers.

**Wie umgeht die Update-Prüfung die GitHub-Ratenlimits?** Sie liest die neueste Version zuerst über die Weiterleitung der Seite `releases/latest` und den Feed `releases.atom` und funktioniert damit weiter, wenn `api.github.com` gedrosselt ist; die API ist nur ein Rückfall. Scheitern alle Wege, meldet die Statusleiste eine fehlgeschlagene Prüfung, statt die App als aktuell zu bezeichnen.

**Gibt es eine macOS- oder Linux-Version?** Nein. Dosyaktar ist eine WPF-Anwendung für Windows 10/11 (x64).

## Roadmap

Es gibt keinen festen Veröffentlichungsplan. Ausgelieferte Änderungen stehen auf der [Releases-Seite](https://github.com/muhammertasci11/Dosyaktar/releases). Ideen und Fehlerberichte werden in den [Issues](https://github.com/muhammertasci11/Dosyaktar/issues) gesammelt; öffnen Sie dort ein Issue, um die nächste Version mitzugestalten.

## Mitwirken

Pull Requests und Fehlerberichte sind willkommen. Öffnen Sie für größere Änderungen zuerst ein Issue, halten Sie jeden Pull Request fokussiert und beschreiben Sie, wie Sie ihn getestet haben. Bauen Sie mit dem .NET 8 SDK und prüfen Sie, dass der Build mit 0 Fehlern endet. Neue Oberflächentexte müssen in allen sechs Sprachen in `Dosyaktar/Resources/strings.json` eingetragen werden (EN, DE, FR, ES und JA sind Pflicht; fehlende Schlüssel fallen auf Türkisch zurück). Fügen Sie bei visuellen Änderungen einen Screenshot bei und führen Sie `dotnet run --project tools\contrastcheck` aus, um zu prüfen, dass der Kontrast bei 4,5:1 oder höher bleibt. Die vollständige Checkliste steht in [CONTRIBUTING.md](CONTRIBUTING.md).

## Sprachen

Oberfläche und diese Dokumentation gibt es in sechs Sprachen. Fehlende Texte fallen auf Türkisch zurück, nie auf einen Schlüssel.

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; **Deutsch** &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

## Entwickler

**[Muhammer Taşçı](https://muhammertasci11.github.io/)** — Student der Mechatronik, Software- und Automatisierungsentwickler.

## Lizenz

MIT — siehe [LICENSE](LICENSE).
