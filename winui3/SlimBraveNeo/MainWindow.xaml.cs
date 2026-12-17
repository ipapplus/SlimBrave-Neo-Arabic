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
    private string _navTag = "all";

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
        PresetList.ItemsSource = _catalog.Presets;
        DnsBox.ItemsSource = _catalog.DnsModes;
        DnsBox.SelectedIndex = 0;
        ApplyLanguage();
        UpdatePage();
        SyncFromRegistry();
        _loading = false;
        SetReadyStatus();
        RestorePendingState();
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
        : AppLanguage.T("يتطلب التفعيل صلاحية مسؤول، وسيطلبها التطبيق عند الضغط على تطبيق.",
            "Applying needs administrator rights; the app will ask when you press Apply.");

    private void ApplyLanguage()
    {
        RootGrid.FlowDirection = AppLanguage.IsArabic
            ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        SubtitleText.Text = AppLanguage.T(
            "تنظيف Brave وتشديد إعداداته بسياسات رسمية، من دون إضافات.",
            "Debloat and harden Brave with official policies, no extensions.");
        LanguageBox.Header = AppLanguage.T("اللغة", "Language");
        SearchBox.PlaceholderText = AppLanguage.T("ابحث عن سياسة…", "Search policies…");
        PresetBox.PlaceholderText = AppLanguage.T("اختر إعدادًا جاهزًا", "Choose a preset");
        DnsBox.Header = AppLanguage.T("DNS المُشفّر (DoH)", "Encrypted DNS (DoH)");
        DnsTemplateBox.Header = AppLanguage.T("رابط قالب DoH", "DoH template URL");
        PaneSubtitleText.Text = AppLanguage.T("مدير السياسات", "Policy manager");
        DnsIntroText.Text = AppLanguage.T(
            "اختر وضع DNS المشفر (DoH). يبقى الافتراضي على إعداد Brave الحالي، ويتطلب الوضع الآمن أو المخصص رابط قالب يبدأ بـ https.",
            "Choose the encrypted DNS (DoH) mode. The default keeps Brave's current setting; secure and custom modes need a template URL starting with https.");
        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        AboutVersionText.Text = AppLanguage.T(
            $"الإصدار {version?.Major}.{version?.Minor}.{version?.Build}",
            $"Version {version?.Major}.{version?.Minor}.{version?.Build}");
        AboutIntroText.Text = AppLanguage.T(
            "تنظيف Brave وتشديد إعداداته بسياسات رسمية، من دون إضافات.",
            "Debloat and harden Brave with official policies, no extensions.");
        AboutArabicTitle.Text = AppLanguage.T("النسخة العربية والواجهة", "Arabic version and interface");
        AboutArabicName.Text = AppLanguage.T(
            "أحمد الغربي القحطاني (Ahmed Al-Gharbi Al-Qahtani)",
            "Ahmed Al-Gharbi Al-Qahtani (أحمد الغربي القحطاني)");
        AboutUpstreamTitle.Text = AppLanguage.T("المشروع الأصلي", "Original project");
        AboutLicenseTitle.Text = AppLanguage.T("الترخيص", "License");
        AboutLicenseText.Text = AppLanguage.T(
            "GNU General Public License v3.0 (GPL-3.0)، كما في ملف LICENSE في المستودع.",
            "GNU General Public License v3.0 (GPL-3.0), as in the LICENSE file in the repository.");
        BuildNavItems();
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
        // Reassigning ItemsSource resets SelectedIndex to -1 and raises
        // SelectionChanged again; without the guard that re-entrant call
        // reads -1 as "system" and overwrites the user's pick.
        _loading = true;
        try
        {
            LanguageBox.ItemsSource = new[]
            {
                AppLanguage.T("حسب لغة الجهاز", "System default"),
                "العربية",
                "English"
            };
            LanguageBox.SelectedIndex = AppLanguage.Setting switch { "ar" => 1, "en" => 2, _ => 0 };
        }
        finally { _loading = false; }
        ApplyLanguage();
        UpdatePage();
        SetReadyStatus();
    }

    private IEnumerable<PolicyRow> CurrentRows()
    {
        var query = SearchBox.Text.Trim();
        if (query.Length > 0) return FilterRows(query);
        if (_navTag.StartsWith("category:"))
        {
            var category = _navTag["category:".Length..];
            return _catalog.Policies.Where(r => r.Category == category);
        }
        return _catalog.Policies;
    }

    private void BuildNavItems()
    {
        NavView.MenuItems.Clear();
        void Add(string tag, string arabic, string english, Symbol icon) =>
            NavView.MenuItems.Add(new NavigationViewItem
            {
                Tag = tag,
                Content = AppLanguage.T(arabic, english),
                Icon = new SymbolIcon(icon)
            });
        Add("presets", "إعدادات جاهزة", "Quick Presets", Symbol.Favorite);
        Add("all", "كل الخيارات", "All Options", Symbol.List);
        foreach (var category in _catalog.Policies
                     .Select(r => (r.Category, r.CategoryAr)).Distinct())
            Add("category:" + category.Category, category.CategoryAr, category.Category,
                category.Category switch
                {
                    "Telemetry & Reporting" => Symbol.Memo,
                    "Privacy & Security" => Symbol.Admin,
                    "Site Permissions" => Symbol.Globe,
                    "Access Controls" => Symbol.Permissions,
                    "Shields & Content Protection" => Symbol.ProtectedDocument,
                    "Brave Features" => Symbol.AllApps,
                    "Performance & Bloat" => Symbol.FourBars,
                    _ => Symbol.List
                });
        Add("dns", "DNS المشفر", "DNS Over HTTPS", Symbol.World);
        Add("about", "حول", "About", Symbol.Help);
        NavView.SelectedItem = NavView.MenuItems
            .OfType<NavigationViewItem>()
            .FirstOrDefault(i => (string)i.Tag == _navTag);
    }

    private void SelectNav(string tag)
    {
        _navTag = tag;
        NavView.SelectedItem = NavView.MenuItems
            .OfType<NavigationViewItem>()
            .FirstOrDefault(i => (string)i.Tag == tag);
        UpdatePage();
    }

    private void NavView_SelectionChanged(NavigationView sender,
        NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem { Tag: string tag })
        {
            _navTag = tag;
            UpdatePage();
        }
    }

    private void UpdatePage()
    {
        bool searching = SearchBox.Text.Trim().Length > 0;
        PolicyList.Visibility = searching || _navTag is "all" ||
            _navTag.StartsWith("category:") ? Visibility.Visible : Visibility.Collapsed;
        PresetList.Visibility = !searching && _navTag == "presets"
            ? Visibility.Visible : Visibility.Collapsed;
        DnsPanel.Visibility = !searching && _navTag == "dns"
            ? Visibility.Visible : Visibility.Collapsed;
        AboutPanel.Visibility = !searching && _navTag == "about"
            ? Visibility.Visible : Visibility.Collapsed;
        PageTitleText.Text = searching
            ? AppLanguage.T("نتائج البحث", "Search results")
            : _navTag switch
            {
                "presets" => AppLanguage.T("إعدادات جاهزة", "Quick Presets"),
                "dns" => AppLanguage.T("DNS المشفر", "DNS Over HTTPS"),
                "about" => AppLanguage.T("حول", "About"),
                _ when _navTag.StartsWith("category:") =>
                    _catalog.Policies.FirstOrDefault(
                        r => r.Category == _navTag["category:".Length..]) is { } row
                        ? AppLanguage.T(row.CategoryAr, row.Category)
                        : AppLanguage.T("كل الخيارات", "All Options"),
                _ => AppLanguage.T("كل الخيارات", "All Options")
            };
        if (PolicyList.Visibility == Visibility.Visible)
            ShowRows(CurrentRows());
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

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) =>
        // Search spans every category, whatever page is selected;
        // clearing it returns to the selected page.
        UpdatePage();

    private void PresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || PresetBox.SelectedItem is not Preset preset) return;
        LoadPreset(preset);
    }

    private void PresetCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Preset preset }) return;
        _loading = true;
        try { PresetBox.SelectedItem = preset; }
        finally { _loading = false; }
        LoadPreset(preset);
        SelectNav("all");
    }

    private void LoadPreset(Preset preset)
    {
        // Guard while rows change so ToggleSwitch.Toggled side-effects
        // (mutual-exclusion groups) cannot undo preset values mid-load.
        _loading = true;
        try
        {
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
        }
        finally { _loading = false; }
        // Rebuild the grouped list so every toggle/choice shows its new
        // state immediately, even for rows currently scrolled off-screen.
        UpdatePage();
        int enabled = _catalog.Policies.Count(r => r.DesiredValue() is not null);
        StatusText.Text = AppLanguage.T(
            $"تم تحميل إعداد «{preset.NameAr}»: {enabled} سياسة مفعّلة. اضغط تطبيق لتفعيلها.",
            $"Loaded preset \"{preset.Name}\": {enabled} policies on. Press Apply to use it.");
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
        StatusText.Text = AppLanguage.T("تم تحديث الحالة من سجل النظام.", "State refreshed from the registry.");
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        var mode = CurrentDnsMode();
        bool needsTemplate = mode is "custom" or "secure";
        if (needsTemplate &&
            (!Uri.TryCreate(DnsTemplateBox.Text.Trim(), UriKind.Absolute, out var uri) ||
             uri.Scheme != "https"))
        {
            await ShowMessage(AppLanguage.T("يجب أن يبدأ رابط قالب DoH بـ https.", "The DoH template URL must start with https."));
            return;
        }
        if (!RegistryService.IsElevated())
        {
            RelaunchElevated("apply");
            return;
        }
        try
        {
            var result = RegistryService.Apply(_catalog, mode, DnsTemplateBox.Text);
            SyncFromRegistry();
            StatusText.Text = result.Failed.Count == 0
                ? AppLanguage.T($"تم تفعيل {result.Written} سياسة. أعد تشغيل Brave وتحقق منها في brave://policy.",
                    $"Applied {result.Written} policies. Restart Brave and check brave://policy.")
                : AppLanguage.T($"تم تفعيل {result.Written} سياسة، وتعذّر تفعيل: {string.Join("، ", result.Failed)}.",
                    $"Applied {result.Written}; failed: {string.Join(", ", result.Failed)}.");
            if (result.SkippedLists.Count > 0)
                StatusText.Text += AppLanguage.T(
                    $" ولم تُعدَّل قوائم لم يكتبها SlimBrave Neo: {string.Join("، ", result.SkippedLists)}.",
                    $" Lists not written by SlimBrave were left alone: {string.Join(", ", result.SkippedLists)}.");
        }
        catch (Exception ex)
        {
            await ShowMessage(AppLanguage.T($"لم يتم تفعيل أي سياسة: {ex.Message}", $"Nothing was applied: {ex.Message}"));
        }
    }

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (!RegistryService.IsElevated())
        {
            RelaunchElevated("reset");
            return;
        }
        var dialog = new ContentDialog
        {
            Title = AppLanguage.T("إزالة الكل؟", "Remove all?"),
            Content = AppLanguage.T("ستُزال السياسات التي فعّلها SlimBrave Neo فقط، وتبقى السياسات الأخرى كما هي.",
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
                ? AppLanguage.T("تمت إزالة جميع السياسات. أعد تشغيل Brave.", "Everything removed. Restart Brave.")
                : AppLanguage.T($"تمت الإزالة، ولم تُعدَّل {skipped.Count} قوائم لم يكتبها SlimBrave Neo.",
                    $"Removed; {skipped.Count} lists not written by SlimBrave were left alone.");
        }
        catch (Exception ex)
        {
            await ShowMessage(AppLanguage.T($"لم تتم إزالة أي سياسة: {ex.Message}", $"Nothing was removed: {ex.Message}"));
        }
    }

    // Elevation relaunches the process, so the full selection (preset,
    // every row, DNS) is saved first and restored by the elevated copy,
    // which then runs the pending action and shows the result in-window.
    private sealed class PendingState
    {
        public string Action { get; set; } = "";
        public int PresetIndex { get; set; } = -1;
        public string DnsMode { get; set; } = "unmanaged";
        public string DnsTemplate { get; set; } = "";
        public Dictionary<string, int> Rows { get; set; } = new();
    }

    private static string PendingStatePath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SlimBraveNeo", "pending-state.json");

    private void RelaunchElevated(string action)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (exe is null) return;
            var state = new PendingState
            {
                Action = action,
                PresetIndex = PresetBox.SelectedIndex,
                DnsMode = CurrentDnsMode(),
                DnsTemplate = DnsTemplateBox.Text,
                // A few keys have two mutually exclusive rows with
                // different values, so state is keyed per row, not per key.
                Rows = _catalog.Policies.ToDictionary(
                    r => r.Key + "|" + r.Name,
                    r => r.IsChoice ? r.SelectedChoice : (r.IsOn ? 1 : 0))
            };
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(PendingStatePath)!);
            System.IO.File.WriteAllText(PendingStatePath, JsonSerializer.Serialize(state));
            StatusText.Text = AppLanguage.T(
                "سيطلب التطبيق صلاحية مسؤول مرة واحدة، وستبقى اختياراتك محفوظة ويستمر التنفيذ.",
                "Administrator rights will be asked once; your selections are kept and the action continues.");
            Process.Start(new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                Verb = "runas",
                Arguments = "--restore-pending"
            });
            Close();
        }
        catch
        {
            try { System.IO.File.Delete(PendingStatePath); } catch { }
            StatusText.Text = AppLanguage.T("لم تُمنح صلاحية المسؤول، فلم يتغير أي شيء.", "Administrator rights were not granted, so nothing changed.");
        }
    }

    private void RestorePendingState()
    {
        if (!Environment.GetCommandLineArgs().Contains("--restore-pending")) return;
        PendingState? state = null;
        try
        {
            if (System.IO.File.Exists(PendingStatePath))
                state = JsonSerializer.Deserialize<PendingState>(
                    System.IO.File.ReadAllText(PendingStatePath));
        }
        catch { }
        try { System.IO.File.Delete(PendingStatePath); } catch { }
        if (state is null) return;

        _loading = true;
        try
        {
            foreach (var row in _catalog.Policies)
            {
                if (!state.Rows.TryGetValue(row.Key + "|" + row.Name, out var value)) continue;
                if (row.IsChoice) row.SelectedChoice = value;
                else row.IsOn = value != 0;
            }
            if (state.PresetIndex >= 0 && state.PresetIndex < _catalog.Presets.Count)
                PresetBox.SelectedIndex = state.PresetIndex;
            DnsBox.SelectedIndex = Math.Max(0,
                _catalog.DnsModes.FindIndex(d => d.Id == state.DnsMode));
            DnsTemplateBox.Text = state.DnsTemplate;
            UpdateDnsTemplateEnabled();
        }
        finally { _loading = false; }
        UpdatePage();

        // Run the action the user already asked for, in this window.
        DispatcherQueue.TryEnqueue(async () =>
        {
            if (state.Action == "apply") Apply_Click(this, new RoutedEventArgs());
            else if (state.Action == "reset") Reset_Click(this, new RoutedEventArgs());
        });
    }

    private async Task ShowMessage(string text)
    {
        var dialog = new ContentDialog
        {
            Title = "SlimBrave Neo",
            Content = text,
            CloseButtonText = AppLanguage.T("حسنًا", "OK"),
            XamlRoot = Content.XamlRoot,
            FlowDirection = AppLanguage.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
        };
        await dialog.ShowAsync();
    }
}
