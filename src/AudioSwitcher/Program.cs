using System.Runtime.InteropServices;
using AudioSwitcher.CoreAudio;

namespace AudioSwitcher;

internal static class Program
{
    private const string Usage =
        "AudioSwitcher – switch the Windows default audio device.\n" +
        "\n" +
        "  AudioSwitcher.exe                    start in the tray\n" +
        "  AudioSwitcher.exe --list             list output and input devices\n" +
        "  AudioSwitcher.exe --set \"<name>\"     make a device the default (name part or device id)\n" +
        "  AudioSwitcher.exe --next [--input]   switch to the next output (or input) device\n" +
        "";

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length > 0)
            return RunCommandLine(args);

        using var mutex = new Mutex(true, @"Local\AudioSwitcher-6f2b9a4e", out var isFirst);
        if (!isFirst)
            return 0;

        ApplicationConfiguration.Initialize();
        // An unexpected error should not end the tray app with the raw .NET crash dialog.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ReportError(e.Exception);
        using var audio = new AudioDeviceService();
        Application.Run(new TrayApp(audio));
        return 0;
    }

    private static int RunCommandLine(string[] args)
    {
        AttachConsole(-1);
        Console.WriteLine();
        try
        {
            using var audio = new AudioDeviceService();
            var settings = Settings.Load();
            var kind = args.Contains("--input", StringComparer.OrdinalIgnoreCase) ? DeviceKind.Input : DeviceKind.Output;

            switch (args[0].ToLowerInvariant())
            {
                case "--list" or "-l":
                    foreach (var k in new[] { DeviceKind.Output, DeviceKind.Input })
                    {
                        Console.WriteLine(k == DeviceKind.Output ? "Output:" : "Input:");
                        foreach (var d in audio.GetDevices(k))
                            Console.WriteLine($"  {(d.IsDefault ? "*" : " ")} {d.Name}\n      {d.Id}");
                    }
                    return 0;

                case "--set" or "-s" when args.Length >= 2:
                    var query = args[1];
                    var all = audio.GetDevices(DeviceKind.Output).Concat(audio.GetDevices(DeviceKind.Input)).ToList();
                    var match = all.FirstOrDefault(d => d.Id.Equals(query, StringComparison.OrdinalIgnoreCase))
                                ?? all.FirstOrDefault(d => d.Name.Equals(query, StringComparison.CurrentCultureIgnoreCase))
                                ?? all.FirstOrDefault(d => d.Name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0)
                                ?? all.FirstOrDefault(d => settings.DisplayName(d).IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0);
                    if (match is null)
                    {
                        Console.Error.WriteLine($"No device matches \"{query}\".");
                        return 2;
                    }
                    audio.SetDefault(match.Id, settings.AlsoSetCommunicationsDevice);
                    Console.WriteLine($"Default {match.Kind.ToString().ToLowerInvariant()}: {match.Name}");
                    return 0;

                case "--next" or "-n":
                    var next = DeviceCycle.Next(audio.GetDevices(kind), settings.ExcludedFromCycle);
                    if (next is null)
                        return 0;
                    audio.SetDefault(next.Id, settings.AlsoSetCommunicationsDevice);
                    Console.WriteLine($"Default {kind.ToString().ToLowerInvariant()}: {next.Name}");
                    return 0;

                default:
                    Console.WriteLine(Usage);
                    return args[0] is "--help" or "-h" or "/?" ? 0 : 1;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 3;
        }
    }

    private static void ReportError(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            File.AppendAllText(Path.Combine(Settings.Folder, "error.log"), $"{DateTime.Now:u}  {ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // Logging is best effort.
        }
        MessageBox.Show($"{Strings.UnexpectedError}\n\n{ex.Message}", "AudioSwitcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);
}
