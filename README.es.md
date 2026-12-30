<div align="center">

<img src="Dosyaktar/Assets/icon.png" width="96" height="96" alt="Dosyaktar" />

# Dosyaktar

**Archivos, carpetas y juegos instalados por tu red local. Sin Internet, sin cuenta, sin anuncios.**

[![Latest release](https://img.shields.io/github/v/release/muhammertasci11/Dosyaktar?style=flat-square&logo=github&label=release)](https://github.com/muhammertasci11/Dosyaktar/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/muhammertasci11/Dosyaktar/total?style=flat-square&label=downloads)](https://github.com/muhammertasci11/Dosyaktar/releases)
[![License: MIT](https://img.shields.io/github/license/muhammertasci11/Dosyaktar?style=flat-square&label=license)](LICENSE)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4?style=flat-square&logo=dotnet)
![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078d6?style=flat-square&logo=windows)
![Languages](https://img.shields.io/badge/languages-6-0bbfd6?style=flat-square)

[Sitio web](https://muhammertasci11.github.io/Dosyaktar/) &nbsp;·&nbsp; [Descargar](https://github.com/muhammertasci11/Dosyaktar/releases/latest) &nbsp;·&nbsp; [Versiones](https://github.com/muhammertasci11/Dosyaktar/releases) &nbsp;·&nbsp; [Issues](https://github.com/muhammertasci11/Dosyaktar/issues)

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; **Español** &nbsp;·&nbsp; [日本語](README.ja.md)

</div>

<p align="center">
  <img src="docs/shots/dosyaktar-demo.gif?v=2.5.4b" width="900" alt="Dos ventanas de Dosyaktar en un equipo: aparece un dispositivo cercano, se envía un archivo de 6 GB, el otro lado acepta el PIN de 6 dígitos, la barra de progreso se llena y la barra de estado muestra «Transfer complete»." />
</p>

<p align="center"><sub>Grabado con dos ventanas de Dosyaktar en un mismo equipo: elige el dispositivo, envía, acepta, listo.</sub></p>

Dosyaktar mueve archivos, carpetas y **juegos instalados** entre ordenadores Windows de la misma red Wi‑Fi o Ethernet. Nada se sube a un servicio en la nube, así que no hay cuota, ni cuenta, ni servidor intermedio. Ambas máquinas ejecutan el mismo `Dosyaktar.exe` único; no hay instalador ni runtime que instalar.

> **Enlaces oficiales**
>
> - Sitio web: [muhammertasci11.github.io/Dosyaktar](https://muhammertasci11.github.io/Dosyaktar/)
> - Código: [github.com/muhammertasci11/Dosyaktar](https://github.com/muhammertasci11/Dosyaktar)
> - Descargas: solo desde la [página de Releases](https://github.com/muhammertasci11/Dosyaktar/releases). El sitio web también enlaza allí.

## Por qué Dosyaktar

- **Local por diseño.** Los archivos viajan directamente por tu red Wi‑Fi o Ethernet; nada pasa por un servicio en la nube, una cuenta o una cuota de subida.
- **Hecho para archivos grandes.** Con el modo Flash activado, los archivos se dividen en bloques de 4 MB y se transportan por hasta 32 canales TCP en paralelo (8 por defecto), para usar el enlace en lugar de un solo socket.
- **Los juegos llegan listos.** Dosyaktar explora las bibliotecas de Steam, Epic, GOG, Battle.net, Ubisoft, EA y Riot, además de carpetas de juegos independientes, y registra el juego recibido en el PC de destino o lo conserva como carpeta.
- **Tu teléfono también participa.** Abre la página Móvil, escanea el código QR e introduce el PIN; el navegador del móvil envía y recibe archivos sin instalar ninguna app.
- **Pequeño, autocontenido y tuyo.** Un solo `.exe`, seis idiomas, ocho temas comprobados con contraste WCAG AA y una comprobación de actualizaciones que funciona sin la cuota de la API de GitHub.

## Inicio rápido

1. **Abrir** — abre `Dosyaktar.exe` en los dos ordenadores. Ambos deben tener la misma versión.
2. **Descubrir** — el otro equipo aparece en la lista de dispositivos en unos segundos.
3. **Emparejar** — haz clic en él y confirma el PIN de 6 dígitos que muestran ambas pantallas.
4. **Transferir** — suelta archivos o carpetas, o elige un juego en la página Juegos.
5. **Móvil** — abre la página Móvil, escanea el código QR e introduce el PIN; no hay que instalar nada.

## Descarga

<p align="center">
  <a href="https://github.com/muhammertasci11/Dosyaktar/releases/latest/download/Dosyaktar.exe"><img src="https://img.shields.io/badge/Download-Dosyaktar.exe-6a3bff?style=for-the-badge&amp;logo=windows&amp;logoColor=white" alt="Descargar Dosyaktar.exe"></a>
</p>

- **Archivo** — `Dosyaktar.exe`
- **Versión** — [2.5.4](https://github.com/muhammertasci11/Dosyaktar/releases/tag/v2.5.4)
- **Tamaño** — 77,4 MB (77 480 182 bytes)
- **SHA-256** — `624087DD1C1AB43BCF2E8E2BCE8BF5EB77E02F4B1FC3CB9B79249BBE0A3BFE3B`
- **Sistema** — Windows 10 / 11 (x64)
- **Licencia** — MIT

> Los dos equipos deben usar la misma versión. La versión publicada pide permisos de administrador al iniciarse (UAC) para añadir la regla del firewall de Windows para `Dosyaktar.exe`. El ejecutable aún no está firmado, así que Windows SmartScreen puede avisar en el primer inicio; comprueba el SHA-256 de arriba antes de ejecutarlo.

### Comprobar una descarga

Cada versión se compila desde el código etiquetado. Después de descargar `Dosyaktar.exe`, abre PowerShell en la carpeta de descargas y ejecuta:

```powershell
(Get-FileHash .\Dosyaktar.exe -Algorithm SHA256).Hash
```

El hash impreso debe coincidir con el SHA-256 de arriba (las mayúsculas no importan). Si es distinto, borra el archivo y vuelve a descargarlo desde la [página de Releases](https://github.com/muhammertasci11/Dosyaktar/releases). Las versiones anteriores aparecen allí con sus propias notas y hashes.

## Cómo funciona

```mermaid
flowchart LR
    A["PC A<br/>Dosyaktar.exe"] -.->|"UDP 5002 descubrimiento"| B["PC B<br/>Dosyaktar.exe"]
    A -->|"TCP 5003 · emparejamiento con PIN de 6 dígitos"| B
    A ==>|"TCP 5001 · bloques de 4 MB, hasta 32 canales"| B
    P["Navegador del móvil"] -->|"HTTP 5050 · página Móvil"| A
    B --> R["Carpeta de destino"]
    B --> G["Registro en Steam / Epic / biblioteca"]
```

- **Descubrimiento** — cada copia se anuncia por UDP 5002 y guarda la dirección más reciente de cada par, prefiriendo Ethernet sobre Wi‑Fi y la subred local cuando un equipo tiene varias tarjetas de red. Los dispositivos aparecen en unos segundos y no necesitan configuración.
- **Emparejamiento** — antes de una transferencia, ambas pantallas muestran el mismo PIN de 6 dígitos. Nada se acepta hasta que lo confirmas; no hay cuenta ni ida y vuelta a la nube.
- **Transferencia** — los archivos y carpetas van por TCP 5001. Con el modo Flash activado, se dividen en bloques de 4 MB y se transmiten por hasta 32 canales en paralelo (8 por defecto); la ventana muestra el progreso y el tiempo restante, y las transferencias se pueden cancelar. Las transferencias recientes aparecen en el Historial.
- **Juegos** — Dosyaktar explora las bibliotecas instaladas (Steam, Epic, GOG, Battle.net, Ubisoft, EA, Riot) y las carpetas de juegos independientes. Un juego recibido se instala en la biblioteca con sus metadatos reescritos para la ruta de destino; puedes registrarlo en Steam/Epic o conservarlo como carpeta, sin volver a descargarlo.
- **Móvil** — el servidor HTTP embebido (puerto 5050 por defecto) sirve la página del teléfono. El teléfono recibe los archivos dentro de la página con progreso en directo y cancelación; los archivos de más de 256 MB pasan a la descarga propia del navegador.

## Funciones

| Función | Qué hace |
|---|---|
| **Transferencia Flash** | bloques de 4 MB por hasta 32 canales TCP en paralelo (8 por defecto) — los archivos grandes usan el enlace en lugar de un solo socket |
| **Transferencia de juegos** | bibliotecas de Steam, Epic, GOG, Battle.net, Ubisoft, EA y Riot, además de detección de juegos independientes en discos fijos, Descargas y Escritorio (marcadores de Unity, Godot, Java, UWP y Unreal) |
| **Añadir carpeta** | elige la raíz de un juego o una carpeta que contenga juegos; se añade a tu biblioteca |
| **Instalación de juegos con un clic** | los juegos recibidos aparecen en la biblioteca; regístralos en Steam/Epic o guárdalos como carpeta, sin volver a descargar |
| **Carátulas de juegos** | búsqueda independiente del proveedor en la tienda de Steam y su CDN público, con caché local; sin clave API |
| **Historial de transferencias** | filtra por enviados, recibidos o juegos; busca por juego, dispositivo o carpeta; carátulas e iconos de tipo de archivo |
| **Abrir automáticamente la ubicación recibida** | la ubicación del archivo recibido se abre automáticamente en el Explorador (opción en Ajustes) |
| **Emparejamiento por PIN** | código de 6 dígitos mostrado en ambas pantallas; sin cuenta, sin correo, sin pasar por la nube |
| **Puente móvil** | servidor HTTP embebido e interfaz para el teléfono; envía y recibe desde el navegador del móvil con progreso y cancelación dentro de la página, nada que instalar |
| **Avatares** | cada PC elige uno; los pares lo ven en el descubrimiento y un envío reproduce la misma animación de avión en ambas pantallas |
| **Seis idiomas** | TR, EN, DE, FR, ES, JA — cambia al instante, sin reiniciar |
| **Ocho temas** | Prism, Midnight, Nordic, Aurora, Sunset, Cyber, Forest, Graphite — todos verificados con contraste WCAG AA |
| **Actualizaciones sin cuota** | obtiene la última versión mediante la redirección de release de GitHub y `releases.atom`, con la API solo como respaldo; si la comprobación falla se informa, en lugar de decir que la app está al día |
| **Un solo archivo** | EXE win-x64 autocontenido, sin instalador ni runtime que instalar |

## Capturas

| Biblioteca de juegos | Transferencia | Ajustes |
|:--:|:--:|:--:|
| ![Biblioteca de juegos](docs/shots/es-games.jpg) | ![Transferencia](docs/shots/es-send.jpg) | ![Ajustes](docs/shots/es-settings.jpg) |

<sub>Las capturas de arriba están en español; la interfaz viene en seis idiomas.</sub>

## Arquitectura

| Componente | Responsabilidad |
|---|---|
| `MainWindow.xaml` / `MainWindow.xaml.cs` | ventana única: páginas Enviar, Descubrir, Juegos, Móvil, Historial y Ajustes |
| `Services/NetworkDiscovery.cs` | descubrimiento de equipos por UDP 5002 |
| `Services/PairingService.cs` | emparejamiento por PIN en TCP 5003 |
| `Services/FileTransferService.cs` | TCP 5001, transferencia por bloques con canal múltiple opcional |
| `Services/GameLibraryService.cs` | exploración de juegos por proveedor |
| `Services/GameTransferService.cs` | transferencia de juegos y reescritura de metadatos |
| `Services/GameCoverService.cs` | búsqueda de carátulas en la tienda/CDN de Steam y caché local |
| `Services/MobileServer.cs` | servidor HTTP embebido (5050 por defecto) e interfaz móvil |
| `Services/HistoryService.cs` | historial de transferencias |
| `Services/UpdateService.cs` | comprobación de actualizaciones en GitHub Releases (redirección de release, feed atom, API como respaldo) |
| `Localization/Loc.cs` | textos en tiempo de ejecución para seis idiomas |
| `ThemeManager.cs` | ocho paletas de tema |

## Qué se queda en tu red

- **Tus archivos nunca salen de la LAN.** Las transferencias van directamente entre los dos ordenadores por TCP; nada se sube a un servicio en la nube ni a este proyecto. No hay telemetría ni cuenta.
- **Las peticiones salientes son limitadas.** Las únicas conexiones fuera de tu red son la comprobación opcional de actualizaciones en GitHub (`releases/latest`, `releases.atom` y `api.github.com` como último respaldo) y las carátulas de juegos de la tienda/CDN público de Steam, guardadas en caché en `%LOCALAPPDATA%\Dosyaktar\covers`. Las transferencias funcionan sin conexión.
- **El emparejamiento es explícito.** Un equipo solo acepta una transferencia después de confirmar el PIN de 6 dígitos mostrado en ambas pantallas.
- **La regla del firewall está acotada.** Al iniciarse, Dosyaktar asegura que exista una regla de entrada del firewall de Windows para la ruta del `Dosyaktar.exe` en ejecución; si el EXE se mueve a otra ruta, la regla se vuelve a crear.
- **Código abierto.** Todo el código fuente está en este repositorio bajo la licencia MIT. Informa de problemas de seguridad en privado como se describe en [SECURITY.md](SECURITY.md).

## Compilar desde el código

Requiere el SDK de .NET 8 en Windows. Cierra cualquier Dosyaktar en ejecución antes de compilar.

```powershell
git clone https://github.com/muhammertasci11/Dosyaktar.git
cd Dosyaktar
dotnet build Dosyaktar\Dosyaktar.csproj -c Debug --nologo -v q
dotnet publish Dosyaktar\Dosyaktar.csproj -c Release
```

El EXE de archivo único queda en `Dosyaktar\bin\Release\net8.0-windows\win-x64\publish\Dosyaktar.exe`.

El contraste de los temas se comprueba con el verificador del repositorio; cada paleta debe mantenerse en WCAG AA (4,5:1) o más:

```powershell
dotnet run --project tools\contrastcheck
```

## Preguntas frecuentes

**¿Dosyaktar es gratis?** Sí. Es de código abierto bajo la licencia MIT; no hay plan de pago, cuenta ni suscripción.

**¿Hace falta Internet?** No para transferir: ambos PC solo tienen que estar en la misma red Wi‑Fi o Ethernet. Internet se usa solo para la comprobación opcional de actualizaciones y para descargar las carátulas de los juegos.

**¿Qué versiones de Windows se admiten?** Windows 10 y Windows 11, de 64 bits (x64).

**¿Los dos ordenadores deben tener la misma versión?** Sí. Mantén ambos en la última versión; la página Ajustes comprueba si hay actualizaciones.

**¿Por qué Windows pide permisos de administrador?** La app se ejecuta elevada para poder añadir una regla de entrada del firewall de Windows para `Dosyaktar.exe`; la regla se vuelve a crear automáticamente si el EXE se mueve a otra ruta.

**¿Dónde se guardan los archivos recibidos?** En la carpeta configurada en Ajustes (por defecto `Downloads\Dosyaktar` en tu perfil de usuario). La ubicación del archivo recibido puede abrirse automáticamente en el Explorador (Ajustes → Abrir automáticamente la ubicación del archivo recibido).

**¿Cómo funcionan las transferencias de juegos?** Dosyaktar explora las bibliotecas de Steam, Epic, GOG, Battle.net, Ubisoft, EA y Riot, además de carpetas de juegos independientes. En el PC receptor el juego aparece en la biblioteca; puedes registrarlo en Steam/Epic o conservarlo como carpeta, sin volver a descargarlo.

**¿Funciona con un teléfono?** Sí. Abre la página Móvil, escanea el código QR e introduce el PIN. La página del teléfono se ejecuta en el navegador; los archivos de hasta 256 MB se reciben dentro de la página con progreso y cancelación, y los mayores usan el gestor de descargas del navegador.

**¿Cómo evita la comprobación de actualizaciones los límites de GitHub?** Lee primero la última versión mediante la redirección de la página `releases/latest` y el feed `releases.atom`, así que sigue funcionando cuando `api.github.com` está limitado; la API es solo un respaldo. Si todas las vías fallan, la barra de estado informa de que la comprobación falló en lugar de decir que la app está al día.

**¿Hay versión para macOS o Linux?** No. Dosyaktar es una aplicación WPF para Windows 10/11 (x64).

## Hoja de ruta

No hay un calendario de publicación fijo. Los cambios publicados se listan en la [página de Releases](https://github.com/muhammertasci11/Dosyaktar/releases). Las ideas y los informes de errores se siguen en [Issues](https://github.com/muhammertasci11/Dosyaktar/issues); abre uno para orientar la próxima versión.

## Contribuir

Los pull requests y los informes de errores son bienvenidos. Abre primero un issue para cambios grandes, mantén cada pull request centrado en un tema y explica cómo lo has probado. Compila con el SDK de .NET 8 y confirma que la compilación termina con 0 errores. Los textos nuevos de la interfaz deben añadirse en los seis idiomas en `Dosyaktar/Resources/strings.json` (EN, DE, FR, ES y JA son obligatorios; las claves que falten caen al turco). Para cambios visuales incluye una captura y ejecuta `dotnet run --project tools\contrastcheck` para confirmar que el contraste sigue en 4,5:1 o más. La lista completa está en [CONTRIBUTING.md](CONTRIBUTING.md).

## Idiomas

La interfaz y esta documentación vienen en seis idiomas. Un texto que falte cae al turco, nunca a una clave.

[English](README.md) &nbsp;·&nbsp; [Türkçe](README.tr.md) &nbsp;·&nbsp; [Deutsch](README.de.md) &nbsp;·&nbsp; [Français](README.fr.md) &nbsp;·&nbsp; **Español** &nbsp;·&nbsp; [日本語](README.ja.md)

## Autor

**[Muhammer Taşçı](https://muhammertasci11.github.io/)** — estudiante de Ingeniería Mecatrónica, desarrollador de software y automatización.

## Licencia

MIT — consulta [LICENSE](LICENSE).
