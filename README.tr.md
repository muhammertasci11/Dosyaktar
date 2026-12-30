<div align="center">

<img src="Dosyaktar/Assets/icon.png" width="96" height="96" alt="Dosyaktar" />

# Dosyaktar

**Yerel ağda dosya, klasör ve kurulu oyun transferi. İnternet yok, hesap yok, reklam yok.**

[![Latest release](https://img.shields.io/github/v/release/muhammertasci11/Dosyaktar?style=flat-square&logo=github&label=release)](https://github.com/muhammertasci11/Dosyaktar/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/muhammertasci11/Dosyaktar/total?style=flat-square&label=downloads)](https://github.com/muhammertasci11/Dosyaktar/releases)
[![License: MIT](https://img.shields.io/github/license/muhammertasci11/Dosyaktar?style=flat-square&label=license)](LICENSE)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4?style=flat-square&logo=dotnet)
![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d6?style=flat-square&logo=windows)
![Languages](https://img.shields.io/badge/languages-6-0bbfd6?style=flat-square)

[Web sitesi](https://muhammertasci11.github.io/Dosyaktar/) &nbsp;·&nbsp; [İndir](https://github.com/muhammertasci11/Dosyaktar/releases/latest) &nbsp;·&nbsp; [Sürümler](https://github.com/muhammertasci11/Dosyaktar/releases) &nbsp;·&nbsp; [Sorunlar](https://github.com/muhammertasci11/Dosyaktar/issues)

[English](README.md) &nbsp;·&nbsp; **Türkçe** &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

</div>

<p align="center">
  <img src="docs/shots/dosyaktar-demo.gif?v=2.5.4b" width="900" alt="Tek makinede iki Dosyaktar penceresi: yakındaki cihaz belirir, 6 GB dosya gönderilir, karşı taraf 6 haneli PIN’i kabul eder, ilerleme çubuğu dolar ve durum çubuğunda “Aktarım tamamlandı” yazar." />
</p>

<p align="center"><sub>Tek makinede iki Dosyaktar penceresinden kaydedildi: cihazı seç, gönder, kabul et, bitti.</sub></p>

Dosyaktar, aynı Wi‑Fi veya Ethernet ağındaki Windows bilgisayarlar arasında dosya, klasör ve **kurulu oyunları** taşır. Hiçbir şey bir bulut hizmetine yüklenmez; kota, hesap ve arada sunucu yoktur. İki bilgisayarda da aynı tek `Dosyaktar.exe` çalışır; kurulum ve çalışma zamanı kurmak gerekmez.

> **Resmî bağlantılar**
>
> - Web sitesi: [muhammertasci11.github.io/Dosyaktar](https://muhammertasci11.github.io/Dosyaktar/)
> - Kod: [github.com/muhammertasci11/Dosyaktar](https://github.com/muhammertasci11/Dosyaktar)
> - İndirme: yalnızca [Sürümler sayfasından](https://github.com/muhammertasci11/Dosyaktar/releases). Web sitesi de oraya bağlanır.

## Neden Dosyaktar

- **Tasarımı gereği yerel.** Dosyalar Wi‑Fi veya Ethernet ağınız üzerinden doğrudan gider; hiçbir şey bulut hizmetinden, hesaptan veya yükleme kotasından geçmez.
- **Büyük dosyalar için.** Flash modu açıkken dosyalar 4 MB'lik parçalara bölünür ve en fazla 32 paralel TCP kanalından taşınır (varsayılan 8); böylece aktarım tek soket yerine hattın tamamını kullanır.
- **Oyunlar hazır gelir.** Dosyaktar Steam, Epic, GOG, Battle.net, Ubisoft, EA ve Riot kitaplıklarını ve tek başına duran oyun klasörlerini tarar; alınan oyunu hedef bilgisayarda kaydeder veya klasör olarak tutar.
- **Telefonunuz da katılır.** Mobil sayfasını açın, QR kodunu okutun ve PIN'i girin; telefon tarayıcısı uygulama kurmadan dosya gönderir ve alır.
- **Küçük, kendi kendine yeter ve sizin.** Tek `.exe`, altı dil, WCAG AA kontrastında doğrulanmış sekiz tema ve GitHub API kotası olmadan çalışan güncelleme kontrolü.

## Hızlı başlangıç

1. **Başlat** — `Dosyaktar.exe`'yi iki bilgisayarda da açın. İkisinde de aynı sürüm olmalı.
2. **Keşfet** — karşı bilgisayar birkaç saniye içinde cihaz listesinde görünür.
3. **Eşleştir** — cihaza tıklayın ve iki ekranda görünen 6 haneli PIN'i onaylayın.
4. **Aktar** — dosya veya klasör bırakın ya da Oyunlar sayfasından bir oyun seçin.
5. **Telefon** — Mobil sayfasını açın, QR kodunu okutun ve PIN'i girin; uygulama kurmak gerekmez.

## İndir

<p align="center">
  <a href="https://github.com/muhammertasci11/Dosyaktar/releases/latest/download/Dosyaktar.exe"><img src="https://img.shields.io/badge/Download-Dosyaktar.exe-6a3bff?style=for-the-badge&amp;logo=windows&amp;logoColor=white" alt="Dosyaktar.exe indir"></a>
</p>

- **Dosya** — `Dosyaktar.exe`
- **Sürüm** — [2.5.4](https://github.com/muhammertasci11/Dosyaktar/releases/tag/v2.5.4)
- **Boyut** — 77,4 MB (77.480.182 bayt)
- **SHA-256** — `624087DD1C1AB43BCF2E8E2BCE8BF5EB77E02F4B1FC3CB9B79249BBE0A3BFE3B`
- **Sistem** — Windows 10 / 11 (x64)
- **Lisans** — MIT

> İki bilgisayarda da aynı sürüm çalışmalı. Sürüm derlemesi açılışta yönetici izni ister (UAC); böylece `Dosyaktar.exe` için Windows Güvenlik Duvarı kuralını ekleyebilir. Çalıştırılabilir dosya henüz kod imzalı değil, bu yüzden Windows SmartScreen ilk açılışta uyarı gösterebilir; çalıştırmadan önce yukarıdaki SHA-256'yı doğrulayın.

### İndirmeyi doğrula

Her sürüm etiketli kaynaktan derlenir. `Dosyaktar.exe` indirildikten sonra indirme klasöründe PowerShell açın ve şunu çalıştırın:

```powershell
(Get-FileHash .\Dosyaktar.exe -Algorithm SHA256).Hash
```

Yazdırılan hash yukarıdaki SHA-256 ile aynı olmalıdır (büyük/küçük harf fark etmez). Farklıysa dosyayı silin ve [Sürümler sayfasından](https://github.com/muhammertasci11/Dosyaktar/releases) yeniden indirin. Eski sürümler kendi notları ve hash'leriyle orada listelenir.

## Nasıl çalışır

```mermaid
flowchart LR
    A["PC A<br/>Dosyaktar.exe"] -.->|"UDP 5002 keşif"| B["PC B<br/>Dosyaktar.exe"]
    A -->|"TCP 5003 · 6 haneli PIN eşleştirme"| B
    A ==>|"TCP 5001 · 4 MB parçalar, en fazla 32 kanal"| B
    P["Telefon tarayıcısı"] -->|"HTTP 5050 · Mobil sayfa"| A
    B --> R["Alma klasörü"]
    B --> G["Steam / Epic / kitaplık kaydı"]
```

- **Keşif** — her kopya UDP 5002'de kendini duyurur ve her eş için en taze adresi saklar; cihazın birden çok ağ kartı varsa Ethernet'i Wi‑Fi'ye ve yerel alt ağı tercih eder. Cihazlar birkaç saniye içinde görünür ve ayar gerektirmez.
- **Eşleştirme** — aktarımdan önce iki ekranda da aynı 6 haneli PIN görünür. Siz onaylamadan hiçbir şey kabul edilmez; hesap yoktur, buluta gidiş dönüş yoktur.
- **Aktarım** — dosyalar ve klasörler TCP 5001 üzerinden gider. Flash modu açıkken 4 MB'lik parçalara bölünür ve en fazla 32 paralel kanaldan (varsayılan 8) akıtılır; pencere ilerlemeyi ve kalan süreyi gösterir, aktarımlar iptal edilebilir. Son aktarımlar Geçmiş'te listelenir.
- **Oyunlar** — Dosyaktar kurulu kitaplıkları (Steam, Epic, GOG, Battle.net, Ubisoft, EA, Riot) ve tek başına duran oyun klasörlerini tarar. Alınan oyun, üst verisi hedef yol için yeniden yazılarak kitaplığa kurulur; Steam/Epic'e kaydedebilir veya klasör olarak tutabilirsiniz; yeniden indirme yoktur.
- **Mobil** — gömülü HTTP sunucusu (varsayılan port 5050) telefon sayfasını sunar. Telefon dosyaları sayfa içinde canlı ilerleme ve iptal ile alır; 256 MB üzerindeki dosyalar tarayıcının kendi indirmesine düşer.

## Özellikler

| Özellik | Ne yapar |
|---|---|
| **Flash aktarım** | En fazla 32 paralel TCP kanalı üzerinden 4 MB'lik parçalar (varsayılan 8) — büyük dosyalar tek soket yerine hattın tamamını kullanır |
| **Oyun aktarımı** | Steam, Epic, GOG, Battle.net, Ubisoft, EA ve Riot kitaplıkları; ayrıca sabit sürücüler, İndirilenler ve Masaüstü'nden tek başına oyun keşfi (Unity, Godot, Java, UWP ve Unreal işaretçileri) |
| **Klasör ekle** | Bir oyun kökü veya içinde oyun bulunan bir klasör seçin; kitaplığa eklenir |
| **Tek tıkla oyun kurulumu** | Alınan oyunlar kitaplıkta görünür; Steam/Epic'e kaydedin veya klasör olarak tutun, yeniden indirme yok |
| **Oyun kapakları** | Sağlayıcıdan bağımsız, Steam mağazası ve genel CDN'den kapak araması; yerel önbellek, API anahtarı yok |
| **Aktarım geçmişi** | Gönderilen, alınan veya oyunlara göre filtreleyin; oyun, cihaz veya klasöre göre arayın; kapaklar ve dosya türü simgeleri |
| **Alınan konumu otomatik aç** | Alınan dosyanın konumu Explorer'da otomatik açılır (Ayarlar'da açılıp kapanır) |
| **PIN eşleştirme** | İki ekranda da gösterilen 6 haneli kod; hesap yok, e-posta yok, bulut turu yok |
| **Mobil köprü** | Gömülü HTTP sunucusu ve telefon arayüzü; telefon tarayıcısından sayfa içi ilerleme ve iptalle gönderin ve alın, kurulum yok |
| **Avatarlar** | Her PC bir tane seçer; eşler bunu keşifte görür ve gönderimde iki ekranda aynı uçak animasyonu oynar |
| **Altı dil** | TR, EN, DE, FR, ES, JA — anında değişir, yeniden başlatma yok |
| **Sekiz tema** | Prism, Midnight, Nordic, Aurora, Sunset, Cyber, Forest, Graphite — hepsi WCAG AA kontrastında doğrulandı |
| **Kotasız güncellemeler** | En son sürümü GitHub'ın sürüm yönlendirmesi ve `releases.atom` üzerinden bulur, API yalnızca yedektir; başarısız kontrol "güncel" demek yerine bildirilir |
| **Tek dosya** | Kendi kendine yeter win-x64 EXE, kurulum yok, çalışma zamanı kurmak yok |

## Ekran görüntüleri

| Oyun kitaplığı | Aktarım | Ayarlar |
|:--:|:--:|:--:|
| ![Oyun kitaplığı](docs/shots/tr-games.jpg) | ![Aktarım](docs/shots/tr-send.jpg) | ![Ayarlar](docs/shots/tr-settings.jpg) |

<sub>Yukarıdaki ekran görüntüleri Türkçedir; arayüz altı dilde gelir.</sub>

## Mimari

| Bileşen | Sorumluluk |
|---|---|
| `MainWindow.xaml` / `MainWindow.xaml.cs` | Tek pencere: Gönder, Keşfet, Oyunlar, Mobil, Geçmiş ve Ayarlar sayfaları |
| `Services/NetworkDiscovery.cs` | UDP 5002 cihaz keşfi |
| `Services/PairingService.cs` | TCP 5003 PIN eşleştirme |
| `Services/FileTransferService.cs` | TCP 5001, isteğe bağlı çok kanallı aktarım hattıyla parçalı aktarım |
| `Services/GameLibraryService.cs` | Sağlayıcı bazlı oyun taraması |
| `Services/GameTransferService.cs` | Oyun aktarımı ve üst veri yeniden yazma |
| `Services/GameCoverService.cs` | Steam mağaza/CDN kapak araması ve yerel önbellek |
| `Services/MobileServer.cs` | Gömülü HTTP sunucusu (varsayılan 5050) ve telefon arayüzü |
| `Services/HistoryService.cs` | Aktarım geçmişi |
| `Services/UpdateService.cs` | GitHub Releases güncelleme kontrolü (sürüm yönlendirmesi, atom akışı, API yedeği) |
| `Localization/Loc.cs` | Altı dil için çalışma zamanı metinleri |
| `ThemeManager.cs` | Sekiz tema paleti |

## Ağınızda kalanlar

- **Dosyalarınız LAN'dan çıkmaz.** Aktarımlar iki bilgisayar arasında TCP üzerinden doğrudan gider; hiçbir şey bir bulut hizmetine veya bu projeye yüklenmez. Telemetri ve hesap yoktur.
- **Dışa giden istekler sınırlıdır.** Ağınız dışına yapılan tek bağlantılar isteğe bağlı GitHub güncelleme kontrolü (`releases/latest`, `releases.atom` ve son yedek olarak `api.github.com`) ve Steam'in genel mağaza/CDN'sinden oyun kapağı görselleridir; kapaklar `%LOCALAPPDATA%\Dosyaktar\covers` altında önbelleğe alınır. Aktarımlar çevrimdışı çalışır.
- **Eşleştirme açıktır.** Bir bilgisayar, iki ekranda görünen 6 haneli PIN onaylanmadan aktarım kabul etmez.
- **Güvenlik duvarı kuralı kapsamlıdır.** Açılışta Dosyaktar, çalışan `Dosyaktar.exe` yolu için gelen bağlantılara bir Windows Güvenlik Duvarı kuralı ekler; EXE yeni bir yola taşınırsa kural yeniden eklenir.
- **Açık kaynak.** Tam kaynak MIT lisansıyla bu depodadır. Güvenlik sorunlarını [SECURITY.md](SECURITY.md)'de anlatıldığı gibi özel olarak bildirin.

## Kaynaktan derleme

Windows'ta .NET 8 SDK gerekir. Derlemeden önce çalışan Dosyaktar varsa kapatın.

```powershell
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar
dotnet build Dosyaktar\Dosyaktar.csproj -c Debug --nologo -v q
dotnet publish Dosyaktar\Dosyaktar.csproj -c Release
```

Tek dosya EXE `Dosyaktar\bin\Release\net8.0-windows\win-x64\publish\Dosyaktar.exe` altında oluşur.

Tema kontrastı depodaki kontrast denetleyicisiyle doğrulanır; her palet WCAG AA (4.5:1) veya üzerinde kalmalıdır:

```powershell
dotnet run --project tools\contrastcheck
```

## SSS

**Dosyaktar ücretsiz mi?** Evet. MIT lisansıyla açık kaynak; ücretli katman, hesap veya abonelik yok.

**İnternet gerekir mi?** Aktarım için hayır: iki PC'nin de yalnızca aynı Wi‑Fi veya Ethernet ağında olması yeter. İnternet yalnızca isteğe bağlı güncelleme kontrolü ve oyun kapağı görselleri için kullanılır.

**Hangi Windows sürümleri desteklenir?** Windows 10 ve Windows 11, 64 bit (x64).

**İki bilgisayarda da aynı sürüm olmalı mı?** Evet. İkisini de en son sürümde tutun; Ayarlar sayfası güncellemeleri denetler.

**Windows neden yönetici izni istiyor?** Uygulama yükseltilmiş çalışır; böylece `Dosyaktar.exe` için gelen bağlantılara Windows Güvenlik Duvarı kuralı ekleyebilir. EXE yeni bir yola taşındığında kural otomatik olarak yeniden eklenir.

**Alınan dosyalar nereye kaydedilir?** Ayarlar'da yapılandırılan klasöre (varsayılan olarak kullanıcı profilinizde `Downloads\Dosyaktar`). Alınan dosyanın konumu Explorer'da otomatik açılabilir (Ayarlar → Alınan dosyanın konumunu otomatik aç).

**Oyun aktarımı nasıl çalışır?** Dosyaktar Steam, Epic, GOG, Battle.net, Ubisoft, EA ve Riot kitaplıklarını ve tek başına duran oyun klasörlerini tarar. Alıcı PC'de oyun kitaplıkta görünür; Steam/Epic'e kaydedebilir veya klasör olarak tutabilirsiniz; yeniden indirmek gerekmez.

**Telefonla çalışır mı?** Evet. Mobil sayfasını açın, QR kodunu okutun ve PIN'i girin. Telefon sayfası tarayıcıda çalışır; 256 MB'a kadar dosyalar ilerleme ve iptalle sayfa içinde alınır, daha büyükleri tarayıcının indirme yöneticisini kullanır.

**Güncelleme kontrolü GitHub hız sınırına takılmadan nasıl çalışır?** Önce `releases/latest` sayfa yönlendirmesinden ve `releases.atom` akışından en son sürümü okur; `api.github.com` hız sınırına takıldığında çalışmaya devam eder, API yalnızca yedektir. Tüm yollar başarısız olursa durum çubuğu "sürüm güncel" demek yerine kontrolün başarısız olduğunu bildirir.

**macOS veya Linux sürümü var mı?** Hayır. Dosyaktar bir Windows 10/11 (x64) WPF uygulamasıdır.

## Yol haritası

Sabit bir sürüm takvimi yok. Yayınlanan değişiklikler [Sürümler sayfasında](https://github.com/muhammertasci11/Dosyaktar/releases) listelenir. Fikirler ve hata bildirimleri [Sorunlar](https://github.com/muhammertasci11/Dosyaktar/issues) altında takip edilir; sonraki sürüme yön vermek için bir tane açın.

## Katkıda bulunma

Katkı istekleri ve hata bildirimleri memnuniyetle karşılanır. Büyük değişiklikler için önce bir sorun açın, her pull request'i tek konuya odaklayın ve nasıl test ettiğinizi anlatın. .NET 8 SDK ile derleyin ve derlemenin 0 hatayla bittiğini doğrulayın. Yeni arayüz metinleri `Dosyaktar/Resources/strings.json` içine altı dilde eklenmelidir (EN, DE, FR, ES ve JA zorunlu; eksik anahtarlar Türkçeye düşer). Görsel değişikliklerde ekran görüntüsü ekleyin ve kontrastın 4.5:1 veya üzerinde kaldığını doğrulamak için `dotnet run --project tools\contrastcheck` çalıştırın. Tam kontrol listesi için [CONTRIBUTING.md](CONTRIBUTING.md)'ye bakın.

## Diller

Arayüz ve bu dokümanlar altı dilde gelir. Eksik metin anahtar değil, Türkçeye düşer.

[English](README.md) &nbsp;·&nbsp; **Türkçe** &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

## Geliştirici

**[Muhammer Taşçı](https://muhammertasci11.github.io/)** — Mekatronik Mühendisliği öğrencisi, yazılım ve otomasyon geliştirici.

## Lisans

MIT — [LICENSE](LICENSE) dosyasına bakın.
