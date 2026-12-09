using Dosyaktar.Localization;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Net.NetworkInformation;

namespace Dosyaktar.Services
{
    // ─── Keşfedilen cihaz bilgisi ─────────────────────────────────────────────
    /// <summary>
    /// Bir eşin duyurduğu tek bir adres: hangi bağlantı türünden geldiği ve
    /// en son ne zaman duyulduğu. Aynı süreç Ethernet ve Wi-Fi'dan ayrı ayrı
    /// duyuru yapar; kartta hangi adresin gösterileceği bu kayıtlardan seçilir.
    /// </summary>
    public readonly record struct PeerAddress(string Link, DateTime LastSeen);

    public sealed class DiscoveredPeer
    {
        public string Hostname   { get; init; } = string.Empty;
        public string InstanceId { get; init; } = string.Empty;
        public string IP         { get; set; } = string.Empty;
        public int    Port       { get; set; }
        public int    PairPort   { get; set; } = PairingService.PairingPort;
        public string Version    { get; init; } = string.Empty;
        public bool   IsWifi     { get; set; }
        public string AvatarId   { get; set; } = AvatarCatalog.DefaultId;
        public string ConnectionIcon => IsWifi ? "\uE701" : "\uE839";
        public bool   IsReceiving { get; set; }   // "Almaya Başla" modunda mı?
        public DateTime LastSeen  { get; set; }

        /// <summary>
        /// Bu eşin duyurduğu tüm adresler (IP → bağlantı türü ve tazelik).
        /// Kullanıcıya gösterilmez; Ethernet adresi varken Wi-Fi adresinde
        /// takılı kalmamak için adres seçiminde kullanılır.
        /// </summary>
        public ConcurrentDictionary<string, PeerAddress> Addresses { get; } =
            new(StringComparer.Ordinal);

        public string DisplayName =>
            string.IsNullOrEmpty(Hostname) ? IP : Hostname;

        public string StatusText =>
            IsReceiving ? Loc.S("Almaya hazır") : Loc.S("Çevrimiçi");

        public string AvatarName => Loc.S(AvatarCatalog.Find(AvatarId).Name);
    }

    /// <summary>
    /// Gönderenin, aktarım başlamadan önce karşı tarafa yolladığı hafif sinyal.
    /// İki bilgisayarda aynı anda başlayan "gönderim töreni" bu sinyalle tetiklenir.
    /// </summary>
    public sealed class SendIntentEventArgs : EventArgs
    {
        public string SenderName { get; init; } = "";
        public string SenderIP   { get; init; } = "";
        public string SenderInstance { get; init; } = "";
        public string AvatarId   { get; init; } = AvatarCatalog.DefaultId;
        public string Title      { get; init; } = "";
        public string Kind       { get; init; } = "files";
        public long   Bytes      { get; init; }
        public string TransferId { get; init; } = "";
    }

    // ─── Keşif Servisi ────────────────────────────────────────────────────────
    /// <summary>
    /// Aynı yerel ağdaki Dosyaktar örneklerini UDP broadcast ile otomatik keşfeder.
    ///
    /// Protokol:
    ///   - Discovery port : 5002  (sabit)
    ///   - Transfer port  : 5001  (ayarlanabilir)
    ///   - Her 2 saniyede bir broadcast UDP paketi yayınlanır
    ///   - Paket içeriği : UTF-8 JSON  { hostname, ip, port, pairPort, instance, version, isReceiving }
    ///   - 8 saniye cevap alınmayan peer listeden çıkarılır
    /// </summary>
    public sealed class NetworkDiscovery : IDisposable
    {
        // ── Sabitler ──────────────────────────────────────────────────────────
        public  const int DiscoveryPort  = 5002;
        private const int BroadcastMs   = 2000;
        private const int PeerTimeoutMs = 8000;

        // Bir adresin "canlı" sayılması için son duyurudan bu kadar süre geçmeli.
        // Duyuru aralığı 2 sn; tek paket kaybı adresi hemen düşürmesin.
        private const int AddressTtlMs       = 6000;
        private const int AddressRetentionMs = 120_000;

