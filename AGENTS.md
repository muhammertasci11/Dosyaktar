# Dosyaktar — ajan talimatları

Bu depoda çalışan her ajan (insan veya model) aşağıdaki iki dosyayı **işe başlamadan önce** okur.
İkisi bu projenin kalıcı çalışma sözleşmesidir.

| Dosya | Ne için |
|---|---|
| `C:\Users\muham\Desktop\ChatGPT-Tasarim-Skili.md` | Tasarım kararları: hiyerarşi, boşluk, tema, erişilebilirlik, durum tasarımı, çıktı türüne göre yaklaşım. Her görsel/UX kararının kaynağı budur. |
| `C:\Users\muham\Desktop\ChatGPT-Bilgisayar-Kontrol-Skili.md` | Bilgisayar/browser doğrulama disiplini: **gözlemle → tek anlamlı işlem → yeni durumu doğrula**. |

## Doğrulama döngüsü (pazarlık konusu değil)

1. Uygulamayı gerçekten çalıştır, pencerenin ekran görüntüsünü al, ne göründüğünü yaz.
2. Tek bir anlamlı işlem yap (tıkla, yaz, kaydır, tema değiştir).
3. Yeni ekran görüntüsüyle sonucu doğrula; beklenen ile görünen farklıysa düzelt ve tekrar doğrula.
4. Yapılmayan tıklama, denenmemiş akış veya ölçülmemiş kontrast "tamamlandı" diye sunulmaz.
   Ölçüm aracı yoksa ölçüm uydurulmaz; neyin doğrulanamadığı açıkça yazılır.

