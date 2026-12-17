using System.Security.Principal;
using Microsoft.Win32;

namespace SlimBraveNeo;

// Same rules as SlimBrave.ps1: machine policy under
// HKLM\SOFTWARE\Policies\BraveSoftware\Brave, user-scope twins removed,
// list policies as numbered REG_SZ values in a subkey, and a list that is
// not exactly SlimBrave's own is left alone.
public static class RegistryService
{
    private const string PolicyPath = @"SOFTWARE\Policies\BraveSoftware\Brave";

    public static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static Dictionary<string, object> ReadLive()
    {
        var live = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        using var key = Registry.LocalMachine.OpenSubKey(PolicyPath);
        if (key is null) return live;
        foreach (var name in key.GetValueNames())
        {
            var value = key.GetValue(name);
            if (value is not null) live[name] = value;
        }
        foreach (var subName in key.GetSubKeyNames())
        {
            using var sub = key.OpenSubKey(subName);
            if (sub is null) continue;
            var values = sub.GetValueNames()
                .Where(n => int.TryParse(n, out _))
                .OrderBy(n => int.Parse(n))
                .Select(n => sub.GetValue(n)?.ToString() ?? "")
                .ToArray();
            if (values.Length > 0) live[subName] = values;
        }
        return live;
    }

    public sealed record ApplyResult(int Written, List<string> Failed, List<string> SkippedLists);

    public static ApplyResult Apply(PolicyCatalog catalog, string dnsMode, string dnsTemplate)
    {
        var selected = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in catalog.Policies)
        {
            var value = row.DesiredValue();
            if (value is not null) selected[row.Key] = value;
        }
        var declaredLists = DeclaredLists(catalog);
        var failed = new List<string>();
        var skipped = new List<string>();
        int written = 0;

        using var machine = Registry.LocalMachine.CreateSubKey(PolicyPath, writable: true);
        foreach (var keyName in catalog.Policies.Select(p => p.Key).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (selected.TryGetValue(keyName, out var value))
                {
                    WriteValue(machine, keyName, value);
                    RemoveUserTwin(keyName, declaredLists);
                    written++;
                }
                else
                {
                    if (!RemoveOwned(machine, keyName, declaredLists) && declaredLists.ContainsKey(keyName))
                        skipped.Add(keyName);
                    RemoveUserTwin(keyName, declaredLists);
                }
            }
            catch
            {
                failed.Add(keyName);
            }
        }

        RemoveRetired(catalog, machine);
        try
        {
            WriteDns(machine, dnsMode, dnsTemplate);
            if (dnsMode != "unmanaged") written++;
        }
        catch
        {
            failed.Add("DnsOverHttpsMode");
        }
        return new ApplyResult(written, failed, skipped);
    }

    public static List<string> Reset(PolicyCatalog catalog)
    {
        var declaredLists = DeclaredLists(catalog);
        var skipped = new List<string>();
        using var machine = Registry.LocalMachine.OpenSubKey(PolicyPath, writable: true);
        if (machine is not null)
        {
            foreach (var keyName in catalog.Policies.Select(p => p.Key).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!RemoveOwned(machine, keyName, declaredLists) && declaredLists.ContainsKey(keyName))
                    skipped.Add(keyName);
            }
            machine.DeleteValue("DnsOverHttpsMode", throwOnMissingValue: false);
            machine.DeleteValue("DnsOverHttpsTemplates", throwOnMissingValue: false);
            RemoveRetired(catalog, machine);
        }
        using var user = Registry.CurrentUser.OpenSubKey(PolicyPath, writable: true);
        if (user is not null)
        {
            foreach (var keyName in catalog.Policies.Select(p => p.Key).Distinct(StringComparer.OrdinalIgnoreCase))
                RemoveOwned(user, keyName, declaredLists);
            user.DeleteValue("DnsOverHttpsMode", throwOnMissingValue: false);
            user.DeleteValue("DnsOverHttpsTemplates", throwOnMissingValue: false);
        }
        return skipped;
    }

    private static Dictionary<string, string[]> DeclaredLists(PolicyCatalog catalog)
    {
        var map = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in catalog.Policies)
        {
            if (row.DesiredValue() is string[] list) map[row.Key] = list;
            else if (row.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                map[row.Key] = row.Value.EnumerateArray().Select(e => e.GetString() ?? "").ToArray();
        }
        return map;
    }

    private static void WriteValue(RegistryKey machine, string name, object value)
    {
        switch (value)
        {
            case string[] list:
                machine.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
                machine.DeleteValue(name, throwOnMissingValue: false);
                using (var sub = machine.CreateSubKey(name, writable: true))
                {
                    for (int i = 0; i < list.Length; i++)
                        sub.SetValue((i + 1).ToString(), list[i], RegistryValueKind.String);
                }
                break;
            case string text:
                machine.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
                machine.SetValue(name, text, RegistryValueKind.String);
                break;
            case int number:
                machine.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
                machine.SetValue(name, number, RegistryValueKind.DWord);
                break;
        }
    }

    private static bool RemoveOwned(RegistryKey scope, string name, Dictionary<string, string[]> declaredLists)
    {
        if (declaredLists.TryGetValue(name, out var declared))
        {
            using var sub = scope.OpenSubKey(name);
            if (sub is not null)
            {
                var current = sub.GetValueNames()
                    .Where(n => int.TryParse(n, out _))
                    .OrderBy(n => int.Parse(n))
                    .Select(n => sub.GetValue(n)?.ToString() ?? "")
                    .ToArray();
                bool ours = current.Length == declared.Length &&
                            current.OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                                .SequenceEqual(declared.OrderBy(s => s, StringComparer.OrdinalIgnoreCase),
                                    StringComparer.OrdinalIgnoreCase);
                if (!ours) return false;
            }
        }
        scope.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
        scope.DeleteValue(name, throwOnMissingValue: false);
        return true;
    }

    private static void RemoveUserTwin(string name, Dictionary<string, string[]> declaredLists)
    {
        using var user = Registry.CurrentUser.OpenSubKey(PolicyPath, writable: true);
        if (user is not null) RemoveOwned(user, name, declaredLists);
    }

    private static void RemoveRetired(PolicyCatalog catalog, RegistryKey machine)
    {
        foreach (var (name, writtenValue) in catalog.Retired)
        {
            if (machine.GetValue(name) is int current && current == writtenValue)
                machine.DeleteValue(name, throwOnMissingValue: false);
            using var user = Registry.CurrentUser.OpenSubKey(PolicyPath, writable: true);
            if (user?.GetValue(name) is int userValue && userValue == writtenValue)
                user.DeleteValue(name, throwOnMissingValue: false);
        }
    }

    private static void WriteDns(RegistryKey machine, string mode, string template)
    {
        machine.DeleteValue("DnsOverHttpsMode", throwOnMissingValue: false);
        machine.DeleteValue("DnsOverHttpsTemplates", throwOnMissingValue: false);
        using (var user = Registry.CurrentUser.OpenSubKey(PolicyPath, writable: true))
        {
            user?.DeleteValue("DnsOverHttpsMode", throwOnMissingValue: false);
            user?.DeleteValue("DnsOverHttpsTemplates", throwOnMissingValue: false);
        }
        if (mode == "unmanaged") return;
        var writeMode = mode == "custom" ? "secure" : mode;
        machine.SetValue("DnsOverHttpsMode", writeMode, RegistryValueKind.String);
        if ((mode == "custom" || mode == "secure") && !string.IsNullOrWhiteSpace(template))
            machine.SetValue("DnsOverHttpsTemplates", template.Trim(), RegistryValueKind.String);
    }
}
