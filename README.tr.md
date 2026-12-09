<div align="center">

<img src="Dosyaktar/Assets/icon.png" width="76" height="76" alt="Dosyaktar" />

# Dosyaktar

**Yerel ağda dosya, klasör ve kurulu oyun transferi. İnternet yok, hesap yok, reklam yok.**

[![Latest release](https://img.shields.io/github/v/release/muhammertasci11/Dosyaktar?style=flat-square&logo=github&label=release)](https://github.com/muhammertasci11/Dosyaktar/releases/latest)
[![Download](https://img.shields.io/badge/download-Dosyaktar.exe-6a3bff?style=flat-square&logo=windows)](https://github.com/muhammertasci11/Dosyaktar/releases/download/v2.5.2/Dosyaktar.exe)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4?style=flat-square&logo=dotnet)
![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d6?style=flat-square&logo=windows)
![Languages](https://img.shields.io/badge/languages-6-0bbfd6?style=flat-square)

[Web sitesi](https://muhammertasci11.github.io/Dosyaktar/)

[English](README.md) &nbsp;·&nbsp; **Türkçe** &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

</div>

<img src="docs/shots/tr-games.jpg" width="100%" alt="Oyun kitaplığı" />

## Nedir

Dosyaktar, aynı Wi-Fi veya Ethernet ağındaki Windows bilgisayarlar arasında dosya, klasör ve **kurulu oyunları** taşır. Hiçbir şey buluta gitmez; kota, yükleme sınırı ve hesap yoktur. İki makinede de aynı tek `.exe` çalışır, kurulum yoktur.

Flash modu dosyaları 8 MB'lik parçalara bölüp **en fazla 32 paralel TCP kanalı** üzerinden taşır (varsayılan 8); büyük aktarımlar tek sokete takılmak yerine hattı doyurur.

## İndir

- **Dosya** — `Dosyaktar.exe`
- **Sürüm** — 2.5.2
- **Boyut** — 77.4 MB (77,366,325 bytes)
- **SHA-256** — `7B573AEF9D3FDF146BF535DE4B0CE61B5C9D0E21F2702D77B4E6015A1F6C2FC9`
- **Sistem** — Windows 10 / 11 (x64)

**[Dosyaktar v2.5.2 indir](https://github.com/muhammertasci11/Dosyaktar/releases/download/v2.5.2/Dosyaktar.exe)**

> İki bilgisayarda da aynı sürüm çalışmalı. İlk açılışta uygulama, LAN portları için Windows Firewall kuralı eklemek üzere bir kez yönetici izni ister.

## Hızlı başlangıç

1. **Başlat** — Dosyaktar'ı iki bilgisayarda da açın.
2. **Keşfet** — karşı cihaz birkaç saniye içinde kendiliğinden görünür.
3. **Eşleştir** — cihaza tıklayın ve iki ekranda görünen 6 haneli PIN'i onaylayın.
4. **Aktar** — dosya veya klasör bırakın ya da Oyunlar sayfasından bir oyun seçin.
5. **Telefon** — Mobil sayfasını açın, QR kodu okutun ve PIN'i girin — uygulama kurmak gerekmez.

## Çalışırken

<img src="docs/shots/dosyaktar-demo.gif?v=2.5.2" width="100%" alt="Tek makinede iki Dosyaktar penceresi: yakındaki cihaz belirir, 6 GB dosya gönderilir, karşı taraf 6 haneli PIN’i kabul eder, ilerleme çubuğu dolar ve durum çubuğunda “Aktarım tamamlandı” yazar." />

<sub>Tek makinede iki Dosyaktar penceresinden kaydedildi: cihazı seç, gönder, kabul et, bitti.</sub>

## Ekran görüntüleri

| Oyun kitaplığı | Aktarım | Ayarlar |
|:--:|:--:|:--:|
| ![Oyun kitaplığı](docs/shots/tr-games.jpg) | ![Aktarım](docs/shots/tr-send.jpg) | ![Ayarlar](docs/shots/tr-settings.jpg) |

## Özellikler

| Özellik | Ne yapar |
|---|---|
| **Flash aktarım** — en fazla 32 paralel TCP kanalı üzerinden 8 MB'lik parçalar (varsayılan 8) | büyük dosyalar tek sokete değil hattın tamamına yayılır |
| **Oyun aktarımı** — Steam, Epic, GOG, Battle.net, Ubisoft, EA, Riot | kurulu kitaplıkları tarar ve oyunu hedef bilgisayarda kaydeder |
| **Tek tıkla oyun kurulumu** — gelen oyunlar kitaplıkta bekler | Steam/Epic'e kaydet veya klasör olarak tut, yeniden indirme yok |
| **Aktarım geçmişi** — gönderilen, alınan veya oyunlara göre filtrele | oyun, cihaz veya klasöre göre ara; kapaklar ve dosya türü simgeleri |
| **Avatarlar** — her bilgisayar bir tane seçer | eşler bunu keşifte görür; gönderimde iki ekranda aynı uçak animasyonu oynar |
| **PIN eşleştirme** — 6 haneli kod | hesap yok, e-posta yok, bulut turu yok |
| **Mobil köprü** — gömülü HTTP sunucusu | telefon tarayıcısından gönder ve al, kurulum yok |
| **Altı dil** — TR, EN, DE, FR, ES, JA | anında değişir, yeniden başlatma yok |
| **Sekiz tema** — Prism, Midnight, Nordic, Aurora, Sunset, Cyber, Forest, Graphite | hepsi WCAG AA kontrastında doğrulandı |
| **Tek dosya** — self-contained win-x64 EXE | kurulum yok, çalışma zamanı kurmak yok |

## Mimari

| Bileşen | Sorumluluk |
|---|---|
| `Services/NetworkDiscovery.cs` | UDP 5002 cihaz keşfi |
| `Services/PairingService.cs` | TCP 5003 PIN eşleştirme |
| `Services/FileTransferService.cs` | TCP 5001, isteğe bağlı çok kanallı aktarım hattı |
| `Services/GameLibraryService.cs` | sağlayıcı bazlı oyun taraması |
| `Services/GameTransferService.cs` | oyun aktarımı ve metadata yeniden yazma |
| `Services/MobileServer.cs` | gömülü HTTP sunucusu (5050) ve telefon arayüzü |
| `Services/HistoryService.cs` | transfer geçmişi |
| `Services/UpdateService.cs` | GitHub Releases güncelleme kontrolü |
| `Localization/Loc.cs` | altı dil için çalışma zamanı metinleri |
| `ThemeManager.cs` | sekiz tema paleti |

## Kaynaktan derleme

.NET 8 SDK gerekir.

```bash
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar/Dosyaktar
dotnet build -c Debug
dotnet publish -c Release
```

Tek dosya EXE çıktısı `bin/Release/net8.0-windows/win-x64/publish/Dosyaktar.exe` altında oluşur.

## Diller

Arayüz ve bu dokümanlar altı dilde gelir. Eksik metin anahtar değil, Türkçe kaynağa düşer.

[English](README.md) &nbsp;·&nbsp; **Türkçe** &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

## Geliştirici

**[Muhammer Taşçı](https://github.com/muhammertasci11)** — Mekatronik Mühendisliği öğrencisi, yazılım ve otomasyon geliştirici.

## Lisans

MIT — [LICENSE](LICENSE) dosyasına bakın.
