namespace Mic.Shell;

internal static class Output
{
    private static readonly bool NoColor = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
    private static readonly bool ColorOut = !NoColor && !Console.IsOutputRedirected;
    private static readonly bool ColorError = !NoColor && !Console.IsErrorRedirected;

    public static string Green(string text) => Paint("32", text, ColorOut);
    public static string Yellow(string text) => Paint("33", text, ColorOut);
    public static string Red(string text) => Paint("31", text, ColorOut);
    public static string Cyan(string text) => Paint("36", text, ColorOut);
    public static string Bold(string text) => Paint("1", text, ColorOut);
    public static string Dim(string text) => Paint("2", text, ColorOut);

    public static void Line(string text = "") => Console.WriteLine(text);

    public static void Field(string label, string value) => Console.WriteLine($"  {Dim(label.PadRight(9))} {value}");

    public static void Warning(string text) => Console.Error.WriteLine(Paint("33", text, ColorError));

    public static void Error(string text) => Console.Error.WriteLine($"{Paint("31", "error:", ColorError)} {text}");

    public static void Usage()
    {
        Line($"{Bold("mic")} - switch a Bluetooth headset between microphone and high quality modes");
        Line();
        Command("mic [status]", "Show the current mode and input");
        Command("mic on", "Turn the headset microphone on (call quality sound)");
        Command("mic off", "Turn it off (high quality sound)");
        Command("mic toggle", "Switch to the other mode and show a notification");
        Command("mic test [sec]", "Record after a beep, play it back, then discard it (default 5)");
    }

    private static void Command(string name, string description) =>
        Line($"  {Cyan(name.PadRight(15))} {description}");

    private static string Paint(string code, string text, bool enabled) =>
        enabled ? $"\e[{code}m{text}\e[0m" : text;
}
