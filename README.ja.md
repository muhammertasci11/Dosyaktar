<div align="center">

<img src="Dosyaktar/Assets/icon.png" width="96" height="96" alt="Dosyaktar" />

# Dosyaktar

**ローカルネットワークでファイル・フォルダー・インストール済みゲームを転送。インターネット不要、アカウント不要、広告なし。**

[![Latest release](https://img.shields.io/github/v/release/muhammertasci11/Dosyaktar?style=flat-square&logo=github&label=release)](https://github.com/muhammertasci11/Dosyaktar/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/muhammertasci11/Dosyaktar/total?style=flat-square&label=downloads)](https://github.com/muhammertasci11/Dosyaktar/releases)
[![License: MIT](https://img.shields.io/github/license/muhammertasci11/Dosyaktar?style=flat-square&label=license)](LICENSE)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4?style=flat-square&logo=dotnet)
![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d6?style=flat-square&logo=windows)
![Languages](https://img.shields.io/badge/languages-6-0bbfd6?style=flat-square)

[ウェブサイト](https://muhammertasci11.github.io/Dosyaktar/) &nbsp;·&nbsp; [ダウンロード](https://github.com/muhammertasci11/Dosyaktar/releases/latest) &nbsp;·&nbsp; [リリース](https://github.com/muhammertasci11/Dosyaktar/releases) &nbsp;·&nbsp; [Issues](https://github.com/muhammertasci11/Dosyaktar/issues)

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; **日本語**

</div>

<p align="center">
  <img src="docs/shots/dosyaktar-demo.gif?v=2.5.4b" width="900" alt="1 台の PC で Dosyaktar を 2 つ起動した様子: 近くのデバイスが表示され、6 GB のファイルを送信し、相手側が 6 桁の PIN を承認すると、進行状況バーが伸びてステータスバーに“Transfer complete”と表示されます。" />
</p>

<p align="center"><sub>1 台の PC で Dosyaktar を 2 つ起動して録画: デバイスを選び、送信し、相手が承認すれば完了です。</sub></p>

Dosyaktar は、同じ Wi‑Fi または Ethernet 上の Windows PC 間でファイル・フォルダー・**インストール済みゲーム**を転送します。クラウドサービスへのアップロードはないため、容量制限もアカウントも中間サーバーもありません。2 台とも同じ単一の `Dosyaktar.exe` を起動するだけで、インストーラーもランタイムも不要です。

> **公式リンク**
>
> - ウェブサイト: [muhammertasci11.github.io/Dosyaktar](https://muhammertasci11.github.io/Dosyaktar/)
> - コード: [github.com/muhammertasci11/Dosyaktar](https://github.com/muhammertasci11/Dosyaktar)
> - ダウンロード: [Releases ページ](https://github.com/muhammertasci11/Dosyaktar/releases)のみ。ウェブサイトもそこへリンクしています。

## なぜ Dosyaktar

- **設計からローカル。** ファイルは Wi‑Fi または Ethernet 上を直接移動し、クラウドサービス、アカウント、アップロード容量制限を経由しません。
- **大きなファイルのため。** フラッシュモードを有効にすると、ファイルは 4 MB のブロックに分割され、最大 32 本の TCP チャネル（既定 8 本）で並列に転送されるため、単一ソケットではなく回線全体を使えます。
- **ゲームはすぐ使える状態で届く。** Dosyaktar は Steam、Epic、GOG、Battle.net、Ubisoft、EA、Riot のライブラリと単独のゲームフォルダーを検出し、受け取ったゲームを転送先 PC に登録するかフォルダーのまま保持します。
- **スマホも参加。** モバイル画面を開き、QR コードを読み取って PIN を入力するだけ。スマホのブラウザーがアプリなしでファイルを送受信します。
- **小さく、自己完結で、あなたのもの。** 1 つの `.exe`、6 言語、WCAG AA コントラストで確認した 8 テーマ、GitHub API の制限なしで動く更新確認。

## クイックスタート

1. **起動** — 2 台の PC で `Dosyaktar.exe` を開きます。どちらも同じバージョンにする必要があります。
2. **検出** — 相手の PC が数秒でデバイス一覧に表示されます。
3. **ペアリング** — クリックし、両方の画面に出る 6 桁の PIN を確認します。
4. **転送** — ファイルやフォルダーをドロップするか、ゲーム画面でゲームを選びます。
5. **スマホ** — モバイル画面を開き、QR コードを読み取って PIN を入力 — アプリのインストールは不要です。

## ダウンロード

<p align="center">
  <a href="https://github.com/muhammertasci11/Dosyaktar/releases/latest/download/Dosyaktar.exe"><img src="https://img.shields.io/badge/Download-Dosyaktar.exe-6a3bff?style=for-the-badge&amp;logo=windows&amp;logoColor=white" alt="Dosyaktar.exe をダウンロード"></a>
</p>

- **ファイル** — `Dosyaktar.exe`
- **バージョン** — [2.5.4](https://github.com/muhammertasci11/Dosyaktar/releases/tag/v2.5.4)
- **サイズ** — 77.4 MB (77,480,182 bytes)
- **SHA-256** — `624087DD1C1AB43BCF2E8E2BCE8BF5EB77E02F4B1FC3CB9B79249BBE0A3BFE3B`
- **対応 OS** — Windows 10 / 11 (x64)
- **ライセンス** — MIT

> 2 台とも同じバージョンで動作している必要があります。リリース版は起動時に管理者権限を求め（UAC）、`Dosyaktar.exe` 用の Windows ファイアウォール規則を追加します。実行ファイルはまだコード署名されていないため、初回起動時に Windows SmartScreen が警告する場合があります。実行前に上の SHA-256 を確認してください。

### ダウンロードの検証

すべてのリリースはタグ付けされたソースからビルドされます。`Dosyaktar.exe` をダウンロードしたら、ダウンロードフォルダーで PowerShell を開き、次を実行します：

```powershell
(Get-FileHash .\Dosyaktar.exe -Algorithm SHA256).Hash
```

表示されたハッシュが上の SHA-256 と一致する必要があります（大文字・小文字は区別しません）。一致しない場合はファイルを削除し、[Releases ページ](https://github.com/muhammertasci11/Dosyaktar/releases)から再ダウンロードしてください。過去のバージョンもそれぞれのメモとハッシュ付きで掲載されています。

## 仕組み

```mermaid
flowchart LR
    A["PC A<br/>Dosyaktar.exe"] -.->|"UDP 5002 デバイス検出"| B["PC B<br/>Dosyaktar.exe"]
    A -->|"TCP 5003 · 6桁 PIN ペアリング"| B
    A ==>|"TCP 5001 · 4 MB ブロック、最大 32 チャネル"| B
    P["スマホのブラウザー"] -->|"HTTP 5050 · モバイル画面"| A
    B --> R["受信フォルダー"]
    B --> G["Steam / Epic / ライブラリ登録"]
```

- **検出** — 各コピーは UDP 5002 で自分を通知し、ピアごとに最も新しいアドレスを保持します。デバイスに複数のネットワークカードがある場合は Ethernet を Wi‑Fi より、ローカルサブネットを優先します。デバイスは数秒で表示され、設定は不要です。
- **ペアリング** — 転送前に両方の画面に同じ 6 桁の PIN が表示されます。確認するまで何も受け付けません。アカウントもクラウド経由もありません。
- **転送** — ファイルとフォルダーは TCP 5001 で送られます。フラッシュモードを有効にすると 4 MB のブロックに分割され、最大 32 本の並列チャネル（既定 8 本）でストリーミングされます。ウィンドウに進行状況と残り時間が表示され、転送はキャンセルできます。最近の転送は履歴に表示されます。
- **ゲーム** — Dosyaktar はインストール済みライブラリ（Steam、Epic、GOG、Battle.net、Ubisoft、EA、Riot）と単独のゲームフォルダーを検出します。受け取ったゲームは転送先パス向けにメタデータを書き換えてライブラリにインストールされます。Steam/Epic に登録するかフォルダーのまま保持でき、再ダウンロードは不要です。
- **モバイル** — 組み込み HTTP サーバー（既定ポート 5050）がスマホ画面を提供します。スマホはページ内でリアルタイムの進行状況とキャンセル付きでファイルを受信し、256 MB を超えるファイルはブラウザー自身のダウンロードに切り替わります。

## 機能

| 機能 | 内容 |
|---|---|
| **フラッシュ転送** | 4 MB ブロックを最大 32 本の並列 TCP チャネルで転送（既定 8 本）— 大きなファイルでも単一ソケットではなく回線全体を使います |
| **ゲーム転送** | Steam、Epic、GOG、Battle.net、Ubisoft、EA、Riot のライブラリに加え、固定ドライブ・ダウンロード・デスクトップから単独のゲームを検出（Unity、Godot、Java、UWP、Unreal のマーカー） |
| **フォルダー追加** | ゲームのルートまたはゲームを含むフォルダーを選ぶと、ライブラリに追加されます |
| **ワンクリックでゲームをインストール** | 受け取ったゲームはライブラリに表示。Steam/Epic に登録するかフォルダーのまま保持でき、再ダウンロード不要 |
| **ゲームカバー** | ストアに依存せず Steam ストアと公開 CDN からカバーを検索し、ローカルにキャッシュ。API キー不要 |
| **転送履歴** | 送信・受信・ゲームで絞り込み、ゲーム・デバイス・フォルダーで検索。カバーとファイル種類のアイコン付き |
| **受信したファイルの場所を自動的に開く** | 受け取ったファイルの場所がエクスプローラーで自動的に開きます（設定で切り替え） |
| **PIN ペアリング** | 両方の画面に表示される 6 桁コード。アカウントもメールもクラウド経由もありません |
| **モバイルブリッジ** | 組み込み HTTP サーバーとスマホ UI。スマホのブラウザーからページ内の進行状況とキャンセル付きで送受信、インストール不要 |
| **アバター** | 各 PC が選択。検出時に相手へ表示され、送信時は両画面で同じ飛行機アニメーション |
| **6言語** | TR、EN、DE、FR、ES、JA — 再起動なしで即座に切り替わります |
| **8テーマ** | Prism、Midnight、Nordic、Aurora、Sunset、Cyber、Forest、Graphite — すべて WCAG AA コントラストで確認済み |
| **制限なしの更新確認** | GitHub のリリースリダイレクトと `releases.atom` から最新リリースを取得し、API はあくまで予備。確認に失敗したら最新だと表示せず通知します |
| **単一ファイル** | 自己完結型 win-x64 EXE。インストーラー不要、ランタイムの導入も不要 |

## 画面

| ゲームライブラリ | 転送 | 設定 |
|:--:|:--:|:--:|
| ![ゲームライブラリ](docs/shots/ja-games.jpg) | ![転送](docs/shots/ja-send.jpg) | ![設定](docs/shots/ja-settings.jpg) |

<sub>上のスクリーンショットは日本語版です。インターフェースは 6 言語で提供されます。</sub>

## アーキテクチャ

| コンポーネント | 役割 |
|---|---|
| `MainWindow.xaml` / `MainWindow.xaml.cs` | 単一ウィンドウ: 送信、検出、ゲーム、モバイル、履歴、設定の各画面 |
| `Services/NetworkDiscovery.cs` | UDP 5002 デバイス検出 |
| `Services/PairingService.cs` | TCP 5003 PIN ペアリング |
| `Services/FileTransferService.cs` | TCP 5001、任意のマルチチャネル転送パイプライン |
| `Services/GameLibraryService.cs` | ストア別ゲーム検出 |
| `Services/GameTransferService.cs` | ゲーム転送とメタデータの書き換え |
| `Services/GameCoverService.cs` | Steam ストア/CDN のカバー検索とローカルキャッシュ |
| `Services/MobileServer.cs` | 組み込み HTTP サーバー（既定 5050）とスマホ UI |
| `Services/HistoryService.cs` | 転送履歴 |
| `Services/UpdateService.cs` | GitHub Releases の更新確認（リリースリダイレクト、atom フィード、API フォールバック） |
| `Localization/Loc.cs` | 6言語の実行時テキスト |
| `ThemeManager.cs` | 8つのテーマパレット |

## ネットワーク内にとどまるもの

- **ファイルは LAN から出ません。** 転送は 2 台の PC 間を TCP で直接行き来し、クラウドサービスやこのプロジェクトへアップロードされません。テレメトリーもアカウントもありません。
- **外部への通信は限定的です。** ネットワーク外への接続は、任意の GitHub 更新確認（`releases/latest`、`releases.atom`、最後の手段として `api.github.com`）と、Steam の公開ストア/CDN からのゲームカバー画像（`%LOCALAPPDATA%\Dosyaktar\covers` にキャッシュ）だけです。転送はオフラインでも動作します。
- **ペアリングは明示的です。** 両方の画面に表示される 6 桁の PIN を確認するまで、転送は受け付けられません。
- **ファイアウォール規則は対象を絞っています。** 起動時に実行中の `Dosyaktar.exe` のパスに対する受信 Windows ファイアウォール規則を確認し、EXE が別のパスに移動した場合は規則を作り直します。
- **オープンソース。** ソース全体は MIT ライセンスでこのリポジトリにあります。セキュリティの問題は [SECURITY.md](SECURITY.md) の手順で非公開に報告してください。

## ソースからビルド

Windows に .NET 8 SDK が必要です。ビルド前に実行中の Dosyaktar を閉じてください。

```powershell
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar
dotnet build Dosyaktar\Dosyaktar.csproj -c Debug --nologo -v q
dotnet publish Dosyaktar\Dosyaktar.csproj -c Release
```

単一ファイル EXE は `Dosyaktar\bin\Release\net8.0-windows\win-x64\publish\Dosyaktar.exe` に出力されます。

テーマのコントラストはリポジトリのチェッカーで検証します。すべてのパレットが WCAG AA（4.5:1）以上である必要があります：

```powershell
dotnet run --project tools\contrastcheck
```

## FAQ

**Dosyaktar は無料ですか？** はい。MIT ライセンスのオープンソースで、有料プラン、アカウント、サブスクリプションはありません。

**インターネットは必要ですか？** 転送には不要です。2 台の PC が同じ Wi‑Fi または Ethernet にあれば十分です。インターネットを使うのは、任意の更新確認とゲームカバー画像の取得だけです。

**対応する Windows のバージョンは？** Windows 10 と Windows 11 の 64 ビット（x64）です。

**2 台とも同じバージョンが必要ですか？** はい。どちらも最新リリースに保ってください。設定画面で更新を確認できます。

**Windows が管理者権限を求めるのはなぜですか？** `Dosyaktar.exe` 用の受信 Windows ファイアウォール規則を追加するため、管理者として実行されます。EXE を別のパスに移動すると規則は自動的に作り直されます。

**受信したファイルはどこに保存されますか？** 設定で指定したフォルダー（既定はユーザープロファイル下の `Downloads\Dosyaktar`）です。受信した項目の場所はエクスプローラーで自動的に開けます（設定 → 受信したファイルの場所を自動的に開く）。

**ゲーム転送はどう動きますか？** Dosyaktar は Steam、Epic、GOG、Battle.net、Ubisoft、EA、Riot のライブラリと単独のゲームフォルダーを検出します。受信側 PC ではゲームがライブラリに表示され、Steam/Epic に登録するかフォルダーのまま保持でき、再ダウンロードは不要です。

**スマホで使えますか？** はい。モバイル画面を開き、QR コードを読み取って PIN を入力します。スマホ画面はブラウザーで動作し、256 MB までのファイルは進行状況とキャンセル付きでページ内に受信し、それより大きいファイルはブラウザーのダウンロードマネージャーを使います。

**更新確認は GitHub のレート制限にかからずにどう動きますか？** まず `releases/latest` のページリダイレクトと `releases.atom` フィードから最新リリースを読み取るため、`api.github.com` が制限されていても動作します。API はあくまで予備です。すべて失敗した場合は、最新だと表示せずにステータスバーで確認失敗を通知します。

**macOS や Linux 版はありますか？** ありません。Dosyaktar は Windows 10/11（x64）向けの WPF アプリケーションです。

## ロードマップ

固定のリリース予定はありません。出荷された変更は [Releases ページ](https://github.com/muhammertasci11/Dosyaktar/releases) に掲載されます。アイデアや不具合報告は [Issues](https://github.com/muhammertasci11/Dosyaktar/issues) で管理しています。次のバージョンに反映したいものがあれば Issue を開いてください。

## コントリビュート

プルリクエストと不具合報告を歓迎します。大きな変更は先に Issue を開き、各プルリクエストは 1 つの話題に絞り、テスト方法を書いてください。.NET 8 SDK でビルドし、ビルドがエラー 0 件で終わることを確認します。新しい UI 文言は `Dosyaktar/Resources/strings.json` に 6 言語すべてで追加してください（EN、DE、FR、ES、JA は必須。不足キーはトルコ語にフォールバックします）。見た目の変更にはスクリーンショットを添え、`dotnet run --project tools\contrastcheck` を実行してコントラストが 4.5:1 以上であることを確認してください。詳細なチェックリストは [CONTRIBUTING.md](CONTRIBUTING.md) にあります。

## 言語

インターフェースとこのドキュメントは 6 言語で提供されます。未登録の文言はキーではなくトルコ語にフォールバックします。

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; **日本語**

## 作者

**[Muhammer Taşçı](https://muhammertasci11.github.io/)** — メカトロニクス工学専攻、ソフトウェアおよび自動化開発者。

## ライセンス

MIT — [LICENSE](LICENSE) を参照してください。
