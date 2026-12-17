using System.Globalization;

namespace SlimBraveNeo;

// "system" follows the device language; "ar" and "en" are the user's own pick.
public static class AppLanguage
{
    private static string SettingPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SlimBraveNeo", "language.txt");

    public static string Setting { get; private set; } = "system";
    public static bool IsArabic { get; private set; }

    public static void Load()
    {
        try
        {
            if (File.Exists(SettingPath))
            {
                var saved = File.ReadAllText(SettingPath).Trim();
                if (saved is "system" or "ar" or "en") Setting = saved;
            }
        }
        catch
        {
            Setting = "system";
        }
        Resolve();
    }

    public static void Save(string setting)
    {
        Setting = setting;
        Resolve();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingPath)!);
            File.WriteAllText(SettingPath, setting);
        }
        catch
        {
            // The pick still applies for this run if saving fails.
        }
    }

    private static void Resolve() => IsArabic = Setting switch
    {
        "ar" => true,
        "en" => false,
        _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar"
    };

    public static string T(string arabic, string english) => IsArabic ? arabic : english;
}
