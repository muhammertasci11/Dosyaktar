<div align="center">

<img src="Dosyaktar/Assets/icon.png" width="76" height="76" alt="Dosyaktar" />

# Dosyaktar

**Dateien, Ordner und installierte Spiele im lokalen Netz. Kein Internet, kein Konto, keine Werbung.**

[![Latest release](https://img.shields.io/github/v/release/muhammertasci11/Dosyaktar?style=flat-square&logo=github&label=release)](https://github.com/muhammertasci11/Dosyaktar/releases/latest)
[![Download](https://img.shields.io/badge/download-Dosyaktar.exe-6a3bff?style=flat-square&logo=windows)](https://github.com/muhammertasci11/Dosyaktar/releases/download/v2.5.2/Dosyaktar.exe)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4?style=flat-square&logo=dotnet)
![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d6?style=flat-square&logo=windows)
![Languages](https://img.shields.io/badge/languages-6-0bbfd6?style=flat-square)

[Website](https://muhammertasci11.github.io/Dosyaktar/)

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; **Deutsch** &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

</div>

<img src="docs/shots/de-games.jpg" width="100%" alt="Spielebibliothek" />

## Was es ist

Dosyaktar überträgt Dateien, Ordner und **installierte Spiele** zwischen Windows-Rechnern im selben WLAN oder Ethernet. Nichts läuft über die Cloud, also gibt es kein Kontingent, kein Upload-Limit und kein Konto. Auf beiden Rechnern läuft dieselbe einzelne `.exe`; ein Installer ist nicht nötig.

Der Flash-Modus teilt Dateien in 8-MB-Blöcke und überträgt sie über **bis zu 32 parallele TCP-Kanäle** (standardmäßig 8), damit große Transfers die Leitung auslasten statt an einem Socket zu hängen.

## Download

- **Datei** — `Dosyaktar.exe`
- **Version** — 2.5.2
- **Größe** — 77.4 MB (77,366,325 bytes)
- **SHA-256** — `7B573AEF9D3FDF146BF535DE4B0CE61B5C9D0E21F2702D77B4E6015A1F6C2FC9`
- **System** — Windows 10 / 11 (x64)

**[Dosyaktar v2.5.2 herunterladen](https://github.com/muhammertasci11/Dosyaktar/releases/download/v2.5.2/Dosyaktar.exe)**

> Auf beiden Rechnern muss dieselbe Version laufen. Beim ersten Start fragt die App einmalig Administratorrechte ab, um die Windows-Firewall-Regel für die LAN-Ports anzulegen.

## Schnellstart

1. **Starten** — Dosyaktar auf beiden Rechnern öffnen.
2. **Finden** — das andere Gerät erscheint nach wenigen Sekunden von selbst.
3. **Koppeln** — darauf klicken und den 6-stelligen PIN auf beiden Bildschirmen bestätigen.
4. **Übertragen** — Dateien oder Ordner ablegen oder auf der Spiele-Seite ein Spiel wählen.
5. **Telefon** — Mobil-Seite öffnen, QR-Code scannen und PIN eingeben — keine App nötig.

## In Aktion

<img src="docs/shots/dosyaktar-demo.gif?v=2.5.2" width="100%" alt="Zwei Dosyaktar-Fenster auf einem Rechner: ein Gerät in der Nähe erscheint, eine 6-GB-Datei wird gesendet, die Gegenseite bestätigt die 6-stellige PIN, der Fortschrittsbalken füllt sich und die Statusleiste zeigt „Transfer complete“." />

<sub>Aufgenommen mit zwei Dosyaktar-Fenstern auf einem Rechner: Gerät wählen, senden, annehmen, fertig.</sub>

## Ansichten

| Spielebibliothek | Übertragung | Optionen |
|:--:|:--:|:--:|
| ![Spielebibliothek](docs/shots/de-games.jpg) | ![Übertragung](docs/shots/de-send.jpg) | ![Optionen](docs/shots/de-settings.jpg) |

## Funktionen

| Funktion | Wirkung |
|---|---|
| **Flash-Übertragung** — 8-MB-Blöcke über bis zu 32 parallele TCP-Kanäle (standardmäßig 8) | große Dateien lasten die Leitung aus, nicht einen Socket |
| **Spiele übertragen** — Steam, Epic, GOG, Battle.net, Ubisoft, EA, Riot | durchsucht installierte Bibliotheken und trägt das Spiel am Ziel-PC ein |
| **Spiele mit einem Klick installieren** — empfangene Spiele warten in der Bibliothek | bei Steam/Epic registrieren oder als Ordner behalten, kein erneuter Download |
| **Übertragungsverlauf** — nach Gesendet, Empfangen oder Spielen filtern | nach Spiel, Gerät oder Ordner suchen; Cover und Dateityp-Symbole |
| **Avatare** — jeder PC wählt einen | Peers sehen ihn bei der Erkennung; beim Senden läuft auf beiden Bildschirmen dieselbe Flugzeug-Animation |
| **PIN-Kopplung** — 6-stelliger Code | kein Konto, keine E-Mail, kein Umweg über die Cloud |
| **Mobil-Brücke** — eingebetteter HTTP-Server | senden und empfangen im Handy-Browser, nichts zu installieren |
| **Sechs Sprachen** — TR, EN, DE, FR, ES, JA | wechselt sofort, ohne Neustart |
| **Acht Designs** — Prism, Midnight, Nordic, Aurora, Sunset, Cyber, Forest, Graphite | alle auf WCAG-AA-Kontrast geprüft |
| **Eine Datei** — eigenständige win-x64-EXE | kein Installer, keine Runtime-Installation |

## Architektur

| Komponente | Aufgabe |
|---|---|
| `Services/NetworkDiscovery.cs` | UDP 5002 Gerätesuche |
| `Services/PairingService.cs` | TCP 5003 PIN-Kopplung |
| `Services/FileTransferService.cs` | TCP 5001, blockweise Übertragung mit optionaler Mehrkanal-Pipeline |
| `Services/GameLibraryService.cs` | anbieterbasierte Spielesuche |
| `Services/GameTransferService.cs` | Spielübertragung und Metadaten-Neuschreibung |
| `Services/MobileServer.cs` | eingebetteter HTTP-Server (5050) und Handy-Oberfläche |
| `Services/HistoryService.cs` | Übertragungsverlauf |
| `Services/UpdateService.cs` | Update-Prüfung über GitHub Releases |
| `Localization/Loc.cs` | Laufzeittexte für sechs Sprachen |
| `ThemeManager.cs` | acht Design-Paletten |

## Aus dem Quellcode bauen

Erfordert das .NET 8 SDK.

```bash
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar/Dosyaktar
dotnet build -c Debug
dotnet publish -c Release
```

Die Einzeldatei-EXE liegt danach unter `bin/Release/net8.0-windows/win-x64/publish/Dosyaktar.exe`.

## Sprachen

Oberfläche und diese Dokumentation gibt es in sechs Sprachen. Fehlende Texte fallen auf Türkisch zurück, nie auf einen Schlüssel.

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; **Deutsch** &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

## Entwickler

**[Muhammer Taşçı](https://github.com/muhammertasci11)** — Student der Mechatronik, Software- und Automatisierungsentwickler.

## Lizenz

MIT — siehe [LICENSE](LICENSE).
