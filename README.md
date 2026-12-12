# AudioSwitcher für Windows

Kleines Tray-Programm, um das Standard-Audiogerät von Windows mit einem Klick oder per Hotkey zu wechseln –
für Lautsprecher, Kopfhörer und Mikrofone.

## Download

**[AudioSwitcher.exe – neueste Version](https://github.com/m8ai/audioswitcher/releases/latest/download/AudioSwitcher.exe)**
(alle Versionen unter [Releases](https://github.com/m8ai/audioswitcher/releases))

## Funktionen

- **Tray-Menü** (Links- oder Rechtsklick): alle Ausgabe- und Eingabegeräte, das aktive ist markiert; ein Klick wechselt.
- **Doppelklick** auf das Symbol: zum nächsten Ausgabegerät wechseln (abschaltbar).
- **Globale Hotkeys**
  - `Ctrl+Alt+F12` – nächstes Ausgabegerät
  - `Ctrl+Alt+F11` – nächstes Eingabegerät
  - jedes Gerät kann zusätzlich einen eigenen Hotkey bekommen
- **Geräte vom Durchschalten ausnehmen** (z. B. den Monitor-Lautsprecher, den man nie benutzt).
- **Eigene Anzeigenamen** statt „Lautsprecher (Realtek(R) Audio)“.
- Setzt das Gerät auf Wunsch auch als **Standard-Kommunikationsgerät** (Teams, Zoom, Discord …).
- **Benachrichtigung** beim Wechsel, **Tooltip** zeigt das aktuelle Aus- und Eingabegerät.
- Reagiert auf Änderungen außerhalb der App (Headset eingesteckt, Wechsel in den Windows-Einstellungen).
- **Mit Windows starten** (ohne Admin-Rechte, über den Run-Schlüssel des Benutzers).
- Oberfläche auf Deutsch oder Englisch, je nach Windows-Sprache.
- **Kommandozeile** für Skripte, Stream Deck usw.:

  ```
  AudioSwitcher.exe --list
  AudioSwitcher.exe --set "Kopfhörer"
  AudioSwitcher.exe --next
  AudioSwitcher.exe --next --input
  ```

Einstellungen liegen in `%APPDATA%\AudioSwitcher\settings.json`.

## Voraussetzungen

Windows 10 oder 11 (x64) mit der **.NET Desktop Runtime 11** (oder neuer). Fehlt sie, bietet Windows beim
Start den Download an. Prüfen lässt sie sich in PowerShell mit `dotnet --list-runtimes`: Dort muss eine Zeile
`Microsoft.WindowsDesktop.App 11.x` stehen. Die `.exe` ist eine einzelne Datei mit gut 200 KB.

## Bauen

Mit dem .NET 11 SDK (unter Windows, oder unter Linux/macOS dank `EnableWindowsTargeting`):

```
dotnet publish src/AudioSwitcher/AudioSwitcher.csproj -c Release -o dist
```

Ergebnis: `dist/AudioSwitcher.exe` (eine einzelne Datei). GitHub Actions baut dieselbe Datei bei jedem Push
auf Windows und hängt sie als Artefakt `AudioSwitcher-win-x64` an.

## Technik

C# / WinForms auf .NET 11, keine externen Pakete. Gerätelisten und Benachrichtigungen kommen aus der Core-Audio-API
(`IMMDeviceEnumerator`), das Umschalten läuft über `IPolicyConfig` – dieselbe (undokumentierte) Schnittstelle,
die auch die Windows-Soundsteuerung verwendet.

## Neue Version veröffentlichen

Auf GitHub unter **Actions → Release → Run workflow** eine Versionsnummer eingeben (z. B. `2.1.0`).
Der Workflow baut die `.exe` auf Windows, legt den Tag `v2.1.0` an und erstellt das Release mit
`AudioSwitcher.exe` und einer SHA-256-Prüfsumme. Alternativ einen Tag `v2.1.0` pushen.

