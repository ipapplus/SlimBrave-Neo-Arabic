using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace SlimBraveNeo;

public sealed class PolicyChoice : INotifyPropertyChanged
{
    public string Label { get; set; } = "";
    public string LabelAr { get; set; } = "";
    public int? Value { get; set; }
    public string DisplayLabel => AppLanguage.T(LabelAr, Label);
    public void NotifyLanguageChanged() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayLabel)));
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class PolicyRow : INotifyPropertyChanged
{
    public string Name { get; set; } = "";
    public string LabelAr { get; set; } = "";
    public string DescriptionAr { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string CategoryAr { get; set; } = "";
    public string Key { get; set; } = "";
    public JsonElement Value { get; set; }
    public string Type { get; set; } = "DWord";
    public string? Group { get; set; }
    public List<PolicyChoice>? Choices { get; set; }

    public bool IsChoice => Choices is { Count: > 0 };
    public string KeyDisplay => Key;
    public string DisplayLabel => AppLanguage.T(LabelAr, Name);
    public string DisplayDescription => AppLanguage.T(DescriptionAr, Description);
    public string OnText => AppLanguage.T("مفعّل", "On");
    public string OffText => AppLanguage.T("مطفأ", "Off");

    public void NotifyLanguageChanged()
    {
        foreach (var name in new[]
                 {
                     nameof(DisplayLabel), nameof(DisplayDescription),
                     nameof(OnText), nameof(OffText), nameof(StateText), nameof(LiveText)
                 })
            OnPropertyChanged(name);
        if (Choices is not null)
            foreach (var choice in Choices) choice.NotifyLanguageChanged();
    }

    private bool _isOn;
    public bool IsOn
    {
        get => _isOn;
        set { if (_isOn != value) { _isOn = value; OnPropertyChanged(); OnPropertyChanged(nameof(StateText)); } }
    }

    private int _selectedChoice;
    public int SelectedChoice
    {
        get => _selectedChoice;
        set { if (_selectedChoice != value) { _selectedChoice = value; OnPropertyChanged(); OnPropertyChanged(nameof(StateText)); } }
    }

    private bool _liveApplied;
    public bool LiveApplied
    {
        get => _liveApplied;
        set { if (_liveApplied != value) { _liveApplied = value; OnPropertyChanged(nameof(LiveText)); } }
    }
    public string LiveText => _liveApplied
        ? AppLanguage.T("مفعّلة الآن", "Applied now")
        : AppLanguage.T("غير مفعّلة", "Not applied");
    public string StateText => IsChoice
        ? (SelectedChoice <= 0
            ? AppLanguage.T("الافتراضي", "Not managed")
            : Choices![SelectedChoice].DisplayLabel)
        : (IsOn ? AppLanguage.T("مفعّلة", "On") : AppLanguage.T("غير مفعّلة", "Off"));

    // The registry value this row wants written, or null for "not managed".
    public object? DesiredValue()
    {
        if (IsChoice)
        {
            if (SelectedChoice <= 0) return null;
            return Choices![SelectedChoice].Value;
        }
        if (!IsOn) return null;
        return Value.ValueKind switch
        {
            JsonValueKind.Number => Value.GetInt32(),
            JsonValueKind.String => Value.GetString(),
            JsonValueKind.Array => Value.EnumerateArray().Select(e => e.GetString() ?? "").ToArray(),
            JsonValueKind.True => 1,
            JsonValueKind.False => 0,
            _ => null
        };
    }

    public void SetFromPresetValue(JsonElement presetValue)
    {
        if (IsChoice)
        {
            for (int i = 1; i < Choices!.Count; i++)
            {
                if (presetValue.ValueKind == JsonValueKind.Number &&
                    Choices[i].Value == presetValue.GetInt32())
                {
                    SelectedChoice = i;
                    return;
                }
            }
            SelectedChoice = 0;
            return;
        }
        IsOn = ValuesEqual(DesiredRaw(), presetValue);
    }

    private JsonElement DesiredRaw() => Value;

    public static bool ValuesEqual(JsonElement declared, JsonElement other)
    {
        // Presets write booleans where the table writes 0/1 DWORDs.
        if (declared.ValueKind == JsonValueKind.Number &&
            other.ValueKind is JsonValueKind.True or JsonValueKind.False)
            return declared.GetInt32() == (other.GetBoolean() ? 1 : 0);
        if (declared.ValueKind == JsonValueKind.Array && other.ValueKind == JsonValueKind.Array)
        {
            var a = declared.EnumerateArray().Select(e => e.GetString()).OrderBy(s => s).ToArray();
            var b = other.EnumerateArray().Select(e => e.GetString()).OrderBy(s => s).ToArray();
            return a.SequenceEqual(b);
        }
        return declared.ToString() == other.ToString();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class Preset : INotifyPropertyChanged
{
    public string Name { get; set; } = "";
    public string NameAr { get; set; } = "";
    public string DescriptionAr { get; set; } = "";
    public string Description { get; set; } = "";
    public string DisplayName => AppLanguage.T(NameAr, Name);
    public string DisplayDescription => AppLanguage.T(DescriptionAr, Description);
    public string LoadText => AppLanguage.T("تحميل الإعداد", "Load preset");
    public void NotifyLanguageChanged()
    {
        foreach (var name in new[] { nameof(DisplayName), nameof(DisplayDescription), nameof(LoadText) })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public Dictionary<string, JsonElement> Features { get; set; } = new();
    public string? DnsMode { get; set; }
    public string? DnsTemplates { get; set; }
}

public sealed class DnsModeOption : INotifyPropertyChanged
{
    public string Id { get; set; } = "";
    public string LabelAr { get; set; } = "";
    public string Label { get; set; } = "";
    public string DisplayLabel => AppLanguage.T(LabelAr, Label);
    public void NotifyLanguageChanged() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayLabel)));
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class PolicyCatalog
{
    public List<PolicyRow> Policies { get; set; } = new();
    public List<Preset> Presets { get; set; } = new();
    public Dictionary<string, int> Retired { get; set; } = new();
    public List<DnsModeOption> DnsModes { get; set; } = new();

    public static PolicyCatalog Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "policies.json");
        var json = File.ReadAllText(path);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<PolicyCatalog>(json, options)
               ?? throw new InvalidOperationException("Policy data could not be read.");
    }
}

public sealed class CategoryGroup : INotifyPropertyChanged
{
    public string NameAr { get; set; } = "";
    public string Name { get; set; } = "";
    public string DescriptionAr { get; set; } = "";
    public string Description { get; set; } = "";
    public string DisplayName => AppLanguage.T(NameAr, Name);
    public string DisplayDescription => AppLanguage.T(DescriptionAr, Description);
    public string LoadText => AppLanguage.T("تحميل الإعداد", "Load preset");
    public void NotifyLanguageChanged()
    {
        foreach (var name in new[] { nameof(DisplayName), nameof(DisplayDescription), nameof(LoadText) })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<PolicyRow> Rows { get; } = new();
}