        // ── Olaylar ───────────────────────────────────────────────────────────
        /// <summary>Peer listesi değiştiğinde (eklenme/çıkarılma/güncelleme) tetiklenir.</summary>
        public event EventHandler<IReadOnlyList<DiscoveredPeer>>? PeersChanged;
        public event EventHandler<string>?                         LogMessage;

        /// <summary>
        /// Gönderen, aktarım başlamadan hemen önce aynı ağa "şimdi gönderiyorum"
        /// sinyali yayınlar. İki bilgisayardaki tören animasyonu bu sinyalle
        /// aynı anda başlar.
        /// </summary>
        public event EventHandler<SendIntentEventArgs>? SendIntentReceived;

        // ── İç durum ──────────────────────────────────────────────────────────
        private readonly ConcurrentDictionary<string, DiscoveredPeer> _peers = new();
        private CancellationTokenSource? _cts;
        private bool _isReceiving;
        private int  _transferPort;
        private int  _pairPort = PairingService.PairingPort;
        private bool _disposed;

        /// <summary>
        /// Bu sürecin kimliği. Aynı bilgisayarda birden fazla örnek çalıştığında
        /// (taşınabilir kopyalar, test) kendi yayınını IP'den değil bundan tanır;
        /// böylece iki örnek birbirini gerçek bir cihaz gibi görür.
        /// </summary>
        public string InstanceId { get; } = Guid.NewGuid().ToString("N").Substring(0, 8);

        /// <summary>Yayında görünecek cihaz adı (ayarlardan değiştirilebilir).</summary>
        public string DeviceName { get; set; } = Environment.MachineName;

        /// <summary>Yayında görünecek avatar kimliği (profil sayfasından seçilir).</summary>
        public string AvatarId { get; set; } = AvatarCatalog.DefaultId;

        private void Log(string m) => LogMessage?.Invoke(this, m);

        // ═════════════════════════════════════════════════════════════════════
        //  Başlat / Durdur
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Hem broadcast hem listener döngüsünü başlatır.
        /// </summary>
        /// <param name="transferPort">Bu cihazın dosya transferi için kullandığı port.</param>
        /// <param name="isReceiving">True ise "Almaya hazır" ikonuyla görünür.</param>
        public void Start(int transferPort = FileTransferService.DefaultPort, bool isReceiving = false,
                          int pairPort = PairingService.PairingPort)
        {
            Stop();
            _transferPort = transferPort;
            _pairPort     = pairPort;
            _isReceiving  = isReceiving;
            _cts = new CancellationTokenSource();

            Task.Run(() => BroadcastLoopAsync(_cts.Token));
            Task.Run(() => ListenLoopAsync(_cts.Token));
            Task.Run(() => CleanupLoopAsync(_cts.Token));

            Log(Loc.S("Cihaz keşfi başlatıldı."));
        }

        public void Stop()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        /// <summary>Receiving modunu günceller — sonraki broadcast paketinde yayınlanır.</summary>
        public void SetReceivingMode(bool isReceiving) => _isReceiving = isReceiving;

        // ═════════════════════════════════════════════════════════════════════
        //  Broadcast (her 2 saniyede bir "Ben buradayım" yay)
        // ═════════════════════════════════════════════════════════════════════

        private async Task BroadcastLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    var payload = new
                    {
                        type        = "hello",
                        hostname    = DeviceName,
                        port        = _transferPort,
                        pairPort    = _pairPort,
                        instance    = InstanceId,
                        version     = UpdateService.GetCurrentVersion().ToString(),
                        isReceiving = _isReceiving,
                        avatar      = AvatarId
                    };

                    await BroadcastPayloadAsync(payload, ct);

