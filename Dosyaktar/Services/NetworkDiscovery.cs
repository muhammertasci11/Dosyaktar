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
    public sealed class DiscoveredPeer
    {
        public string Hostname  { get; init; } = string.Empty;
        public string IP        { get; set; } = string.Empty;
        public int    Port      { get; set; }
        public int    PairPort  { get; set; } = PairingService.PairingPort;
        public string Version   { get; init; } = string.Empty;
        public bool   IsWifi    { get; set; }
        public string ConnectionIcon => IsWifi ? "\uE701" : "\uE839";
        public bool   IsReceiving { get; set; }   // "Almaya Başla" modunda mı?
        public DateTime LastSeen  { get; set; }

        public string DisplayName =>
            string.IsNullOrEmpty(Hostname) ? IP : Hostname;

        public string StatusText =>
            IsReceiving ? Loc.S("Almaya hazır") : Loc.S("Çevrimiçi");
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

        // ── Olaylar ───────────────────────────────────────────────────────────
        /// <summary>Peer listesi değiştiğinde (eklenme/çıkarılma/güncelleme) tetiklenir.</summary>
        public event EventHandler<IReadOnlyList<DiscoveredPeer>>? PeersChanged;
        public event EventHandler<string>?                         LogMessage;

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
                var endpoint = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);

                while (!ct.IsCancellationRequested)
                {
                    try
                    {
                        var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                            .Where(n => n.OperationalStatus == OperationalStatus.Up && 
                                        n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                                        !n.Description.Contains("Virtual") &&
                                        !n.Description.Contains("Hyper-V") &&
                                        !n.Name.Contains("vEthernet") &&
                                        !n.Name.Contains("WSL"));

                        foreach (var nic in interfaces)
                        {
                            bool isWifi = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;

                            foreach (var addr in nic.GetIPProperties().UnicastAddresses)
                            {
                                if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                                {
                                    var payload = new
                                    {
                                        hostname    = DeviceName,
                                        ip          = addr.Address.ToString(),
                                        port        = _transferPort,
                                        pairPort    = _pairPort,
                                        instance    = InstanceId,
                                        version     = UpdateService.GetCurrentVersion().ToString(),
                                        isReceiving = _isReceiving,
                                        isWifi      = isWifi
                                    };

                                    byte[] data = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));

                                    try
                                    {
                                        using var udp = new UdpClient(new IPEndPoint(addr.Address, 0));
                                        udp.EnableBroadcast = true;
                                        await udp.SendAsync(data, data.Length, endpoint);
                                    }
                                    catch { /* Bazı IP'ler broadcast'e izin vermeyebilir, yut */ }
                                }
                            }
                        }
                    }
                    catch (Exception ex) when (!ct.IsCancellationRequested)
                    {
                        Log(Loc.F("Broadcast gönderme hatası: {0}", ex.Message));
                    }

                    await Task.Delay(BroadcastMs, ct).ContinueWith(_ => { }); // hata yutma
                }
            }
            catch (Exception ex)
            {
                Log(Loc.F("Broadcast döngüsü durdu: {0}", ex.Message));
            }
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
                            string host = root.TryGetProperty("hostname",    out var hEl)    ? hEl.GetString()    ?? "" : ip;
                            int    port = root.TryGetProperty("port",        out var portEl) ? portEl.GetInt32()       : FileTransferService.DefaultPort;
                            int    pp   = root.TryGetProperty("pairPort",    out var ppEl)   ? ppEl.GetInt32()         : PairingService.PairingPort;
                            string inst = root.TryGetProperty("instance",    out var iEl)    ? iEl.GetString()    ?? "" : "";
                            string ver  = root.TryGetProperty("version",     out var verEl)  ? verEl.GetString()  ?? "" : "";
                            bool   recv = root.TryGetProperty("isReceiving", out var recvEl) && recvEl.GetBoolean();
                            bool   wifi = root.TryGetProperty("isWifi",      out var wifiEl) && wifiEl.GetBoolean();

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

                            bool changed;
                            if (_peers.TryGetValue(key, out var existing))
                            {
                                bool wasReceiving = existing.IsReceiving;
                                bool moved = false;

                                // Aynı örnek başka bir ağ kartından da duyuruluyorsa, yerel ağda
                                // erişilebilen adrese geç — ama zaten erişilebilir bir adres varken
                                // her duyuruda adres değiştirme, yoksa liste sürekli yeniden çizilir.
                                if (!string.Equals(existing.IP, ip, StringComparison.Ordinal) &&
                                    NetworkManager.IsInLocalSubnet(ip) &&
                                    !NetworkManager.IsInLocalSubnet(existing.IP))
                                {
                                    existing.IP       = ip;
                                    existing.Port     = port;
                                    existing.PairPort = pp;
                                    existing.IsWifi   = wifi;
                                    moved = true;
                                }

                                existing.IsReceiving = recv;
                                existing.LastSeen    = DateTime.UtcNow;
                                changed = wasReceiving != recv || moved;
                            }
                            else
                            {
                                var peer = new DiscoveredPeer
                                {
                                    Hostname    = host,
                                    IP          = ip,
                                    Port        = port,
                                    PairPort    = pp,
                                    Version     = ver,
                                    IsWifi      = wifi,
                                    IsReceiving = recv,
                                    LastSeen    = DateTime.UtcNow
                                };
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
