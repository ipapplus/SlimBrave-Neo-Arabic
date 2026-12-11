using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Program
{
    private const string AppTitle = "SlimBrave Neo Arabic";
    private const string ScriptResource = "SlimBraveNeoArabic.SlimBrave.ps1";
    private const string LocaleResource = "SlimBraveNeoArabic.ar.json";

    [STAThread]
    private static int Main()
    {
        try
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            var installRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "SlimBraveNeo");
            var runtimeRoot = Path.Combine(installRoot, "runtime");
            Directory.CreateDirectory(runtimeRoot);

            var scriptPath = Path.Combine(runtimeRoot, "SlimBrave.ps1");
            var localeDirectory = Path.Combine(runtimeRoot, "Localization");
            var localePath = Path.Combine(localeDirectory, "ar.json");
            Directory.CreateDirectory(localeDirectory);
            ExtractResource(ScriptResource, scriptPath);
            ExtractResource(LocaleResource, localePath);

            var powershell = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                "WindowsPowerShell",
                "v1.0",
                "powershell.exe");
            if (!File.Exists(powershell))
                throw new FileNotFoundException("Windows PowerShell 5.1 was not found.", powershell);

            var start = new ProcessStartInfo
            {
                FileName = powershell,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = runtimeRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            start.ArgumentList.Add("-NoLogo");
            start.ArgumentList.Add("-NoProfile");
            start.ArgumentList.Add("-Sta");
            start.ArgumentList.Add("-ExecutionPolicy");
            start.ArgumentList.Add("Bypass");
            start.ArgumentList.Add("-File");
            start.ArgumentList.Add(scriptPath);

            using var process = Process.Start(start);
            if (process is null)
                throw new InvalidOperationException("Windows PowerShell could not be started.");

            Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
            Task<string> standardError = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            Task.WaitAll(standardOutput, standardError);

            if (process.ExitCode != 0 && !string.IsNullOrWhiteSpace(standardError.Result))
            {
                ShowError("تعذّر بدء التطبيق. أعد تشغيله، وإذا استمرت المشكلة فأعد تثبيته.");
                return process.ExitCode;
            }
            return 0;
        }
        catch (Exception)
        {
            ShowError("تعذّر بدء التطبيق. تحقّق من تثبيت التطبيق ثم أعد تشغيله.");
            return 1;
        }
    }

    private static void ExtractResource(string resourceName, string destination)
    {
        using var input = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException("An embedded application resource is missing.");
        using var memory = new MemoryStream();
        input.CopyTo(memory);
        var bytes = memory.ToArray();

        if (File.Exists(destination))
        {
            var existing = File.ReadAllBytes(destination);
            if (existing.AsSpan().SequenceEqual(bytes))
                return;
        }

        var temporary = destination + ".new";
        File.WriteAllBytes(temporary, bytes);
        File.Move(temporary, destination, true);
    }

    private static void ShowError(string message)
    {
        MessageBox.Show(
            message,
            AppTitle,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error,
            MessageBoxDefaultButton.Button1,
            MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading);
    }
}