                    await Task.Delay(BroadcastMs, ct).ContinueWith(_ => { }); // hata yutma
                }
            }
            catch (Exception ex)
            {
                Log(Loc.F("Broadcast döngüsü durdu: {0}", ex.Message));
            }
        }

        /// <summary>
        /// Aynı ağdaki tüm arayüzlerden tek bir UDP broadcast paketi yollar.
        /// Duyuru, "şimdi gönderiyorum" sinyali ve gelecekteki hafif mesajlar
        /// aynı yolu kullanır.
        ///
        /// Her arayüz için hem sınırlı broadcast (255.255.255.255) hem de o
        /// arayüzün alt ağ broadcast'i (ör. 192.168.1.255) gönderilir. Sınırlı
        /// broadcast bazı sürücülerde/anahtarlarda yalnızca varsayılan karta
        /// düşebiliyor; alt ağ adresi rotayı arayüze sabitler. Böylece Ethernet
        /// bağlı cihaz, Wi-Fi açıkken de duyurusunu Ethernet'ten yapar.
        /// </summary>
        private async Task BroadcastPayloadAsync(object payload, CancellationToken ct)
        {
            foreach (var nic in GetBroadcastInterfaces())
            {
                ct.ThrowIfCancellationRequested();
                bool isWifi = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
                string link = isWifi ? "wifi"
                            : nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? "ethernet"
                            : "other";

                foreach (var addr in nic.GetIPProperties().UnicastAddresses)
                {
                    if (addr.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    if (IPAddress.IsLoopback(addr.Address)) continue;

                    try
                    {
                        var body = new Dictionary<string, object?>
                        {
                            ["hostname"]    = DeviceName,
                            ["ip"]          = addr.Address.ToString(),
                            ["port"]        = _transferPort,
                            ["pairPort"]    = _pairPort,
                            ["instance"]    = InstanceId,
                            ["version"]     = UpdateService.GetCurrentVersion().ToString(),
                            ["isReceiving"] = _isReceiving,
                            ["isWifi"]      = isWifi,
                            ["link"]        = link,
                            ["avatar"]      = AvatarId
                        };

                        // Çağıranın nesnesindeki alanları koru (type, title, …).
                        foreach (var prop in payload.GetType().GetProperties())
                        {
                            string name = char.ToLowerInvariant(prop.Name[0]) + prop.Name[1..];
                            body[name] = prop.GetValue(payload);
                        }

                        byte[] data = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body));

                        using var udp = new UdpClient(new IPEndPoint(addr.Address, 0));
                        udp.EnableBroadcast = true;

                        foreach (var dest in BroadcastTargets(addr.Address, addr.PrefixLength))
                        {
                            try { await udp.SendAsync(data, data.Length, new IPEndPoint(dest, DiscoveryPort)); }
                            catch { /* Bazı IP'ler broadcast'e izin vermeyebilir, yut */ }
                        }
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { /* Bazı IP'ler broadcast'e izin vermeyebilir, yut */ }
                }
            }
        }

        /// <summary>
        /// Keşif yayınına katılan arayüzler. Sanal/tünel kartları (Hyper-V,
        /// VirtualBox, WSL, VPN) dışarıda kalır; ad karşılaştırması büyük/küçük
        /// harf duyarsızdır ki "VirtualBox Host-Only" gibi adlar kaçmasın.
        /// </summary>
        private static IEnumerable<NetworkInterface> GetBroadcastInterfaces() =>
            NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                            n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                            !IsVirtualInterface(n));

        private static bool IsVirtualInterface(NetworkInterface nic)
        {
            string label = ((nic.Name ?? "") + " " + (nic.Description ?? "")).ToLowerInvariant();
            return label.Contains("virtual") || label.Contains("hyper-v") ||
                   label.Contains("vethernet") || label.Contains("wsl") ||
                   label.Contains("vmware") || label.Contains("tailscale") ||
                   label.Contains("zerotier") || label.Contains("wintun") ||
                   label.Contains("tunnel") || label.Contains("bluetooth");
        }

        /// <summary>
        /// Bir arayüz için gönderilecek broadcast adresleri: sınırlı broadcast
        /// ve (varsa) alt ağ yönlendirmeli broadcast. /31 ve /32'de yönlendirmeli
        /// broadcast yoktur; sınırlı broadcast yeterlidir.
        /// </summary>
        private static IEnumerable<IPAddress> BroadcastTargets(IPAddress address, int prefixLength)
        {
            yield return IPAddress.Broadcast;

            if (prefixLength is < 1 or > 30) yield break;

            uint host = ToUInt32(address);
            uint mask = 0xFFFFFFFFu << (32 - prefixLength);
            uint directed = (host & mask) | ~mask;
            if (directed == 0xFFFFFFFFu) yield break;

            yield return new IPAddress(new[]
            {
                (byte)(directed >> 24),
                (byte)(directed >> 16),
                (byte)(directed >> 8),
                (byte)directed
            });
        }

        private static uint ToUInt32(IPAddress address)
        {
            byte[] bytes = address.GetAddressBytes();
            return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) |
                   ((uint)bytes[2] << 8)  | bytes[3];
        }

        /// <summary>
        /// Karşı tarafa "gönderim başlıyor" sinyali yollar. Ağ gecikmesi birkaç
        /// milisaniye olduğundan iki bilgisayardaki tören aynı anda başlar.
        /// </summary>
        public void AnnounceSendIntent(SendIntentEventArgs intent)
        {
            if (_cts == null) return;

            var payload = new
            {
                type       = "send",
                hostname   = DeviceName,
                instance   = InstanceId,
                avatar     = AvatarId,
                senderName = intent.SenderName,
                title      = intent.Title,
                kind       = intent.Kind,
                bytes      = intent.Bytes,
                transferId = intent.TransferId
            };

            _ = Task.Run(async () =>
            {
                try { await BroadcastPayloadAsync(payload, _cts.Token); }
                catch (OperationCanceledException) { }
                catch { /* tören sinyali kritik değil */ }
            });
        }

        // ═════════════════════════════════════════════════════════════════════
        //  Listener (diğer cihazların paketlerini al)
        // ═════════════════════════════════════════════════════════════════════

        private async Task ListenLoopAsync(CancellationToken ct)
        {
            try
            {
                UdpClient? udp = null;
                try
                {
                    udp = new UdpClient();
                    udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                    udp.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
                    udp.EnableBroadcast = true;

                    string myIP = NetworkManager.GetLocalIP();

                    while (!ct.IsCancellationRequested)
                    {
                        try
                        {
                            var result = await udp.ReceiveAsync(ct);
                            string json = Encoding.UTF8.GetString(result.Buffer);

                            using var doc  = JsonDocument.Parse(json);
                            var root = doc.RootElement;

                            var remoteAddr = result.RemoteEndPoint.Address;
                            if (remoteAddr.IsIPv4MappedToIPv6)
                                remoteAddr = remoteAddr.MapToIPv4();
                            string ip = remoteAddr.ToString();

                            string type = root.TryGetProperty("type", out var typeEl) ? typeEl.GetString() ?? "" : "";

                            // ── Gönderim töreni sinyali ─────────────────────────
                            // Duyuru değildir; eş listesine dokunmadan olayı iletir.
                            if (type == "send")
                            {
                                string intentInst = root.TryGetProperty("instance", out var iiEl) ? iiEl.GetString() ?? "" : "";
                                if (intentInst.Length > 0 && string.Equals(intentInst, InstanceId, StringComparison.Ordinal))
                                    continue;

                                var intent = new SendIntentEventArgs
                                {
                                    SenderName     = root.TryGetProperty("senderName", out var snEl) ? snEl.GetString() ?? ip : ip,
                                    SenderIP       = ip,
                                    SenderInstance = intentInst,
                                    AvatarId       = root.TryGetProperty("avatar", out var avEl) ? avEl.GetString() ?? AvatarCatalog.DefaultId : AvatarCatalog.DefaultId,
                                    Title          = root.TryGetProperty("title", out var tEl) ? tEl.GetString() ?? "" : "",
                                    Kind           = root.TryGetProperty("kind", out var kEl) ? kEl.GetString() ?? "files" : "files",
                                    Bytes          = root.TryGetProperty("bytes", out var bEl) && bEl.TryGetInt64(out long bytesVal) ? bytesVal : 0,
                                    TransferId     = root.TryGetProperty("transferId", out var trEl) ? trEl.GetString() ?? "" : ""
                                };

                                SendIntentReceived?.Invoke(this, intent);
                                continue;
                            }

                            string host = root.TryGetProperty("hostname",    out var hEl)    ? hEl.GetString()    ?? "" : ip;
                            int    port = root.TryGetProperty("port",        out var portEl) ? portEl.GetInt32()       : FileTransferService.DefaultPort;
                            int    pp   = root.TryGetProperty("pairPort",    out var ppEl)   ? ppEl.GetInt32()         : PairingService.PairingPort;
                            string inst = root.TryGetProperty("instance",    out var iEl)    ? iEl.GetString()    ?? "" : "";
                            string ver  = root.TryGetProperty("version",     out var verEl)  ? verEl.GetString()  ?? "" : "";
                            bool   recv = root.TryGetProperty("isReceiving", out var recvEl) && recvEl.GetBoolean();
                            bool   wifi = root.TryGetProperty("isWifi",      out var wifiEl) && wifiEl.GetBoolean();
                            string avatar = root.TryGetProperty("avatar",    out var avHello) ? avHello.GetString() ?? AvatarCatalog.DefaultId : AvatarCatalog.DefaultId;

                            // Bağlantı türü: yeni sürümler "link" alanını yollar (ethernet/wifi/other).
                            // Eski sürümlerde yalnızca isWifi vardır; ona düşülür.
                            string link = root.TryGetProperty("link", out var linkEl)
                                ? linkEl.GetString() ?? (wifi ? "wifi" : "ethernet")
                                : (wifi ? "wifi" : "ethernet");

                            // Kendi yayınını yoksay. Yeni sürümler süreç kimliği taşır;
                            // aynı makinedeki ikinci örnek böylece gerçek bir eş sayılır.
                            // Kimlik yoksa (eski sürüm) IP karşılaştırmasına düşülür.
                            if (inst.Length > 0)
                            {
                                if (string.Equals(inst, InstanceId, StringComparison.Ordinal)) continue;
                            }
                            else
                            {
                                bool isLocal = NetworkInterface.GetAllNetworkInterfaces()
                                    .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                                    .Any(a => a.Address.ToString() == ip);
                                if (isLocal) continue;
                            }

                            // Anahtar süreç kimliğidir: aynı örnek birden çok ağ kartından
                            // duyuru yapar, listede tek satır kalmalı. Kimlik yoksa (eski
                            // sürüm) IP:port'a düşülür — aynı makinedeki iki örnek ayrı satır olur.
                            string key = inst.Length > 0 ? "i:" + inst : ip + ":" + port;
                            var now = DateTime.UtcNow;

                            bool changed;
                            if (_peers.TryGetValue(key, out var existing))
                            {
                                bool wasReceiving = existing.IsReceiving;
                                bool moved = false;

                                // Duyurulan adresi kaydet. Ethernet ve Wi-Fi duyuruları
                                // ayrı adreslerdir; hangisinin gösterileceğine aşağıda
                                // tazelik + bağlantı türü karar verir.
                                existing.Addresses[ip] = new PeerAddress(link, now);
                                PruneAddresses(existing, now);

                                // Aynı örnek başka bir ağ kartından da duyuruluyorsa
                                // erişilebilir ve daha hızlı adrese geç: kablolu (Ethernet),
                                // yerel alt ağdaki ve hâlâ canlı adres Wi-Fi'yi yener.
                                // Adres değişmediyse liste her duyuruda yeniden çizilmez.
                                string best = PickBestAddress(existing, now);
                                if (!string.Equals(existing.IP, best, StringComparison.Ordinal))
                                {
                                    existing.IP       = best;
                                    existing.Port     = port;
                                    existing.PairPort = pp;
                                    existing.IsWifi   = existing.Addresses.TryGetValue(best, out var bestInfo)
                                                        && string.Equals(bestInfo.Link, "wifi", StringComparison.Ordinal);
                                    moved = true;
                                }

                                existing.IsReceiving = recv;
                                existing.LastSeen    = now;

                                bool avatarChanged = !string.Equals(existing.AvatarId, avatar, StringComparison.Ordinal);
                                if (avatarChanged) existing.AvatarId = avatar;

                                changed = wasReceiving != recv || moved || avatarChanged;
                            }
                            else
                            {
                                var peer = new DiscoveredPeer
                                {
                                    Hostname    = host,
                                    InstanceId  = inst,
                                    IP          = ip,
                                    Port        = port,
                                    PairPort    = pp,
                                    Version     = ver,
                                    IsWifi      = string.Equals(link, "wifi", StringComparison.Ordinal),
                                    AvatarId    = avatar,
                                    IsReceiving = recv,
                                    LastSeen    = now
                                };
                                peer.Addresses[ip] = new PeerAddress(link, now);
                                _peers[key] = peer;
                                Log(Loc.F("Yeni cihaz: {0} ({1})", host, ip));
                                changed = true;
                            }

                            if (changed) RaisePeersChanged();
                        }
                        catch (Exception ex) when (!ct.IsCancellationRequested)
                        {
                            Log(Loc.F("Dinleme paket hatası: {0}", ex.Message));
                            await Task.Delay(500, ct).ContinueWith(_ => { });
                        }
                    }
                }
                finally
                {
                    udp?.Dispose();
                }
            }
            catch (Exception ex)
            {
                Log(Loc.F("Dinleme döngüsü durdu (Port kullanımda olabilir): {0}", ex.Message));
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  Cleanup (8 sn cevap vermeyen peer'ı listeden çıkar)
        // ═════════════════════════════════════════════════════════════════════

        private async Task CleanupLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await Task.Delay(3000, ct).ContinueWith(_ => { });

                    bool changed = false;
                    var cutoff   = DateTime.UtcNow - TimeSpan.FromMilliseconds(PeerTimeoutMs);

                    foreach (var kv in _peers)
                    {
                        if (kv.Value.LastSeen < cutoff)
                        {
                            _peers.TryRemove(kv.Key, out _);
                            Log(Loc.F("Cihaz gitti: {0}", kv.Value.DisplayName));
                            changed = true;
                        }
                    }

                    if (changed) RaisePeersChanged();
                }
            }
            catch (Exception ex)
            {
                Log(Loc.F("Temizleme döngüsü hatası: {0}", ex.Message));
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  Yardımcılar
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Bir eş için gösterilecek adresi seçer. Aday adresler son
        /// <see cref="AddressTtlMs"/> içinde duyulmuş olmalıdır. Kablolu adres
        /// her zaman Wi-Fi'yi yener (duyuru o karttan geldiyse kart ayaktadır ve
        /// daha hızlıdır); eşit bağlantı türünde yerel alt ağdaki adres öne
        /// geçer. Eşit puanda mevcut adres korunur — liste titremez.
        /// </summary>
        private static string PickBestAddress(DiscoveredPeer peer, DateTime now)
        {
            string bestIp   = peer.IP;
            int    bestRank = AddressRank(peer, bestIp, now);

            foreach (var pair in peer.Addresses)
            {
                int rank = AddressRank(peer, pair.Key, now);
                if (rank > bestRank)
                {
                    bestIp   = pair.Key;
                    bestRank = rank;
                }
            }

            return bestIp;
        }

        private static int AddressRank(DiscoveredPeer peer, string ip, DateTime now)
        {
            if (!peer.Addresses.TryGetValue(ip, out var info)) return int.MinValue;
            if (now - info.LastSeen > TimeSpan.FromMilliseconds(AddressTtlMs)) return int.MinValue;

            int score = info.Link switch
            {
                "ethernet" => 4,
                "wifi"     => 2,
                _          => 1
            };
            if (NetworkManager.IsInLocalSubnet(ip)) score += 1;
            return score;
        }

        /// <summary>
        /// Uzun süre duyulmayan adres kayıtlarını temizler (DHCP ile adres
        /// değiştiren eşlerde sözlük büyümesin); gösterilen adres her zaman kalır.
        /// </summary>
        private static void PruneAddresses(DiscoveredPeer peer, DateTime now)
        {
            foreach (var pair in peer.Addresses)
            {
                if (pair.Key == peer.IP) continue;
                if (now - pair.Value.LastSeen > TimeSpan.FromMilliseconds(AddressRetentionMs))
                    peer.Addresses.TryRemove(pair.Key, out _);
            }
        }

        public IReadOnlyList<DiscoveredPeer> GetPeers() =>
            new List<DiscoveredPeer>(_peers.Values);

        private void RaisePeersChanged() =>
            PeersChanged?.Invoke(this, GetPeers());

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
        }
    }
}
