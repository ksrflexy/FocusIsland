# FocusIsland · A floating focus timer and media player for Windows

[![Windows tests](https://github.com/ksrflexy/FocusIsland/actions/workflows/windows.yml/badge.svg)](https://github.com/ksrflexy/FocusIsland/actions/workflows/windows.yml)

Start a focus session, pause your music and check your battery without leaving your current window.

**[Download 0.2.0 · Windows x64 ZIP](https://github.com/ksrflexy/FocusIsland/raw/refs/heads/main/FocusIsland-win-x64.zip)** · [SHA-256](SHA256SUMS.txt) · [Releases](https://github.com/ksrflexy/FocusIsland/releases) · [Türkçe](#türkçe)

![Expanded island with sample media and power information](island.png)

*Sample track, device, battery and audio levels rendered using the app’s drawing code. Windows integration depends on your hardware and media player.*

## Get started

1. Extract the ZIP and run FocusIsland.exe as a regular user. This unsigned preview targets Windows 10 version 2004 or later and Windows 11 x64 with .NET Framework 4.8. Keep Windows protections enabled.
2. Choose 5, 15, 25 or 50 minutes and press Start. A new preset resets the timer. Click Show island and minimize the dashboard.
3. Drag the island to move it. Click to expand or collapse. Right-click to restore the dashboard. The ring toggles the timer. Music buttons send system media keys to the active player.
4. Choose one of four accent colors. Settings control always-on-top, transitions, alerts, connected Bluetooth names and automatic update checks. Language and preferences persist locally.

| Dashboard shortcut | Action |
| --- | --- |
| Space | Start or pause |
| I | Show or hide island |
| S / Esc | Toggle or leave settings |

![FocusIsland dashboard with sample data](preview.png)

## Integrations and privacy

- Song title, artist and cover are read from the Windows media session when supported by the player. The landscape is a fallback cover. The live bars show recent output peaks from the default audio device. The microphone is never opened.
- Bluetooth display is opt-in. It lists up to two connected Bluetooth Classic device names when available. The percentage is the computer battery. AC is shown when there is no reading.
- Alerts cover timer completion, track changes and device status. The app does not read messages from other applications.
- Automatic update checks are off by default. If enabled, the app checks public GitHub releases on launch and offers to open the releases page. Installation is manual. Preferences live in %LOCALAPPDATA%\FocusIsland. No telemetry.
- This preview has automated logic and rendering tests. Real playback, device detection and display scaling can vary. [Report an issue](https://github.com/ksrflexy/FocusIsland/issues) with your Windows version and player name. Omit personal data.

## Türkçe

ZIP’i ayıkla ve FocusIsland.exe dosyasını normal kullanıcı olarak aç. Windows 10 2004 veya üzeri ya da Windows 11 x64 ve .NET Framework 4.8 gerekir. Bu ön sürüm imzasızdır. Güvenlik ayarlarını açık tut.

Süre seçip Başlat’a bas. Adayı göster düğmesiyle paneli aç. Sürükleyerek taşı, tıklayarak genişlet ve sağ tıklayarak ana pencereye dön. Türkçe ve İngilizce arasında anında geçiş yapabilirsin.

Medya adı ve kapak desteği oynatıcıya bağlıdır. Ses çubukları bilgisayarın çıkış seviyesini, yüzde ise bilgisayarın pilini gösterir. Bluetooth ve güncelleme kontrolünü Ayarlar’dan açabilirsin. Yeni sürümü kendin kurarsın.

## Build

Open FocusIsland.csproj with Visual Studio 2022 and the .NET desktop workload, or use the .NET SDK with the .NET Framework 4.8 targeting pack. The project references Microsoft.Windows.SDK.Contracts for Windows media and Bluetooth APIs.

```powershell
dotnet build FocusIsland.csproj -c Release
$p = Start-Process .\bin\Release\net48\FocusIsland.exe -ArgumentList '--test' -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "FocusIsland checks failed" }
```

[Changes](CHANGELOG.md) · [Batuhan Keser](https://github.com/ksrflexy)
