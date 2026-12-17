using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI;
using Windows.UI;

namespace SlimBraveNeo;

public sealed partial class MainWindow : Window
{
    private readonly PolicyCatalog _catalog;
    private bool _loading = true;

    public MainWindow()
    {
        AppLanguage.Load();
        InitializeComponent();
        _catalog = PolicyCatalog.Load();
        Title = "SlimBrave Neo";
        string iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "SlimBraveNeo.ico");
        AppWindow.SetIcon(iconPath);
        TitleBarIcon.Source = new BitmapImage(new Uri(iconPath));
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarGrid);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1100, 820));
        RootGrid.ActualThemeChanged += (_, _) => ApplyTitleBarColors();
        RootGrid.Loaded += (_, _) => UpdateTitleBarInsets();
        RootGrid.SizeChanged += (_, _) => UpdateTitleBarInsets();
        AppWindow.Changed += (_, _) => UpdateTitleBarInsets();
        ApplyTitleBarColors();
        UpdateTitleBarInsets();

        LanguageBox.ItemsSource = new[]
        {
            AppLanguage.T("حسب لغة الجهاز", "System default"),
            "العربية",
            "English"
        };
        LanguageBox.SelectedIndex = AppLanguage.Setting switch { "ar" => 1, "en" => 2, _ => 0 };
        PresetBox.ItemsSource = _catalog.Presets;
        DnsBox.ItemsSource = _catalog.DnsModes;
        DnsBox.SelectedIndex = 0;
        ApplyLanguage();
        ShowRows(_catalog.Policies);
        SyncFromRegistry();
        _loading = false;
        SetReadyStatus();
    }

    private void UpdateTitleBarInsets()
    {
        double scale = RootGrid.XamlRoot?.RasterizationScale ?? 1;
        if (scale <= 0) scale = 1;
        double left = AppWindow.TitleBar.LeftInset / scale;
        double right = AppWindow.TitleBar.RightInset / scale;
        TitleBarGrid.Padding = new Thickness(left + 16, 0, right + 16, 0);
    }

    private void ApplyTitleBarColors()
    {
        var titleBar = AppWindow.TitleBar;
        titleBar.BackgroundColor = Colors.Transparent;
        titleBar.InactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        bool dark = RootGrid.ActualTheme == ElementTheme.Dark;
        titleBar.ForegroundColor = dark ? Colors.White : Colors.Black;
        titleBar.ButtonForegroundColor = dark ? Colors.White : Colors.Black;
        titleBar.ButtonInactiveForegroundColor = dark ? Colors.Gray : Colors.Gray;
        titleBar.ButtonHoverBackgroundColor = dark
            ? Color.FromArgb(255, 45, 45, 45) : Color.FromArgb(255, 230, 230, 230);
        titleBar.ButtonHoverForegroundColor = dark ? Colors.White : Colors.Black;
        titleBar.ButtonPressedBackgroundColor = dark
            ? Color.FromArgb(255, 60, 60, 60) : Color.FromArgb(255, 215, 215, 215);
        titleBar.ButtonPressedForegroundColor = dark ? Colors.White : Colors.Black;
    }

    private void SetReadyStatus() => StatusText.Text = RegistryService.IsElevated()
        ? AppLanguage.T("جاهز. اختر ثم اضغط تطبيق.", "Ready. Pick what you want, then press Apply.")
        : AppLanguage.T("التطبيق يحتاج صلاحية مسؤول، وبيطلبها عند الضغط على تطبيق.",
            "Applying needs administrator rights; the app will ask when you press Apply.");

    private void ApplyLanguage()
    {
        RootGrid.FlowDirection = AppLanguage.IsArabic
            ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        SubtitleText.Text = AppLanguage.T(
            "تنظيف Brave وتشديد إعداداته بسياسات رسمية، بدون إضافات.",
            "Debloat and harden Brave with official policies, no extensions.");
        LanguageBox.Header = AppLanguage.T("اللغة", "Language");
        SearchBox.PlaceholderText = AppLanguage.T("ابحث عن سياسة…", "Search policies…");
        PresetBox.PlaceholderText = AppLanguage.T("اختر إعدادًا جاهزًا", "Choose a preset");
        DnsBox.Header = AppLanguage.T("DNS المشفر (DoH)", "Encrypted DNS (DoH)");
        DnsTemplateBox.Header = AppLanguage.T("رابط قالب DoH", "DoH template URL");
        RefreshButton.Content = AppLanguage.T("تحديث الحالة", "Refresh");
        ResetButton.Content = AppLanguage.T("إزالة الكل", "Remove all");
        ApplyButton.Content = AppLanguage.T("تطبيق", "Apply");
        foreach (var row in _catalog.Policies) row.NotifyLanguageChanged();
        foreach (var preset in _catalog.Presets) preset.NotifyLanguageChanged();
        foreach (var mode in _catalog.DnsModes) mode.NotifyLanguageChanged();
    }

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var setting = LanguageBox.SelectedIndex switch { 1 => "ar", 2 => "en", _ => "system" };
        if (setting == AppLanguage.Setting) return;
        AppLanguage.Save(setting);
        LanguageBox.ItemsSource = new[]
        {
            AppLanguage.T("حسب لغة الجهاز", "System default"),
            "العربية",
            "English"
        };
        _loading = true;
        LanguageBox.SelectedIndex = AppLanguage.Setting switch { "ar" => 1, "en" => 2, _ => 0 };
        _loading = false;
        ApplyLanguage();
        ShowRows(CurrentRows());
        SetReadyStatus();
    }

    private IEnumerable<PolicyRow> CurrentRows()
    {
        var query = SearchBox.Text.Trim();
        return query.Length == 0 ? _catalog.Policies : FilterRows(query);
    }

    private IEnumerable<PolicyRow> FilterRows(string query) => _catalog.Policies.Where(r =>
        r.LabelAr.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        r.DescriptionAr.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        r.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        r.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        r.Key.Contains(query, StringComparison.OrdinalIgnoreCase));


    private void ShowRows(IEnumerable<PolicyRow> rows)
    {
        var groups = new ObservableCollection<CategoryGroup>();
        foreach (var group in rows.GroupBy(r => (r.Category, r.CategoryAr)))
        {
            var category = new CategoryGroup { Name = group.Key.Category, NameAr = group.Key.CategoryAr };
            foreach (var row in group) category.Rows.Add(row);
            groups.Add(category);
        }
        var source = new CollectionViewSource { IsSourceGrouped = true, Source = groups, ItemsPath = new PropertyPath(nameof(CategoryGroup.Rows)) };
        PolicyList.ItemsSource = source.View;
    }

    private void SyncFromRegistry()
    {
        var live = RegistryService.ReadLive();
        foreach (var row in _catalog.Policies)
        {
            bool applied = false;
            if (live.TryGetValue(row.Key, out var current))
            {
                if (row.IsChoice)
                {
                    for (int i = 1; i < row.Choices!.Count; i++)
                    {
                        if (current is int number && row.Choices[i].Value == number)
                        {
                            row.SelectedChoice = i;
                            applied = true;
                            break;
                        }
                    }
                    if (!applied) row.SelectedChoice = 0;
                }
                else
                {
                    applied = Matches(row, current);
                    row.IsOn = applied;
                }
            }
            else
            {
                row.IsOn = false;
                if (row.IsChoice) row.SelectedChoice = 0;
            }
            row.LiveApplied = applied;
        }

        var mode = live.TryGetValue("DnsOverHttpsMode", out var m) ? m.ToString() : null;
        var template = live.TryGetValue("DnsOverHttpsTemplates", out var t) ? t.ToString() ?? "" : "";
        DnsTemplateBox.Text = template;
        var id = mode switch
        {
            null => "unmanaged",
            "secure" when template.Length > 0 => "custom",
            var other => other
        };
        DnsBox.SelectedIndex = Math.Max(0, _catalog.DnsModes.FindIndex(d => d.Id == id));
        UpdateDnsTemplateEnabled();
    }

    private static bool Matches(PolicyRow row, object current)
    {
        var desired = row.Value;
        return desired.ValueKind switch
        {
            JsonValueKind.Number => current is int n && n == desired.GetInt32(),
            JsonValueKind.String => current is string s && s == desired.GetString(),
            JsonValueKind.Array => current is string[] list &&
                list.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).SequenceEqual(
                    desired.EnumerateArray().Select(e => e.GetString() ?? "")
                        .OrderBy(x => x, StringComparer.OrdinalIgnoreCase),
                    StringComparer.OrdinalIgnoreCase),
            _ => false
        };
    }

    private string CurrentDnsMode() =>
        DnsBox.SelectedItem is DnsModeOption option ? option.Id : "unmanaged";

    private void UpdateDnsTemplateEnabled()
    {
        var mode = CurrentDnsMode();
        DnsTemplateBox.IsEnabled = mode is "custom" or "secure";
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        var query = sender.Text.Trim();
        if (query.Length == 0)
        {
            ShowRows(_catalog.Policies);
            return;
        }
        ShowRows(FilterRows(query));
    }

    private void PresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || PresetBox.SelectedItem is not Preset preset) return;
        foreach (var row in _catalog.Policies)
        {
            if (preset.Features.TryGetValue(row.Key, out var value))
                row.SetFromPresetValue(value);
            else
            {
                row.IsOn = false;
                if (row.IsChoice) row.SelectedChoice = 0;
            }
        }
        if (preset.DnsMode is not null)
        {
            DnsBox.SelectedIndex = Math.Max(0,
                _catalog.DnsModes.FindIndex(d => d.Id == preset.DnsMode));
            DnsTemplateBox.Text = preset.DnsTemplates ?? "";
            UpdateDnsTemplateEnabled();
        }
        StatusText.Text = AppLanguage.T($"انحمل إعداد «{preset.NameAr}». اضغط تطبيق عشان يتنفذ.", $"Loaded preset \"{preset.Name}\". Press Apply to use it.");
    }

    private void Row_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not ToggleSwitch { DataContext: PolicyRow row }) return;
        if (row.IsOn && row.Group is not null)
        {
            foreach (var other in _catalog.Policies.Where(
                         p => p != row && p.Group == row.Group && !p.IsChoice))
                other.IsOn = false;
        }
    }

    private void Row_ChoiceChanged(object sender, SelectionChangedEventArgs e)
    {
        // Binding already wrote SelectedChoice back to the row.
    }

    private void DnsBox_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        UpdateDnsTemplateEnabled();

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        SyncFromRegistry();
        StatusText.Text = AppLanguage.T("تحدثت الحالة من الريجستري.", "State refreshed from the registry.");
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        var mode = CurrentDnsMode();
        bool needsTemplate = mode is "custom" or "secure";
        if (needsTemplate &&
            (!Uri.TryCreate(DnsTemplateBox.Text.Trim(), UriKind.Absolute, out var uri) ||
             uri.Scheme != "https"))
        {
            await ShowMessage(AppLanguage.T("رابط قالب DoH لازم يبدأ بـ https.", "The DoH template URL must start with https."));
            return;
        }
        if (!RegistryService.IsElevated())
        {
            RelaunchElevated();
            return;
        }
        try
        {
            var result = RegistryService.Apply(_catalog, mode, DnsTemplateBox.Text);
            SyncFromRegistry();
            StatusText.Text = result.Failed.Count == 0
                ? AppLanguage.T($"انطبقت {result.Written} سياسة. أعد تشغيل Brave وشيك brave://policy.",
                    $"Applied {result.Written} policies. Restart Brave and check brave://policy.")
                : AppLanguage.T($"انطبقت {result.Written}، وفشل: {string.Join("، ", result.Failed)}.",
                    $"Applied {result.Written}; failed: {string.Join(", ", result.Failed)}.");
            if (result.SkippedLists.Count > 0)
                StatusText.Text += AppLanguage.T(
                    $" وانتركت قوائم مو من عندنا: {string.Join("، ", result.SkippedLists)}.",
                    $" Lists not written by SlimBrave were left alone: {string.Join(", ", result.SkippedLists)}.");
        }
        catch (Exception ex)
        {
            await ShowMessage(AppLanguage.T($"ما انطبق شي: {ex.Message}", $"Nothing was applied: {ex.Message}"));
        }
    }

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (!RegistryService.IsElevated())
        {
            RelaunchElevated();
            return;
        }
        var dialog = new ContentDialog
        {
            Title = AppLanguage.T("إزالة الكل؟", "Remove all?"),
            Content = AppLanguage.T("بينشال كل اللي يديره SlimBrave Neo بس، وسياسات غيره تبقى.",
                "Only what SlimBrave Neo manages will be removed; other policies stay."),
            PrimaryButtonText = AppLanguage.T("إزالة", "Remove"),
            CloseButtonText = AppLanguage.T("إلغاء", "Cancel"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = Content.XamlRoot,
            FlowDirection = AppLanguage.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        try
        {
            var skipped = RegistryService.Reset(_catalog);
            SyncFromRegistry();
            StatusText.Text = skipped.Count == 0
                ? AppLanguage.T("انشال كل شي. أعد تشغيل Brave.", "Everything removed. Restart Brave.")
                : AppLanguage.T($"انشال، وانتركت {skipped.Count} قوائم مو من عندنا.",
                    $"Removed; {skipped.Count} lists not written by SlimBrave were left alone.");
        }
        catch (Exception ex)
        {
            await ShowMessage(AppLanguage.T($"ما انشال شي: {ex.Message}", $"Nothing was removed: {ex.Message}"));
        }
    }

    private void RelaunchElevated()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is null) return;
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas" });
            Close();
        }
        catch
        {
            StatusText.Text = AppLanguage.T("ما انعطت الصلاحية، فما تغير شي.", "Administrator rights were not granted, so nothing changed.");
        }
    }

    private async Task ShowMessage(string text)
    {
        var dialog = new ContentDialog
        {
            Title = "SlimBrave Neo",
            Content = text,
            CloseButtonText = AppLanguage.T("تمام", "OK"),
            XamlRoot = Content.XamlRoot,
            FlowDirection = AppLanguage.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
        };
        await dialog.ShowAsync();
    }
}