Ekran görüntüsü/otomasyon araçları: `C:\Users\muham\AppData\Local\Temp\opencode\` (`shot.ps1`, `crop.ps1`, `tokencheck.ps1`).

## Üretim işi: Nemotron Ultra alt ajanı

Tasarım veya kod **yazdırılırken** iş, alt ajana verilir; model kimliği:

```
nvidia/nvidia/nemotron-3-ultra-550b-a55b
```

- Alt ajana dosya kapsamı, kabul ölçütü ve doğrulama komutu birlikte verilir; belirsiz "güzelleştir" isteği verilmez.
- Birbirine değmeyen dosya kümeleri paralel alt ajanlara dağıtılır (ör. `docs/` ile `Assets/mobile/` ayrı).
- Alt ajanın çıktısı burada yeniden derlenir/çalıştırılır ve ekran görüntüsüyle doğrulanır; "ajan yaptı" doğrulama yerine geçmez.

## Proje gerçekleri

- Gerçek kaynak: `Dosyaktar\` (WPF, `net8.0-windows`, win-x64, self-contained single-file). `Desktop\Dosyaktar.lnk` eski bir yayına bakar; kullanılmaz.
- Derleme: `cd Dosyaktar; dotnet build -c Debug --nologo -v q` → `0 Hata` beklenir.
- Derlemeden önce uygulamayı kapat: `Get-Process Dosyaktar -EA SilentlyContinue | Stop-Process -Force`.
- Çıktı: `Dosyaktar\bin\Debug\net8.0-windows\win-x64\Dosyaktar.exe`.
- Mobil destek: WPF içindeki gömülü HTTP sunucusu (`Services/MobileServer.cs`, varsayılan 5050) + `Assets/mobile/` telefon arayüzü. MAUI yok. Telefonun "Al" sekmesi dosyayı tarayıcı indirmesine devretmez: `fetch` akışıyla sayfa içinde alır, hız/kalan/iptal gösterir, bitince blob "Dosyayı kaydet" bağlantısı verir (256 MB üstü veya akış desteklenmiyorsa tarayıcıya devreder).
- Tema: `ThemeManager.cs` 8 palet üretir ve `MergedDictionaries[0]`'a yazar. Metin/ikon renkleri için `*InkBrush` / `*FillBrush` rolleri kullanılır; ham `AccentBrush` yalnızca dekoratif dolgularda kalır. Kontrast `tools/contrastcheck` ile ölçülür: `dotnet run --project tools\contrastcheck` her paletin en düşük oranını yazar, 4.5 altına düşen varsa çıkış kodu 1'dir (hedef ≥ 4.5).
- Ayarlar: `%APPDATA%\Dosyaktar\settings.json`, tek yüzey `MainWindow.xaml` içindeki Ayarlar sayfası.
- Landing: `docs\` (GitHub Pages, harici bağımlılık yok). Mobil arayüz: `Dosyaktar\Assets\mobile\`.
- Başlangıç sayfası: yalnızca `RestoreLastPage()` belirler; `RbSend` varsayılanı XAML'dedir, kodda tekrar atanmaz.
- GitHub API: PowerShell 5.1 `Invoke-WebRequest` 403 döndürebilir; doğrulamayı `curl.exe` ile yap.
- Güncelleme kontrolü: `Services/UpdateService.cs` önce `releases/latest` 302 yönlendirmesinden etiketi (`Location`), sonra `releases.atom` akışından etiketi ve notları okur; GitHub API (`api.github.com/.../releases/latest`) yalnızca son yedektir (anonim 60 istek/saat/IP — 403 "Güncelleme kontrolü şu an yapılamıyor" demektir). `LastCheckFailed` true iken alt durum "Sürüm güncel" yazmaz.
- PowerShell 5.1: `[System.IO.File]` çağrıları `Set-Location`'ı izlemez. Göreli yol verilirse komut başka dizindeki dosyayı okur/yazar (bir kez bu reponun `.gitignore`'unu bozdu). Dosya işlemlerinde mutlak yol kullan ya da `Get-Content`/`Add-Content`/`Set-Content` gibi PowerShell cmdlet'lerini tercih et.
- Oyun kapakları: `Services/GameCoverService.cs` sağlayıcıdan bağımsız çalışır; Steam mağaza araması + herkese açık CDN, API anahtarı yok, önbellek `%LOCALAPPDATA%\Dosyaktar\covers`. Yeni AppID'lerde `header.jpg` 404 döner; aramadaki hash'li `tiny_image` kapsülü yedektir. `HttpClient` User-Agent değeri ASCII olmalı, aksi halde indirme sessizce düşer.
- Kenar çubuğu simgeleri: `Controls/NavTabButton.cs` + `Themes/NavIcons.xaml` vektör geometrileri. Hover/aktif animasyonları `SystemParameters.ClientAreaAnimation` kapalıyken çalışmaz; yeni sekme eklerken `RadioButton` yerine `NavTabButton` kullanılır.
- Keşif listesi: `NetworkDiscovery._peers` anahtarı süreç kimliğidir (`instance`), IP değil — aynı cihaz birden çok ağ kartından duyuru yapsa da tek satır görünür. Her eşin duyurduğu adresler 6 sn tazelikle saklanır; gösterilecek adresi bağlantı türü (ethernet > wifi > diğer) ve yerel alt ağ olması belirler, eşit puanda mevcut adres korunur. Oturum kartındaki ad `StartSession`'a geçirilir: `HidePairingOverlay` alanları temizlediği için kabul işleyicisi `_pendingPairName`/`_pendingPairPort` değerlerini **önce** okur.
- Gelen oyun kurulumu: hedef klasör doluysa paket `MergeDirectory` ile tamamlanır (aynı adlı dosyalar korunur), boşsa taşınır; sonra ACF yazılır (`Path`, `installdir`, `SizeOnDisk`, `StateFlags=4`; `SharedDepots` bloğu atılır). Aynı AppID başka kütüphanede dosyalı kuruluysa `Registered=true` ile "zaten kurulu" döner ve bekleyen kayıt silinir.
- Oyun kütüphanesi: Epic taraması `import-scan\v1-items\**\*.item` (`not-imported` dahil) + `installations.jsonl` (aynı `installationId` için son satır, `complete:true` şart) + `cache\prod\catalog-cache.json` başlık eşlemesi + eski `ProgramData\Epic\...\Manifests`; fallback sabit sürücü kökleri ve `Program Files\Epic Games\*`. Sağlayıcısız oyunlar `Services/GameDiscovery.cs` ile bulunur (sabit sürücü kökleri + Downloads/Desktop, derinlik ≤3, Unity/Godot/Java/UWP/UE işaretçileri, reparse point atlanır; `GameProvider.Folder`, `IsCustom=true`). "Klasör ekle" (`Views/GameLibraryView.xaml.cs`, `Helpers/FolderPicker.cs` → `OpenFolderDialog`) seçilen kök oyunsa ekler, değilse derinlik ≤3 içinde oyun kökü arar, bulamazsa seçileni tek kayıt ekler (`CustomGameStore`, `%LOCALAPPDATA%\Dosyaktar\game-folders.json`).
- Gelen konum açma: `MainWindow.AutoOpenReceivedLocation` tek noktadır; `AppSettings.AutoOpenOnReceive` (varsayılan `true`, Ayarlar'da `ChkAutoOpenReceive`). Oyun → `StagingPath`, tek dosya → `explorer.exe /select,"..."`, çoklu → `CommonTopFolder`.
- Yerelleştirme: `Localization/Loc.cs` (`S`, `F`, `SetLanguage`, `LanguageChanged`) + `Localization/TExtension.cs`. **Anahtar, Türkçe kaynak metnin kendisidir** — ayrı bir anahtar uzayı yok. XAML'de `{loc:T 'Dosya gönder'}`, kodda `Loc.S("...")` / `Loc.F("... {0}", x)`. Eksik metin anahtara değil Türkçeye düşer. Metin eklerken önce `Resources/strings.json`'a altı dilde girin (EN/DE/FR/ES/JA zorunlu), sonra kullanın.
- CLI (yalnızca ekran görüntüsü/QA): `--lang=xx`, `--page=games|send|settings`, `--offscreen`, `--shot=<dizin>`, `--shot-delay`, `--shot-every`, `--shot-count`, `--shot-size=WxH` (pencere boyutu; 1020×660 kare başına maliyeti ~3 kat düşürür), ayrıca iki örnek keşfi için `--name=`, `--port=`, `--pair-port=`, `--queue=`. `App.Ephemeral` açıkken `SettingsService.Save` hiç çalışmaz, yani `%APPDATA%` kirlenmez; güvenlik duvarı izni de istenmez (`MainWindow` `EnsureFirewallPermission` yalnızca normal çalıştırmada çağrılır). Bu derlemeler `-p:ApplicationManifest=app.asinvoker.manifest` ile yapılır; yayın manifesti `app.manifest` (`requireAdministrator`) kalır. Yayın EXE'si `-p:IncludeSourceRevisionInInformationalVersion=false` ile derlenir, böylece dosya boyutu/SHA-256 commit'e göre değişmez.
- Tanıtım sayfası `docs/index.html` **tek dosyadır**: harici CSS/JS yok, altı dil `I18N` sözlüğünde gömülü, dil `?lang=` → `localStorage` → `navigator.language` → EN sırasıyla seçilir ve ekran görüntüleri de dille değişir. Ekran görüntüleri `docs/shots/{tr,en,de,fr,es,ja}-{games,send,settings}.jpg` (kaynak 1600×1043, JPEG q92); `--shot-size` yüksek DPI'da bir tık küçük verilir (ör. 1458×950 + %110 DPI → 1610×1049). `docs/og.png` 1200×630 sosyal karttır (AI arka plan + gerçek 2.5.4 ekran görüntüsü, 2× supersample); `og:image` ve `twitter:card` ona bakar. Demo kaydı `docs/shots/dosyaktar-demo.gif` 1280×720, 20 fps, ~3,5 MB: iki gerçek örnek tek makinede (gönderen 1126×729 native + alıcı sağ altta PiP) yakalanır, 1920×1080 tuvale (AI arka plan, aşama paneli, imleç, sentetik tıklama halkası) dizilir, 6 GB'lık aktarım ~5,5× hızlandırılır, ffmpeg `palettegen`/`paletteuse` (atkinson, `diff_mode=rectangle`) ile kodlanır; README seti ve tanıtım sayfası aynı dosyayı kullanır: `README.md` (EN) + `.tr/.de/.fr/.es/.ja.md`.
- Arama motoru görünürlüğü: `docs/robots.txt`, `docs/sitemap.xml` ve IndexNow anahtar dosyası (`docs/385295864b205f027a4811373b789ad8.txt`) yayında. Anahtar dosyası silinirse IndexNow gönderimi reddedilir; `sitemap.xml` tek kanonik URL taşır ve `index.html` head'indeki canonical/JSON-LD ile aynı adresi gösterir.
- Flash aktarımı: `Services/FlashTransferService.cs` parça boyutu 4 MB'tır (`ChunkSize = 4 * 1024 * 1024`); kanal sayısı `SettingsService.FlashConnections` 2–32 aralığında, varsayılan 8. README'ler ve `docs/index.html` 4 MB yazar (eski 8 MB metni yanlıştı).
- README seti (`README.md` + `.tr/.de/.fr/.es/.ja.md`) aynı 15 bölüm sırasını izler: Neden, Hızlı başlangıç, İndir + SHA doğrulama, Nasıl çalışır, Özellikler, Ekran görüntüleri, Mimari, Ağ notları, Kaynaktan derleme, SSS, Yol haritası, Katkı, Diller, Geliştirici, Lisans. Kök belgeler `CONTRIBUTING.md` ve `SECURITY.md`'dir; sürüm/boyut/SHA değerleri yayınlanan EXE ile aynı tutulur.

## Değişmezler

- Türkçe arayüz; metinler kısa, eylem odaklı ve kullanıcının dilinde.
- Aynı anda tek iş: bir ayar değiştiğinde ekranda seçilen değer ile çalışan işlem aynı parametreyi kullanır (§ "Her eylemden sonra ne olduğunu görünür kıl").
- Klavye odağı her etkileşimli öğede görünür olur; `IsKeyboardFocused` tetikleyicisi olmayan yeni kontrol eklenmez.
- Hareket azaltma tercihine (`SystemParameters.ClientAreaAnimation`) saygı gösterilir.
- Ölü kod ve kullanılmayan pencere bırakılmaz; tek bir ayar yüzeyi vardır.
