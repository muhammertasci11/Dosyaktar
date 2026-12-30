<div align="center">

<img src="Dosyaktar/Assets/icon.png" width="96" height="96" alt="Dosyaktar" />

# Dosyaktar

**Fichiers, dossiers et jeux installés sur votre réseau local. Sans Internet, sans compte, sans publicité.**

[![Latest release](https://img.shields.io/github/v/release/muhammertasci11/Dosyaktar?style=flat-square&logo=github&label=release)](https://github.com/muhammertasci11/Dosyaktar/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/muhammertasci11/Dosyaktar/total?style=flat-square&label=downloads)](https://github.com/muhammertasci11/Dosyaktar/releases)
[![License: MIT](https://img.shields.io/github/license/muhammertasci11/Dosyaktar?style=flat-square&label=license)](LICENSE)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4?style=flat-square&logo=dotnet)
![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d6?style=flat-square&logo=windows)
![Languages](https://img.shields.io/badge/languages-6-0bbfd6?style=flat-square)

[Site web](https://muhammertasci11.github.io/Dosyaktar/) &nbsp;·&nbsp; [Télécharger](https://github.com/muhammertasci11/Dosyaktar/releases/latest) &nbsp;·&nbsp; [Versions](https://github.com/muhammertasci11/Dosyaktar/releases) &nbsp;·&nbsp; [Issues](https://github.com/muhammertasci11/Dosyaktar/issues)

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; **Français** &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

</div>

<p align="center">
  <img src="docs/shots/dosyaktar-demo.gif?v=2.5.4b" width="900" alt="Deux fenêtres Dosyaktar sur une machine : un appareil proche apparaît, un fichier de 6 Go est envoyé, l’autre côté valide le code PIN à 6 chiffres, la barre de progression se remplit et la barre d’état affiche « Transfer complete »." />
</p>

<p align="center"><sub>Enregistré avec deux fenêtres Dosyaktar sur une même machine : choisir l’appareil, envoyer, accepter, terminé.</sub></p>

Dosyaktar transfère fichiers, dossiers et **jeux installés** entre ordinateurs Windows du même réseau Wi‑Fi ou Ethernet. Rien n'est envoyé vers un service cloud : pas de quota, pas de compte et pas de serveur intermédiaire. Les deux ordinateurs lancent le même `Dosyaktar.exe` unique ; aucun installateur et aucune runtime à installer.

> **Liens officiels**
>
> - Site web : [muhammertasci11.github.io/Dosyaktar](https://muhammertasci11.github.io/Dosyaktar/)
> - Code : [github.com/muhammertasci11/Dosyaktar](https://github.com/muhammertasci11/Dosyaktar)
> - Téléchargements : uniquement depuis la [page Releases](https://github.com/muhammertasci11/Dosyaktar/releases). Le site web y renvoie aussi.

## Pourquoi Dosyaktar

- **Local par conception.** Les fichiers voyagent directement sur votre réseau Wi‑Fi ou Ethernet ; rien ne passe par un service cloud, un compte ou un quota d'envoi.
- **Conçu pour les gros fichiers.** Avec le mode Flash activé, les fichiers sont découpés en blocs de 4 Mo et transportés sur jusqu'à 32 canaux TCP parallèles (8 par défaut), pour utiliser la liaison au lieu d'un seul socket.
- **Les jeux arrivent prêts.** Dosyaktar analyse les bibliothèques Steam, Epic, GOG, Battle.net, Ubisoft, EA et Riot, ainsi que les dossiers de jeux autonomes, et enregistre un jeu reçu sur le PC cible ou le conserve comme dossier.
- **Votre téléphone s'y met aussi.** Ouvrez la page Mobile, scannez le QR code et saisissez le PIN ; le navigateur du téléphone envoie et reçoit des fichiers sans installer d'application.
- **Petit, autonome et à vous.** Un seul `.exe`, six langues, huit thèmes vérifiés au contraste WCAG AA et une vérification des mises à jour qui fonctionne sans le quota de l'API GitHub.

## Démarrage rapide

1. **Lancer** — ouvrez `Dosyaktar.exe` sur les deux ordinateurs. Les deux doivent avoir la même version.
2. **Découvrir** — l'autre ordinateur apparaît dans la liste des appareils en quelques secondes.
3. **Appairer** — cliquez dessus et confirmez le PIN à 6 chiffres affiché sur les deux écrans.
4. **Transférer** — déposez fichiers ou dossiers, ou choisissez un jeu dans la page Jeux.
5. **Téléphone** — ouvrez la page Mobile, scannez le QR code et saisissez le PIN ; aucune application à installer.

## Téléchargement

<p align="center">
  <a href="https://github.com/muhammertasci11/Dosyaktar/releases/latest/download/Dosyaktar.exe"><img src="https://img.shields.io/badge/Download-Dosyaktar.exe-6a3bff?style=for-the-badge&amp;logo=windows&amp;logoColor=white" alt="Télécharger Dosyaktar.exe"></a>
</p>

- **Fichier** — `Dosyaktar.exe`
- **Version** — [2.5.4](https://github.com/muhammertasci11/Dosyaktar/releases/tag/v2.5.4)
- **Taille** — 77,4 Mo (77 480 182 octets)
- **SHA-256** — `624087DD1C1AB43BCF2E8E2BCE8BF5EB77E02F4B1FC3CB9B79249BBE0A3BFE3B`
- **Système** — Windows 10 / 11 (x64)
- **Licence** — MIT

> Les deux ordinateurs doivent utiliser la même version. La version publiée demande les droits administrateur au lancement (UAC) afin d'ajouter la règle de pare-feu Windows pour `Dosyaktar.exe`. L'exécutable n'est pas encore signé, Windows SmartScreen peut donc avertir au premier lancement ; vérifiez le SHA-256 ci-dessus avant de l'exécuter.

### Vérifier un téléchargement

Chaque version est compilée depuis les sources étiquetées. Après avoir téléchargé `Dosyaktar.exe`, ouvrez PowerShell dans le dossier de téléchargement et exécutez :

```powershell
(Get-FileHash .\Dosyaktar.exe -Algorithm SHA256).Hash
```

Le hash affiché doit correspondre au SHA-256 ci-dessus (la casse n'a pas d'importance). S'il diffère, supprimez le fichier et téléchargez-le à nouveau depuis la [page Releases](https://github.com/muhammertasci11/Dosyaktar/releases). Les anciennes versions y figurent avec leurs propres notes et hashes.

## Fonctionnement

```mermaid
flowchart LR
    A["PC A<br/>Dosyaktar.exe"] -.->|"UDP 5002 découverte"| B["PC B<br/>Dosyaktar.exe"]
    A -->|"TCP 5003 · appairage PIN à 6 chiffres"| B
    A ==>|"TCP 5001 · blocs de 4 Mo, jusqu'à 32 canaux"| B
    P["Navigateur du téléphone"] -->|"HTTP 5050 · page Mobile"| A
    B --> R["Dossier de réception"]
    B --> G["Enregistrement Steam / Epic / bibliothèque"]
```

- **Découverte** — chaque copie s'annonce en UDP 5002 et conserve l'adresse la plus fraîche pour chaque pair, en préférant Ethernet au Wi‑Fi et le sous-réseau local lorsqu'un appareil possède plusieurs cartes réseau. Les appareils apparaissent en quelques secondes, sans configuration.
- **Appairage** — avant un transfert, les deux écrans affichent le même PIN à 6 chiffres. Rien n'est accepté avant votre confirmation ; pas de compte, pas de détour par le cloud.
- **Transfert** — fichiers et dossiers passent par TCP 5001. Avec le mode Flash activé, ils sont découpés en blocs de 4 Mo et diffusés sur jusqu'à 32 canaux parallèles (8 par défaut) ; la fenêtre affiche la progression et le temps restant, et les transferts peuvent être annulés. Les transferts récents sont listés dans l'historique.
- **Jeux** — Dosyaktar analyse les bibliothèques installées (Steam, Epic, GOG, Battle.net, Ubisoft, EA, Riot) et les dossiers de jeux autonomes. Un jeu reçu est installé dans la bibliothèque avec ses métadonnées réécrites pour le chemin cible ; vous pouvez l'enregistrer sur Steam/Epic ou le garder comme dossier, sans re-téléchargement.
- **Mobile** — le serveur HTTP embarqué (port 5050 par défaut) sert la page téléphone. Le téléphone reçoit les fichiers dans la page avec progression en direct et annulation ; au-delà de 256 Mo, le téléchargement revient au gestionnaire du navigateur.

## Fonctions

| Fonction | Effet |
|---|---|
| **Transfert Flash** | blocs de 4 Mo sur jusqu'à 32 canaux TCP parallèles (8 par défaut) — les gros fichiers utilisent la liaison au lieu d'un socket |
| **Transfert de jeux** | bibliothèques Steam, Epic, GOG, Battle.net, Ubisoft, EA et Riot, plus détection de jeux autonomes dans les lecteurs fixes, Téléchargements et Bureau (marqueurs Unity, Godot, Java, UWP et Unreal) |
| **Ajouter un dossier** | choisissez une racine de jeu ou un dossier contenant des jeux ; il est ajouté à votre bibliothèque |
| **Installation d'un jeu en un clic** | les jeux reçus apparaissent dans la bibliothèque ; à enregistrer dans Steam/Epic ou à garder comme dossier, sans re-téléchargement |
| **Jaquettes** | recherche indépendante du fournisseur dans la boutique Steam et le CDN public, mise en cache localement ; aucune clé API |
| **Historique des transferts** | filtrer par envoyés, reçus ou jeux ; rechercher par jeu, appareil ou dossier ; jaquettes et icônes de type de fichier |
| **Ouvrir automatiquement l'emplacement reçu** | l'emplacement du fichier reçu s'ouvre automatiquement dans l'Explorateur (option dans Paramètres) |
| **Appairage par PIN** | code à 6 chiffres affiché sur les deux écrans ; sans compte, sans e-mail, sans détour par le cloud |
| **Passerelle mobile** | serveur HTTP embarqué et interface téléphone ; envoyer et recevoir depuis le navigateur du téléphone avec progression et annulation dans la page, rien à installer |
| **Avatars** | chaque PC en choisit un ; les pairs le voient dans la découverte et un envoi joue la même animation d'avion sur les deux écrans |
| **Six langues** | TR, EN, DE, FR, ES, JA — changement immédiat, sans redémarrage |
| **Huit thèmes** | Prism, Midnight, Nordic, Aurora, Sunset, Cyber, Forest, Graphite — tous vérifiés au contraste WCAG AA |
| **Mises à jour sans quota** | détermine la dernière version via la redirection de release GitHub et `releases.atom`, l'API seulement en secours ; un échec est signalé au lieu d'annoncer que l'application est à jour |
| **Un seul fichier** | EXE win-x64 autonome, sans installateur ni runtime à installer |

## Aperçus

| Bibliothèque de jeux | Transfert | Paramètres |
|:--:|:--:|:--:|
| ![Bibliothèque de jeux](docs/shots/fr-games.jpg) | ![Transfert](docs/shots/fr-send.jpg) | ![Paramètres](docs/shots/fr-settings.jpg) |

<sub>Les captures ci-dessus sont en français ; l'interface existe en six langues.</sub>

## Architecture

| Composant | Rôle |
|---|---|
| `MainWindow.xaml` / `MainWindow.xaml.cs` | fenêtre unique : pages Envoyer, Découvrir, Jeux, Mobile, Historique et Paramètres |
| `Services/NetworkDiscovery.cs` | découverte des appareils en UDP 5002 |
| `Services/PairingService.cs` | appairage par PIN en TCP 5003 |
| `Services/FileTransferService.cs` | TCP 5001, transfert par blocs avec pipeline multicanal optionnel |
| `Services/GameLibraryService.cs` | analyse des jeux par fournisseur |
| `Services/GameTransferService.cs` | transfert de jeu et réécriture des métadonnées |
| `Services/GameCoverService.cs` | recherche de jaquettes dans la boutique/CDN Steam et cache local |
| `Services/MobileServer.cs` | serveur HTTP embarqué (5050 par défaut) et interface téléphone |
| `Services/HistoryService.cs` | historique des transferts |
| `Services/UpdateService.cs` | vérification des mises à jour GitHub Releases (redirection de release, flux atom, API en secours) |
| `Localization/Loc.cs` | textes d'exécution pour six langues |
| `ThemeManager.cs` | huit palettes de thème |

## Ce qui reste sur votre réseau

- **Vos fichiers ne quittent jamais le LAN.** Les transferts passent directement entre les deux ordinateurs via TCP ; rien n'est envoyé vers un service cloud ni vers ce projet. Aucune télémétrie, aucun compte.
- **Les requêtes sortantes sont limitées.** Les seules connexions hors de votre réseau sont la vérification facultative des mises à jour sur GitHub (`releases/latest`, `releases.atom` et `api.github.com` en dernier recours) et les jaquettes de jeux depuis la boutique/CDN public de Steam, mises en cache sous `%LOCALAPPDATA%\Dosyaktar\covers`. Les transferts fonctionnent hors ligne.
- **L'appairage est explicite.** Un ordinateur n'accepte un transfert qu'après confirmation du PIN à 6 chiffres affiché sur les deux écrans.
- **La règle de pare-feu est ciblée.** Au lancement, Dosyaktar s'assure qu'une règle de pare-feu Windows entrante existe pour le chemin de `Dosyaktar.exe` en cours d'exécution ; la règle est recréée si l'EXE est déplacé.
- **Open source.** Tout le code source est dans ce dépôt sous licence MIT. Signalez les problèmes de sécurité en privé comme décrit dans [SECURITY.md](SECURITY.md).

## Compiler depuis les sources

Nécessite le SDK .NET 8 sous Windows. Fermez toute instance de Dosyaktar en cours avant de compiler.

```powershell
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar
dotnet build Dosyaktar\Dosyaktar.csproj -c Debug --nologo -v q
dotnet publish Dosyaktar\Dosyaktar.csproj -c Release
```

L'EXE monofichier se trouve dans `Dosyaktar\bin\Release\net8.0-windows\win-x64\publish\Dosyaktar.exe`.

Le contraste des thèmes est vérifié par le contrôleur du dépôt ; chaque palette doit rester à WCAG AA (4,5:1) ou plus :

```powershell
dotnet run --project tools\contrastcheck
```

## FAQ

**Dosyaktar est-il gratuit ?** Oui. Il est open source sous licence MIT ; pas d'offre payante, de compte ni d'abonnement.

**Faut-il Internet ?** Non pour les transferts : les deux PC doivent seulement être sur le même réseau Wi‑Fi ou Ethernet. Internet ne sert qu'à la vérification facultative des mises à jour et au chargement des jaquettes.

**Quelles versions de Windows sont prises en charge ?** Windows 10 et Windows 11, 64 bits (x64).

**Les deux ordinateurs doivent-ils avoir la même version ?** Oui. Gardez les deux sur la dernière version ; la page Paramètres vérifie les mises à jour.

**Pourquoi Windows demande-t-il les droits administrateur ?** L'application s'exécute avec élévation pour ajouter une règle de pare-feu Windows entrante pour `Dosyaktar.exe` ; la règle est recréée automatiquement si l'EXE est déplacé.

**Où sont enregistrés les fichiers reçus ?** Dans le dossier défini dans les Paramètres (par défaut `Downloads\Dosyaktar` sous votre profil utilisateur). L'emplacement du fichier reçu peut s'ouvrir automatiquement dans l'Explorateur (Paramètres → Ouvrir automatiquement l'emplacement du fichier reçu).

**Comment fonctionne le transfert de jeux ?** Dosyaktar analyse les bibliothèques Steam, Epic, GOG, Battle.net, Ubisoft, EA et Riot ainsi que les dossiers de jeux autonomes. Sur le PC destinataire, le jeu apparaît dans la bibliothèque ; vous pouvez l'enregistrer sur Steam/Epic ou le garder comme dossier, sans le retélécharger.

**Fonctionne-t-il avec un téléphone ?** Oui. Ouvrez la page Mobile, scannez le QR code et saisissez le PIN. La page téléphone s'exécute dans le navigateur ; les fichiers jusqu'à 256 Mo sont reçus dans la page avec progression et annulation, les plus gros passent par le gestionnaire de téléchargement du navigateur.

**Comment la vérification des mises à jour évite-t-elle les limites de GitHub ?** Elle lit d'abord la dernière version via la redirection de la page `releases/latest` et le flux `releases.atom`, et continue donc de fonctionner quand `api.github.com` est limité ; l'API n'est qu'un secours. Si tous les chemins échouent, la barre d'état signale un échec au lieu d'annoncer que l'application est à jour.

**Existe-t-il une version macOS ou Linux ?** Non. Dosyaktar est une application WPF pour Windows 10/11 (x64).

## Feuille de route

Il n'y a pas de calendrier de publication fixe. Les changements livrés sont listés sur la [page Releases](https://github.com/muhammertasci11/Dosyaktar/releases). Les idées et rapports de bogues sont suivis dans les [Issues](https://github.com/muhammertasci11/Dosyaktar/issues) ; ouvrez-en une pour orienter la prochaine version.

## Contribuer

Les pull requests et rapports de bogues sont bienvenus. Ouvrez d'abord une issue pour les changements importants, gardez chaque pull request centrée sur un sujet et expliquez comment vous l'avez testée. Compilez avec le SDK .NET 8 et vérifiez que la compilation se termine avec 0 erreur. Les nouveaux textes d'interface doivent être ajoutés dans les six langues dans `Dosyaktar/Resources/strings.json` (EN, DE, FR, ES et JA sont obligatoires ; les clés manquantes retombent sur le turc). Pour les changements visuels, joignez une capture d'écran et exécutez `dotnet run --project tools\contrastcheck` pour vérifier que le contraste reste à 4,5:1 ou plus. La liste complète est dans [CONTRIBUTING.md](CONTRIBUTING.md).

## Langues

L'interface et cette documentation existent en six langues. Un texte manquant retombe sur le turc, jamais sur une clé.

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; **Français** &nbsp;·&nbsp; [Español](README.es.md) &nbsp;·&nbsp; [日本語](README.ja.md)

## Auteur

**[Muhammer Taşçı](https://muhammertasci11.github.io/)** — étudiant en mécatronique, développeur logiciel et automatisation.

## Licence

MIT — voir [LICENSE](LICENSE).
