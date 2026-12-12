using System.Globalization;

namespace AudioSwitcher;

/// <summary>UI text in German or English, following the Windows display language.</summary>
internal static class Strings
{
    private static readonly bool De = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";

    private static string T(string en, string de) => De ? de : en;

    public static string Output => T("Output", "Ausgabe");
    public static string Input => T("Input", "Eingabe");
    public static string NoDevices => T("(no devices)", "(keine Geräte)");
    public static string Settings => T("Settings…", "Einstellungen…");
    public static string SoundSettings => T("Windows sound settings", "Windows-Soundeinstellungen");
    public static string StartWithWindows => T("Start with Windows", "Mit Windows starten");
    public static string Exit => T("Exit", "Beenden");
    public static string SwitchedTo => T("Switched to", "Gewechselt zu");
    public static string SwitchFailed => T("Could not switch device", "Gerät konnte nicht gewechselt werden");
    public static string DeviceMissing => T("The device for this hotkey is not connected.", "Das Gerät für diesen Hotkey ist nicht angeschlossen.");
    public static string HotkeysInUse => T("These hotkeys are used by another program:", "Diese Hotkeys werden von einem anderen Programm benutzt:");

    public static string SettingsTitle => T("AudioSwitcher settings", "AudioSwitcher – Einstellungen");
    public static string GlobalHotkeys => T("Hotkeys", "Hotkeys");
    public static string CycleOutput => T("Next output device:", "Nächstes Ausgabegerät:");
    public static string CycleInput => T("Next input device:", "Nächstes Eingabegerät:");
    public static string Devices => T("Devices", "Geräte");
    public static string ColType => T("Type", "Typ");
    public static string ColName => T("Name", "Name");
    public static string ColInCycle => T("In cycle", "Im Wechsel");
    public static string ColHotkey => T("Hotkey", "Hotkey");
    public static string ColCustomName => T("Display name", "Anzeigename");
    public static string DeviceHint => T(
        "Select a device to give it its own hotkey. Untick \"In cycle\" to skip it when cycling.",
        "Gerät auswählen, um ihm einen eigenen Hotkey zu geben. „Im Wechsel“ abwählen, um es beim Durchschalten zu überspringen.");
    public static string HotkeyForSelected => T("Hotkey for selected device:", "Hotkey für ausgewähltes Gerät:");
    public static string Options => T("Options", "Optionen");
    public static string AlsoComms => T("Also make it the default communications device (Teams, Zoom, Discord …)",
        "Auch als Standard-Kommunikationsgerät setzen (Teams, Zoom, Discord …)");
    public static string ShowNotifications => T("Show a notification when the device changes", "Benachrichtigung beim Gerätewechsel anzeigen");
    public static string DoubleClick => T("Double-click the tray icon to switch to the next output device",
        "Doppelklick auf das Tray-Symbol wechselt zum nächsten Ausgabegerät");
    public static string Ok => T("OK", "OK");
    public static string Cancel => T("Cancel", "Abbrechen");
    public static string Clear => T("Clear", "Löschen");
    public static string PressKeys => T("Press keys…", "Tasten drücken…");
    public static string None => T("(none)", "(keiner)");
    public static string DuplicateHotkey => T("This hotkey is used more than once:", "Dieser Hotkey ist mehrfach vergeben:");
    public static string SaveFailed => T("The settings could not be saved.", "Die Einstellungen konnten nicht gespeichert werden.");
    public static string UnexpectedError => T("Something went wrong. Details are in %APPDATA%\\AudioSwitcher\\error.log.",
        "Etwas ist schiefgelaufen. Details stehen in %APPDATA%\\AudioSwitcher\\error.log.");
    public static string InvalidHotkey => T("A hotkey needs Ctrl, Alt, Shift or Win.", "Ein Hotkey braucht Strg, Alt, Umschalt oder Win.");
}
