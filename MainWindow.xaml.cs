using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using System.Windows.Media;
using PowerSettingsExplorer.Models;
using PowerSettingsExplorer.Native;
using PowerSettingsExplorer.Services;
using System.Runtime.InteropServices;

namespace PowerSettingsExplorer
{
    public partial class MainWindow : Window
    {
        // 字段
        private Guid _activeSchemeGuid;
        private PowerSetting? _currentSetting;
        private string _currentSubGroupName = "";
        private int _detailLoadVersion;
        private bool _suppressSchemeChange;
        private bool _isDarkTheme;

        private List<SettingRow> _allRows = new();
        private HashSet<string> _favorites = new();
        private bool _showHidden;
        private uint _currentRangeStep;

        private AppConfig _config = new();
        private bool _configLoaded;
        private bool _suppressSearchSave;

        private bool _isAdminCached;

        // 程序化填充控件时置位，屏蔽误判为“用户修改”
        private bool _suppressValueChange;

        // 全局待修改集合
        private readonly Dictionary<Guid, (uint Ac, uint Dc)> _pendingChanges = new();

        // 主题色定义
        private static readonly Dictionary<string, Color> LightColors = new()
        {
            ["WindowBg"] = Color.FromRgb(0xF1, 0xF5, 0xF9),
            ["PanelBg"] = Color.FromRgb(0xFF, 0xFF, 0xFF),
            ["SubPanelBg"] = Color.FromRgb(0xF8, 0xFA, 0xFC),
            ["BorderColor"] = Color.FromRgb(0xE2, 0xE8, 0xF0),
            ["CardBorder"] = Color.FromRgb(0xE2, 0xE8, 0xF0),
            ["TextPrimary"] = Color.FromRgb(0x1E, 0x1B, 0x4B),
            ["TextSecondary"] = Color.FromRgb(0x64, 0x74, 0x8B),
            ["TextMuted"] = Color.FromRgb(0x94, 0xA3, 0xB8),
            ["TextBody"] = Color.FromRgb(0x33, 0x41, 0x55),
            ["TextLabel"] = Color.FromRgb(0x47, 0x55, 0x69),
            ["HeaderBg"] = Color.FromRgb(0x31, 0x2E, 0x81),
            ["HeaderText"] = Color.FromRgb(0xFF, 0xFF, 0xFF),
            ["HeaderAccent"] = Color.FromRgb(0xA5, 0xB4, 0xFC),
            ["Accent"] = Color.FromRgb(0x4F, 0x46, 0xE5),
            ["AccentHover"] = Color.FromRgb(0x43, 0x38, 0xCA),
            ["AccentSoft"] = Color.FromRgb(0xEE, 0xF2, 0xFF),
            ["AccentSoftBorder"] = Color.FromRgb(0xC7, 0xD2, 0xFE),
            ["AccentText"] = Color.FromRgb(0x37, 0x30, 0xA3),
            ["GroupText"] = Color.FromRgb(0x37, 0x30, 0xA3),
            ["BadgeBg"] = Color.FromRgb(0xE0, 0xE7, 0xFF),
            ["BadgeText"] = Color.FromRgb(0x37, 0x30, 0xA3),
            ["ItemHoverBg"] = Color.FromRgb(0xF5, 0xF3, 0xFF),
            ["ItemHoverBorder"] = Color.FromRgb(0xA5, 0xB4, 0xFC),
            ["ComboHoverBg"] = Color.FromRgb(0xF8, 0xFA, 0xFC),
            ["PopupBg"] = Color.FromRgb(0xFF, 0xFF, 0xFF),
            ["PopupBorder"] = Color.FromRgb(0xE2, 0xE8, 0xF0),
            ["ComboItemHover"] = Color.FromRgb(0xEE, 0xF2, 0xFF),
            ["ComboItemSel"] = Color.FromRgb(0xE0, 0xE7, 0xFF),
            ["SecondaryBtnBg"] = Color.FromRgb(0xFF, 0xFF, 0xFF),
            ["SecondaryBtnFg"] = Color.FromRgb(0x47, 0x55, 0x69),
            ["SecondaryBtnBorder"] = Color.FromRgb(0xCB, 0xD5, 0xE1),
            ["SecondaryBtnHoverBg"] = Color.FromRgb(0xF8, 0xFA, 0xFC),
            ["SecondaryBtnHoverBorder"] = Color.FromRgb(0x94, 0xA3, 0xB8),
            ["ComboBorder"] = Color.FromRgb(0xCB, 0xD5, 0xE1),
            ["ComboArrow"] = Color.FromRgb(0x64, 0x74, 0x8B),
            ["SliderTrack"] = Color.FromRgb(0xCB, 0xD5, 0xE1),
            ["EmptyIconBg"] = Color.FromRgb(0xEE, 0xF2, 0xFF),
            ["EmptyIconFg"] = Color.FromRgb(0xA5, 0xB4, 0xFC),
            ["EmptyText"] = Color.FromRgb(0x94, 0xA3, 0xB8),
            ["PermAdminBg"] = Color.FromRgb(0xEC, 0xFD, 0xF5),
            ["PermAdminFg"] = Color.FromRgb(0x16, 0x65, 0x34),
            ["PermUserBg"] = Color.FromRgb(0xFE, 0xF3, 0xC7),
            ["PermUserFg"] = Color.FromRgb(0x92, 0x40, 0x0E),
            ["StatusBarBg"] = Color.FromRgb(0xFF, 0xFF, 0xFF),
            ["RangeBg"] = Color.FromRgb(0xEE, 0xF2, 0xFF),
            ["RangeBorder"] = Color.FromRgb(0xC7, 0xD2, 0xFE),
            ["RangeText"] = Color.FromRgb(0x37, 0x30, 0xA3),
            ["RangeValue"] = Color.FromRgb(0x31, 0x2E, 0x81),
            ["ValueItemBg"] = Color.FromRgb(0xF8, 0xFA, 0xFC),
            ["ValueItemBorder"] = Color.FromRgb(0xE2, 0xE8, 0xF0),
        };

        private static readonly Dictionary<string, Color> DarkColors = new()
        {
            ["WindowBg"] = Color.FromRgb(0x0F, 0x17, 0x2A),
            ["PanelBg"] = Color.FromRgb(0x1E, 0x29, 0x3B),
            ["SubPanelBg"] = Color.FromRgb(0x17, 0x20, 0x33),
            ["BorderColor"] = Color.FromRgb(0x33, 0x41, 0x55),
            ["CardBorder"] = Color.FromRgb(0x33, 0x41, 0x55),
            ["TextPrimary"] = Color.FromRgb(0xE2, 0xE8, 0xF0),
            ["TextSecondary"] = Color.FromRgb(0x94, 0xA3, 0xB8),
            ["TextMuted"] = Color.FromRgb(0x64, 0x74, 0x8B),
            ["TextBody"] = Color.FromRgb(0xCB, 0xD5, 0xE1),
            ["TextLabel"] = Color.FromRgb(0xCB, 0xD5, 0xE1),
            ["HeaderBg"] = Color.FromRgb(0x1E, 0x1B, 0x4B),
            ["HeaderText"] = Color.FromRgb(0xE0, 0xE7, 0xFF),
            ["HeaderAccent"] = Color.FromRgb(0x81, 0x8C, 0xF8),
            ["Accent"] = Color.FromRgb(0x63, 0x66, 0xF1),
            ["AccentHover"] = Color.FromRgb(0x4F, 0x46, 0xE5),
            ["AccentSoft"] = Color.FromRgb(0x1E, 0x1B, 0x4B),
            ["AccentSoftBorder"] = Color.FromRgb(0x37, 0x30, 0xA3),
            ["AccentText"] = Color.FromRgb(0xA5, 0xB4, 0xFC),
            ["GroupText"] = Color.FromRgb(0xA5, 0xB4, 0xFC),
            ["BadgeBg"] = Color.FromRgb(0x37, 0x30, 0xA3),
            ["BadgeText"] = Color.FromRgb(0xC7, 0xD2, 0xFE),
            ["ItemHoverBg"] = Color.FromRgb(0x2A, 0x2A, 0x5A),
            ["ItemHoverBorder"] = Color.FromRgb(0x63, 0x66, 0xF1),
            ["ComboHoverBg"] = Color.FromRgb(0x33, 0x41, 0x55),
            ["PopupBg"] = Color.FromRgb(0x1E, 0x29, 0x3B),
            ["PopupBorder"] = Color.FromRgb(0x33, 0x41, 0x55),
            ["ComboItemHover"] = Color.FromRgb(0x2D, 0x35, 0x55),
            ["ComboItemSel"] = Color.FromRgb(0x3A, 0x3A, 0x7A),
            ["SecondaryBtnBg"] = Color.FromRgb(0x1E, 0x29, 0x3B),
            ["SecondaryBtnFg"] = Color.FromRgb(0xCB, 0xD5, 0xE1),
            ["SecondaryBtnBorder"] = Color.FromRgb(0x47, 0x55, 0x69),
            ["SecondaryBtnHoverBg"] = Color.FromRgb(0x33, 0x41, 0x55),
            ["SecondaryBtnHoverBorder"] = Color.FromRgb(0x64, 0x74, 0x8B),
            ["ComboBorder"] = Color.FromRgb(0x47, 0x55, 0x69),
            ["ComboArrow"] = Color.FromRgb(0x94, 0xA3, 0xB8),
            ["SliderTrack"] = Color.FromRgb(0x47, 0x55, 0x69),
            ["EmptyIconBg"] = Color.FromRgb(0x1E, 0x1B, 0x4B),
            ["EmptyIconFg"] = Color.FromRgb(0x81, 0x8C, 0xF8),
            ["EmptyText"] = Color.FromRgb(0x94, 0xA3, 0xB8),
            ["PermAdminBg"] = Color.FromRgb(0x14, 0x3A, 0x2A),
            ["PermAdminFg"] = Color.FromRgb(0x6E, 0xE7, 0xB7),
            ["PermUserBg"] = Color.FromRgb(0x3A, 0x2E, 0x12),
            ["PermUserFg"] = Color.FromRgb(0xFB, 0xBF, 0x24),
            ["StatusBarBg"] = Color.FromRgb(0x1E, 0x29, 0x3B),
            ["RangeBg"] = Color.FromRgb(0x1E, 0x1B, 0x4B),
            ["RangeBorder"] = Color.FromRgb(0x37, 0x30, 0xA3),
            ["RangeText"] = Color.FromRgb(0xA5, 0xB4, 0xFC),
            ["RangeValue"] = Color.FromRgb(0xC7, 0xD2, 0xFE),
            ["ValueItemBg"] = Color.FromRgb(0x17, 0x20, 0x33),
            ["ValueItemBorder"] = Color.FromRgb(0x33, 0x41, 0x55),
        };

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;

            _config = ConfigStore.Load();
            _configLoaded = true;
            _favorites = new HashSet<string>(_config.Favorites);
            _showHidden = _config.ShowHidden;
            _isDarkTheme = _config.IsDarkTheme;
            _isAdminCached = PermissionHelper.IsAdministrator();

            ApplyThemeColors(_isDarkTheme);
            UpdateThemeButtonText();
            UpdateAdminBadge();
            RestoreWindowState();
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadSchemesAndActiveAsync();
            RestoreUiStateFromConfig();
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            Rect bounds = WindowState == WindowState.Normal
                ? new Rect(Left, Top, Width, Height)
                : RestoreBounds;

            _config.WindowWidth = bounds.Width;
            _config.WindowHeight = bounds.Height;
            _config.WindowLeft = bounds.Left;
            _config.WindowTop = bounds.Top;
            _config.WindowMaximized = WindowState == WindowState.Maximized;
            _config.IsDarkTheme = _isDarkTheme;
            _config.ShowHidden = _showHidden;
            _config.Favorites = _favorites.ToList();
            _config.SearchText = SearchBox?.Text ?? "";
            _config.LastSchemeGuid = _activeSchemeGuid.ToString("B");
            _config.LastSettingGuid = _currentSetting?.Guid.ToString("B") ?? "";

            ConfigStore.Save(_config);
        }

        private void RestoreWindowState()
        {
            if (_config.WindowWidth >= MinWidth && _config.WindowHeight >= MinHeight)
            {
                Width = _config.WindowWidth;
                Height = _config.WindowHeight;
            }

            if (!double.IsNaN(_config.WindowLeft) && _config.WindowLeft > 0
                && _config.WindowLeft < SystemParameters.VirtualScreenWidth
                && _config.WindowTop >= 0
                && _config.WindowTop < SystemParameters.VirtualScreenHeight)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = _config.WindowLeft;
                Top = _config.WindowTop;
            }

            if (_config.WindowMaximized) WindowState = WindowState.Maximized;
        }

        private void RestoreUiStateFromConfig()
        {
            if (!_configLoaded) return;

            if (ShowHiddenChk != null) ShowHiddenChk.IsChecked = _config.ShowHidden;

            _suppressSearchSave = true;
            if (SearchBox != null && !string.IsNullOrEmpty(_config.SearchText))
                SearchBox.Text = _config.SearchText;
            _suppressSearchSave = false;
            RefreshListRows();

            if (Guid.TryParse(_config.LastSchemeGuid, out Guid lastScheme)
                && SchemeCombo.ItemsSource is IEnumerable<PowerScheme> list)
            {
                var item = list.FirstOrDefault(s => s.Guid == lastScheme);
                if (item != null)
                {
                    _suppressSchemeChange = true;
                    SchemeCombo.SelectedItem = item;
                    _suppressSchemeChange = false;
                }
            }

            if (Guid.TryParse(_config.LastSettingGuid, out Guid lastSetting))
            {
                var rows = GroupsList.ItemsSource as IEnumerable<SettingRow>;
                var row = rows?.FirstOrDefault(
                    r => r.IsSetting && r.Setting?.Guid == lastSetting);
                if (row != null)
                {
                    GroupsList.SelectedItem = row;
                    GroupsList.ScrollIntoView(row);
                }
            }
        }

        private void SavePreferences()
        {
            if (!_configLoaded) return;
            _config.IsDarkTheme = _isDarkTheme;
            _config.ShowHidden = _showHidden;
            _config.Favorites = _favorites.ToList();
            ConfigStore.Save(_config);
        }

        private void ApplyThemeColors(bool dark)
        {
            var colors = dark ? DarkColors : LightColors;
            foreach (var kv in colors)
            {
                Resources[kv.Key] = new SolidColorBrush(kv.Value);
            }
        }

        private void UpdateThemeButtonText()
        {
            ThemeToggleBtn.Content = _isDarkTheme ? "☀ 亮色" : "🌙 暗色";
        }

        private void ThemeToggleBtn_Click(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = !_isDarkTheme;
            ApplyThemeColors(_isDarkTheme);
            UpdateThemeButtonText();
            UpdateAdminBadge();
            UpdatePermissionBanner();
            SavePreferences();
        }

        private void UpdateAdminBadge()
        {
            var bgKey = _isAdminCached ? "PermAdminBg" : "PermUserBg";
            var fgKey = _isAdminCached ? "PermAdminFg" : "PermUserFg";
            AdminBadge.Background = (Brush)Resources[bgKey];
            AdminBadgeText.Foreground = (Brush)Resources[fgKey];
            AdminBadgeText.Text = _isAdminCached
                ? "✔ 管理员启动"
                : "⚠ 普通用户启动";
        }

        private async Task LoadSchemesAndActiveAsync()
        {
            ActiveSchemeText.Text = "正在加载...";
            GroupsList.IsEnabled = false;
            try
            {
                List<PowerScheme> schemes = await Task.Run(() => CollectSchemes());
                Guid activeGuid = await Task.Run(() => PowerManager.GetActiveSchemeGuid());

                _suppressSchemeChange = true;
                SchemeCombo.ItemsSource = schemes;
                SchemeCombo.SelectedItem = schemes.Find(s => s.Guid == activeGuid)
                                           ?? (schemes.Count > 0 ? schemes[0] : null);
                _suppressSchemeChange = false;

                _activeSchemeGuid = activeGuid;
                await LoadSchemeContentAsync(activeGuid);
            }
            catch (Exception ex)
            {
                ActiveSchemeText.Text = "加载失败";
                StyledMessageBox.Show(this,
                    $"枚举电源方案失败：\n{ex.Message}",
                    "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                GroupsList.IsEnabled = true;
            }
        }

        private static List<PowerScheme> CollectSchemes()
        {
            var list = new List<PowerScheme>();
            foreach (Guid g in PowerManager.EnumerateSchemes())
            {
                string name = PowerManager.GetSchemeFriendlyName(g);
                list.Add(new PowerScheme
                {
                    Guid = g,
                    FriendlyName = string.IsNullOrEmpty(name) ? g.ToString() : name
                });
            }
            return list;
        }

        private async Task LoadSchemeContentAsync(Guid schemeGuid)
        {
            GroupsList.IsEnabled = false;
            GroupsList.ItemsSource = null;
            _pendingChanges.Clear(); // 切换方案清空待修改
            try
            {
                SchemeLoadResult result = await Task.Run(() => CollectSchemeData(schemeGuid));
                _activeSchemeGuid = result.SchemeGuid;
                ActiveSchemeText.Text = $"当前活动方案：{result.SchemeName}";
                _allRows = result.Rows;
                RefreshListRows();
            }
            catch (Exception ex)
            {
                ActiveSchemeText.Text = "加载失败";
                StyledMessageBox.Show(this,
                    $"枚举电源设置失败：\n{ex.Message}",
                    "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                GroupsList.IsEnabled = true;
            }
        }

        private async void SchemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressSchemeChange) return;
            if (SchemeCombo.SelectedItem is not PowerScheme scheme) return;
            if (scheme.Guid == _activeSchemeGuid) return;

            var confirm = StyledMessageBox.Show(this,
                $"将系统电源方案切换为「{scheme.FriendlyName}」？\n此操作会立即生效。",
                "切换电源方案",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
            {
                _suppressSchemeChange = true;
                SchemeCombo.SelectedItem = FindSchemeItem(_activeSchemeGuid);
                _suppressSchemeChange = false;
                return;
            }

            try
            {
                await Task.Run(() => PowerManager.SetActiveScheme(scheme.Guid));
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this,
                    $"切换电源方案失败：\n{ex.Message}",
                    "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                _suppressSchemeChange = true;
                SchemeCombo.SelectedItem = FindSchemeItem(_activeSchemeGuid);
                _suppressSchemeChange = false;
                return;
            }

            ResetDetailPanel();
            await LoadSchemeContentAsync(scheme.Guid);
            _config.LastSchemeGuid = scheme.Guid.ToString("B");
            _config.LastSettingGuid = "";
            SavePreferences();
        }

        private PowerScheme? FindSchemeItem(Guid guid)
        {
            if (SchemeCombo.ItemsSource is not IEnumerable<PowerScheme> items) return null;
            foreach (var s in items)
                if (s.Guid == guid) return s;
            return null;
        }

        private void GroupsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GroupsList.SelectedItem is SettingRow row
                && row.IsSetting && row.Setting != null)
            {
                _currentSubGroupName = row.SubGroupName ?? "";
                _config.LastSettingGuid = row.Setting.Guid.ToString("B");
                _ = SelectSettingAsync(row.Setting);
            }
        }

        /// <summary>
        /// 自定义上下方向键导航：
        /// - 阻止 ListBox 默认键盘导航（它会跳到第一个/跳过组标题）
        /// - 手动跳过组标题，到头/到底保持不动
        /// </summary>
        private void GroupsList_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Up && e.Key != Key.Down)
                return;

            e.Handled = true;

            var rows = GroupsList.ItemsSource as IList<SettingRow>;
            if (rows == null || rows.Count == 0)
                return;

            int currentIndex = -1;
            if (GroupsList.SelectedItem is SettingRow current)
                currentIndex = rows.IndexOf(current);

            int step = e.Key == Key.Down ? 1 : -1;
            int nextIndex = currentIndex;

            for (int i = currentIndex + step;
                 i >= 0 && i < rows.Count;
                 i += step)
            {
                if (rows[i].IsSetting)
                {
                    nextIndex = i;
                    break;
                }
            }

            if (nextIndex == currentIndex || nextIndex < 0 || nextIndex >= rows.Count)
                return;

            GroupsList.SelectedIndex = nextIndex;
            GroupsList.ScrollIntoView(rows[nextIndex]);
        }

        private void ResetDetailPanel()
        {
            _currentSetting = null;
            _detailLoadVersion++;
            DetailPanel.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Visible;
            SettingNameText.Text = "";
            SettingDescriptionText.Text = "";
            SubGroupNameText.Text = "";
            DefaultInfoText.Text = "";
            SettingGuidText.Text = "";
            SubGroupGuidText.Text = "";
            SchemeGuidText.Text = "";
            AttributesText.Text = "";
            PossibleValuesList.ItemsSource = null;
            PossibleValuesList.Visibility = Visibility.Collapsed;
            RangeDisplayPanel.Visibility = Visibility.Collapsed;
            NoPossibleValuesText.Visibility = Visibility.Collapsed;
        }

        private static SchemeLoadResult CollectSchemeData(Guid schemeGuid)
        {
            var result = new SchemeLoadResult
            {
                SchemeGuid = schemeGuid,
                SchemeName = PowerManager.GetSchemeFriendlyName(schemeGuid)
            };

            foreach (Guid subGuid in PowerManager.EnumerateSubGroups(schemeGuid))
            {
                string subName = PowerManager.GetFriendlyName(schemeGuid, subGuid, null);
                if (string.IsNullOrEmpty(subName)) subName = subGuid.ToString();
                result.Rows.Add(new SettingRow { IsGroup = true, Title = subName });

                foreach (Guid settingGuid in PowerManager.EnumerateSettings(schemeGuid, subGuid))
                {
                    var setting = new PowerSetting
                    {
                        Guid = settingGuid,
                        SubGroupGuid = subGuid,
                        FriendlyName = PowerManager.GetFriendlyName(
                            schemeGuid, subGuid, settingGuid)
                    };
                    if (string.IsNullOrEmpty(setting.FriendlyName))
                        setting.FriendlyName = settingGuid.ToString();

                    uint attr = 0;
                    try { attr = ReadAttributes(schemeGuid, subGuid, settingGuid); } catch { }

                    result.Rows.Add(new SettingRow
                    {
                        IsGroup = false,
                        Setting = setting,
                        SubGroupName = subName,
                        IsHidden = (attr & ATTRIB_HIDDEN) != 0
                    });
                }
            }
            return result;
        }

        private class SchemeLoadResult
        {
            public Guid SchemeGuid { get; set; }
            public string SchemeName { get; set; } = "";
            public List<SettingRow> Rows { get; } = new();
        }

        private class SettingRow
        {
            public bool IsGroup { get; set; }
            public bool IsSetting => !IsGroup;
            public bool IsGroupVisible => IsGroup;
            public bool IsSettingVisible => IsSetting;
            public string Title { get; set; } = "";
            public string SubGroupName { get; set; } = "";
            public bool IsHidden { get; set; }
            public bool IsModified { get; set; }
            public PowerSetting? Setting { get; set; }
        }

        private async Task SelectSettingAsync(PowerSetting setting)
        {
            _currentSetting = setting;
            EmptyState.Visibility = Visibility.Collapsed;
            DetailPanel.Visibility = Visibility.Visible;
            SettingNameText.Text = setting.FriendlyName;
            SubGroupNameText.Text = _currentSubGroupName;
            SettingGuidText.Text = setting.Guid.ToString("B");
            SubGroupGuidText.Text = setting.SubGroupGuid.ToString("B");
            SchemeGuidText.Text = _activeSchemeGuid.ToString("B");

            if (!setting.IsDetailLoaded)
            {
                ShowLoadingPlaceholder();
                int version = ++_detailLoadVersion;
                try
                {
                    await LoadSettingDetailAsync(setting);
                }
                catch (Exception ex)
                {
                    if (version == _detailLoadVersion)
                    {
                        StyledMessageBox.Show(this,
                            $"加载设置详情失败：\n{ex.Message}",
                            "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                finally
                {
                    if (version == _detailLoadVersion)
                    {
                        SetValueControlsEnabled(true);
                    }
                }
                if (version != _detailLoadVersion) return;
            }
            ApplySettingToUi(setting);
        }

        private void ShowLoadingPlaceholder()
        {
            SettingDescriptionText.Text = "正在加载详情...";
            PossibleValuesHeader.Text = "可能的值";
            PossibleValuesList.Visibility = Visibility.Collapsed;
            RangeDisplayPanel.Visibility = Visibility.Collapsed;
            NoPossibleValuesText.Visibility = Visibility.Collapsed;
            AcCombo.Visibility = Visibility.Collapsed;
            DcCombo.Visibility = Visibility.Collapsed;
            AcRangePanel.Visibility = Visibility.Collapsed;
            DcRangePanel.Visibility = Visibility.Collapsed;
            AcNoValuesText.Visibility = Visibility.Collapsed;
            DcNoValuesText.Visibility = Visibility.Collapsed;
            SetValueControlsEnabled(false);
        }

        private async Task LoadSettingDetailAsync(PowerSetting setting)
        {
            Guid schemeGuid = _activeSchemeGuid;
            await Task.Run(() =>
            {
                try
                {
                    setting.Description = PowerManager.GetDescription(
                        schemeGuid, setting.SubGroupGuid, setting.Guid);
                }
                catch { }

                try
                {
                    var possible = PowerManager.GetPossibleValues(
                        setting.SubGroupGuid, setting.Guid);
                    setting.PossibleValues.Clear();
                    foreach (var pv in possible)
                        setting.PossibleValues.Add(pv);
                }
                catch { }

                // 修复：只在 PossibleValues 为空时才考虑范围模式，
                // 避免 boundaryOnly 判断把已有的离散值列表误清空
                if (setting.PossibleValues.Count == 0)
                {
                    try
                    {
                        var (rmin, rmax) = PowerManager.GetValueRange(
                            setting.SubGroupGuid, setting.Guid);
                        if (rmax > rmin)
                        {
                            setting.MinValue = rmin;
                            setting.MaxValue = rmax;
                            setting.Units = PowerManager.GetValueUnits(
                                setting.SubGroupGuid, setting.Guid);
                        }
                    }
                    catch { }
                }

                try
                {
                    setting.AcValue = PowerManager.ReadACValueIndex(
                        schemeGuid, setting.SubGroupGuid, setting.Guid);
                    setting.DcValue = PowerManager.ReadDCValueIndex(
                        schemeGuid, setting.SubGroupGuid, setting.Guid);
                }
                catch { }
                setting.IsDetailLoaded = true;
            });
        }

        private void SetValueControlsEnabled(bool enabled)
        {
            AcCombo.IsEnabled = enabled;
            DcCombo.IsEnabled = enabled;
            AcRangeBox.IsEnabled = enabled;
            DcRangeBox.IsEnabled = enabled;
        }

        private void ApplySettingToUi(PowerSetting setting)
        {
            SettingNameText.Text = setting.FriendlyName;
            SettingDescriptionText.Text = setting.Description;
            SubGroupNameText.Text = _currentSubGroupName;
            SettingGuidText.Text = setting.Guid.ToString("B");
            SubGroupGuidText.Text = setting.SubGroupGuid.ToString("B");
            SchemeGuidText.Text = _activeSchemeGuid.ToString("B");

            if (setting.HasDiscreteValues)
            {
                PossibleValuesHeader.Text = $"可能的值（{setting.PossibleValues.Count}）";
                PossibleValuesList.ItemsSource = setting.PossibleValues;
                PossibleValuesList.Visibility = Visibility.Visible;
                RangeDisplayPanel.Visibility = Visibility.Collapsed;
                NoPossibleValuesText.Visibility = Visibility.Collapsed;
            }
            else if (setting.HasRangeValues)
            {
                PossibleValuesHeader.Text = "取值范围";
                PossibleValuesList.Visibility = Visibility.Collapsed;
                RangeDisplayPanel.Visibility = Visibility.Visible;
                RangeText.Text = setting.RangeDisplay;
                NoPossibleValuesText.Visibility = Visibility.Collapsed;
            }
            else
            {
                PossibleValuesHeader.Text = "可能的值";
                PossibleValuesList.Visibility = Visibility.Collapsed;
                RangeDisplayPanel.Visibility = Visibility.Collapsed;
                NoPossibleValuesText.Visibility = Visibility.Visible;
            }

            UpdateValueControls();
            UpdatePermissionBanner();
            RefreshDefaultInfo(setting);
            RefreshAttributesDisplay(setting);
            UpdateFavoriteButton();
            UpdateModifiedVisual();
        }

        private void UpdatePermissionBanner()
        {
            if (_isAdminCached)
            {
                PermissionBanner.Background = (Brush)Resources["PermAdminBg"];
                PermissionHintText.Foreground = (Brush)Resources["PermAdminFg"];
                PermissionHintText.Text = "✔ 当前以管理员身份运行，可以应用修改。";
            }
            else
            {
                PermissionBanner.Background = (Brush)Resources["PermUserBg"];
                PermissionHintText.Foreground = (Brush)Resources["PermUserFg"];
                PermissionHintText.Text = "⚠ 当前以普通用户身份运行，可以浏览，修改需要管理员权限。";
            }
        }

        private void UpdateValueControls()
        {
            if (_currentSetting == null) return;

            bool isDiscrete = _currentSetting.HasDiscreteValues;
            bool isRange = _currentSetting.HasRangeValues;
            bool isNone = !isDiscrete && !isRange;

            AcCombo.Visibility = isDiscrete ? Visibility.Visible : Visibility.Collapsed;
            AcRangePanel.Visibility = isRange ? Visibility.Visible : Visibility.Collapsed;
            AcNoValuesText.Visibility = isNone ? Visibility.Visible : Visibility.Collapsed;

            DcCombo.Visibility = isDiscrete ? Visibility.Visible : Visibility.Collapsed;
            DcRangePanel.Visibility = isRange ? Visibility.Visible : Visibility.Collapsed;
            DcNoValuesText.Visibility = isNone ? Visibility.Visible : Visibility.Collapsed;

            uint displayAc = _currentSetting.AcValue;
            uint displayDc = _currentSetting.DcValue;
            if (_pendingChanges.TryGetValue(_currentSetting.Guid, out var pending))
            {
                displayAc = pending.Ac;
                displayDc = pending.Dc;
            }

            _suppressValueChange = true;
            try
            {
                if (isDiscrete)
                {
                    bool acMissing = PopulateDiscreteCombo(AcCombo, _currentSetting, displayAc);
                    bool dcMissing = PopulateDiscreteCombo(DcCombo, _currentSetting, displayDc);

                    // 正常情况：不显示任何 hint
                    // 只有当前值不在 PossibleValues 里时才显示警告
                    if (acMissing)
                    {
                        AcRangeHint.Text = BuildDiscreteMissingHint(displayAc);
                        AcRangeHint.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        AcRangeHint.Visibility = Visibility.Collapsed;
                    }

                    if (dcMissing)
                    {
                        DcRangeHint.Text = BuildDiscreteMissingHint(displayDc);
                        DcRangeHint.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        DcRangeHint.Visibility = Visibility.Collapsed;
                    }
                }
                else if (isRange)
                {
                    SetupRange(AcRangeBox, _currentSetting, displayAc);
                    SetupRange(DcRangeBox, _currentSetting, displayDc);

                    uint step = 0;
                    try { step = ReadValueStep(_currentSetting.SubGroupGuid, _currentSetting.Guid); } catch { }
                    _currentRangeStep = step;

                    string hint = BuildRangeHint(_currentSetting, step);
                    AcRangeHint.Text = hint;
                    DcRangeHint.Text = hint;
                    AcRangeHint.Visibility = Visibility.Visible;
                    DcRangeHint.Visibility = Visibility.Visible;
                }
                else
                {
                    AcRangeHint.Visibility = Visibility.Collapsed;
                    DcRangeHint.Visibility = Visibility.Collapsed;
                }
            }
            finally
            {
                _suppressValueChange = false;
            }
        }

        /// <summary>
        /// 仅当当前值不在 PossibleValues 中时使用的警告文案。
        /// </summary>
        private static string BuildDiscreteMissingHint(uint current)
        {
            return $"⚠ 当前实际值：{current}（不在标准可能值列表中，可能是元数据缺失或自定义值）";
        }

        /// <summary>
        /// 安全地从 Tag 取出 uint：Tag 的运行时类型可能是 int/uint/short 等。
        /// </summary>
        private static bool TryGetTagValue(object? tag, out uint value)
        {
            value = 0;
            if (tag == null) return false;
            if (tag is uint u) { value = u; return true; }
            try
            {
                value = Convert.ToUInt32(tag);
                return true;
            }
            catch { return false; }
        }

        /// <summary>
        /// 填充离散值下拉框。
        /// 返回 true 表示当前值不在 PossibleValues 中，已补入"当前实际值"条目（需要警告）。
        /// 返回 false 表示正常匹配到 PossibleValues 的条目（不需要提示）。
        /// </summary>
        private static bool PopulateDiscreteCombo(ComboBox combo, PowerSetting setting, uint current)
        {
            combo.Items.Clear();
            foreach (var pv in setting.PossibleValues)
            {
                uint val;
                try { val = Convert.ToUInt32(pv.Value); }
                catch { continue; }

                combo.Items.Add(new ComboBoxItem
                {
                    Content = $"{pv.FriendlyName}  ({val})",
                    Tag = val
                });
            }

            ComboBoxItem? target = null;
            foreach (ComboBoxItem item in combo.Items)
            {
                if (TryGetTagValue(item.Tag, out uint v) && v == current)
                {
                    target = item;
                    break;
                }
            }

            bool missing = false;
            if (target == null)
            {
                // 当前值不在标准可能值列表中：补一个条目兜底
                missing = true;
                target = new ComboBoxItem
                {
                    Content = $"当前实际值  ({current})",
                    Tag = current
                };
                combo.Items.Add(target);
            }

            combo.SelectedItem = target;
            combo.ToolTip = null;
            return missing;
        }

        private void SetupRange(TextBox box, PowerSetting setting, uint current)
        {
            // 不静默钳制显示值：超出范围时保留原值显示，
            // 由 ClampRangeInput 在用户失焦/回车时处理
            box.Text = current.ToString();
        }

        private static string BuildRangeHint(PowerSetting setting, uint step)
        {
            string unit = string.IsNullOrEmpty(setting.Units) ? "" : " " + setting.Units;
            string stepTxt = step > 1 ? $"，步长 {step}" : "";
            return $"可填范围：{setting.MinValue} ~ {setting.MaxValue}{unit}{stepTxt}（超出将恢复原值）";
        }

        [DllImport("powrprof.dll", EntryPoint = "PowerReadACDefaultIndex")]
        private static extern uint ReadACDefaultIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid,
            out uint AcValueIndex);

        [DllImport("powrprof.dll", EntryPoint = "PowerReadDCDefaultIndex")]
        private static extern uint ReadDCDefaultIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid,
            out uint DcValueIndex);

        private void RefreshDefaultInfo(PowerSetting setting)
        {
            if (setting == null) { DefaultInfoText.Text = ""; return; }

            Guid scheme = _activeSchemeGuid;
            Guid sub = setting.SubGroupGuid;
            Guid set = setting.Guid;
            bool okAc = false, okDc = false;
            uint dAc = 0, dDc = 0;

            try { okAc = ReadACDefaultIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out dAc) == 0; } catch { }
            try { okDc = ReadDCDefaultIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out dDc) == 0; } catch { }

            if (!okAc && !okDc) { DefaultInfoText.Text = "（无法读取默认值）"; return; }

            var sb = new System.Text.StringBuilder();
            if (okAc) sb.Append(BuildDefaultDisplay(setting, dAc, "AC"));
            if (okDc) { if (sb.Length > 0) sb.Append("    "); sb.Append(BuildDefaultDisplay(setting, dDc, "DC")); }
            DefaultInfoText.Text = sb.ToString();
        }

        private static string BuildDefaultDisplay(PowerSetting setting, uint value, string tag)
        {
            string? name = null;
            foreach (var pv in setting.PossibleValues) { if (pv.Value == value) { name = pv.FriendlyName; break; } }
            string hex = "0x" + value.ToString("X");
            if (name != null) return $"{tag} 默认：{hex} - {name}";
            if (setting.HasRangeValues && !string.IsNullOrEmpty(setting.Units))
                return $"{tag} 默认：{value} {setting.Units}（{hex}）";
            return $"{tag} 默认：{hex}";
        }

        private void RangeBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_suppressValueChange) return;
            if (sender is not TextBox box) return;
            ClampRangeInput(box);
            CheckCurrentSettingModified();
        }

        private void RangeBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != System.Windows.Input.Key.Enter) return;
            if (_suppressValueChange) return;
            if (sender is not TextBox box) return;
            ClampRangeInput(box);
            CheckCurrentSettingModified();
            e.Handled = true;
        }

        private void ClampRangeInput(TextBox box)
        {
            if (_currentSetting == null) return;
            if (!_currentSetting.HasRangeValues) return;

            bool isAc = ReferenceEquals(box, AcRangeBox);
            uint fallback = isAc ? _currentSetting.AcValue : _currentSetting.DcValue;
            uint lo = _currentSetting.MinValue;
            uint hi = _currentSetting.MaxValue;

            if (hi < lo) return;

            uint result;
            if (uint.TryParse(box.Text?.Trim(), out uint v) && v >= lo && v <= hi)
                result = AlignToStep(v, lo, hi, _currentRangeStep);
            else
                result = fallback;

            box.Text = result.ToString();
        }

        private void ValueControl_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressValueChange) return;
            CheckCurrentSettingModified();
        }

        /// <summary>
        /// 检查当前设置修改状态，同步更新左侧列表
        /// </summary>
        private void CheckCurrentSettingModified()
        {
            if (_currentSetting == null || !_currentSetting.IsDetailLoaded) return;
            if (_suppressValueChange) return;

            uint uiAc = ReadAcValue();
            uint uiDc = ReadDcValue();

            bool changed = uiAc != _currentSetting.AcValue || uiDc != _currentSetting.DcValue;

            if (changed)
                _pendingChanges[_currentSetting.Guid] = (uiAc, uiDc);
            else
                _pendingChanges.Remove(_currentSetting.Guid);

            UpdateModifiedVisual();
            RefreshListRows();
        }

        private void UpdateModifiedVisual()
        {
            if (_currentSetting == null) return;
            bool isModified = _pendingChanges.ContainsKey(_currentSetting.Guid);

            Brush bg = isModified ? (Brush)Resources["ModifiedBg"] : (Brush)Resources["PanelBg"];
            Brush border = isModified ? (Brush)Resources["ModifiedBorder"] : (Brush)Resources["ComboBorder"];

            if (_currentSetting.HasDiscreteValues)
            {
                AcCombo.Background = bg;
                AcCombo.BorderBrush = border;
                DcCombo.Background = bg;
                DcCombo.BorderBrush = border;
            }
            else if (_currentSetting.HasRangeValues)
            {
                AcRangeBox.Background = bg;
                AcRangeBox.BorderBrush = border;
                DcRangeBox.Background = bg;
                DcRangeBox.BorderBrush = border;
            }
        }

        private async void ApplyAllBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_pendingChanges.Count == 0)
            {
                StyledMessageBox.Show(this, "当前没有待应用的修改。", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (!_isAdminCached)
            {
                StyledMessageBox.Show(this,
                    "修改电源设置需要管理员权限。\n请以管理员身份重新启动本程序。",
                    "需要管理员权限", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = StyledMessageBox.Show(this,
                $"将应用 {_pendingChanges.Count} 项修改并立即生效，是否继续？",
                "确认应用所有修改",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                await Task.Run(() =>
                {
                    foreach (var kv in _pendingChanges)
                    {
                        Guid settingGuid = kv.Key;
                        (uint ac, uint dc) = kv.Value;

                        Guid subGuid = Guid.Empty;
                        foreach (var row in _allRows)
                        {
                            if (row.IsSetting && row.Setting?.Guid == settingGuid)
                            {
                                subGuid = row.Setting.SubGroupGuid;
                                break;
                            }
                        }

                        if (subGuid == Guid.Empty) continue;

                        try
                        {
                            PowerManager.WriteACValueIndex(_activeSchemeGuid, subGuid, settingGuid, ac);
                            PowerManager.WriteDCValueIndex(_activeSchemeGuid, subGuid, settingGuid, dc);

                            // 以系统回读值为准
                            uint readAc = ac, readDc = dc;
                            try { readAc = PowerManager.ReadACValueIndex(_activeSchemeGuid, subGuid, settingGuid); } catch { }
                            try { readDc = PowerManager.ReadDCValueIndex(_activeSchemeGuid, subGuid, settingGuid); } catch { }

                            foreach (var row in _allRows)
                            {
                                if (row.IsSetting && row.Setting?.Guid == settingGuid)
                                {
                                    row.Setting.AcValue = readAc;
                                    row.Setting.DcValue = readDc;
                                    break;
                                }
                            }
                        }
                        catch { }
                    }

                    Guid scheme = _activeSchemeGuid;
                    PowerNative.PowerSetActiveScheme(IntPtr.Zero, ref scheme);
                });

                _pendingChanges.Clear();

                if (_currentSetting != null)
                {
                    UpdateValueControls();
                }

                UpdateModifiedVisual();
                RefreshListRows();

                StyledMessageBox.Show(this,
                    "所有修改已应用完成。", "完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this,
                    $"应用失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshSetting_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSetting == null) return;
            try
            {
                _currentSetting.AcValue = PowerManager.ReadACValueIndex(
                    _activeSchemeGuid, _currentSetting.SubGroupGuid, _currentSetting.Guid);
                _currentSetting.DcValue = PowerManager.ReadDCValueIndex(
                    _activeSchemeGuid, _currentSetting.SubGroupGuid, _currentSetting.Guid);

                _pendingChanges.Remove(_currentSetting.Guid);
                UpdateValueControls();
                UpdateModifiedVisual();
                RefreshListRows();
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this,
                    $"刷新失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private uint ReadAcValue()
        {
            if (_currentSetting == null) return 0;
            if (_currentSetting.HasDiscreteValues) return GetSelectedTag(AcCombo);
            if (_currentSetting.HasRangeValues) return ParseRangeValue(AcRangeBox, _currentSetting, _currentSetting.AcValue);
            return _currentSetting.AcValue;
        }

        private uint ReadDcValue()
        {
            if (_currentSetting == null) return 0;
            if (_currentSetting.HasDiscreteValues) return GetSelectedTag(DcCombo);
            if (_currentSetting.HasRangeValues) return ParseRangeValue(DcRangeBox, _currentSetting, _currentSetting.DcValue);
            return _currentSetting.DcValue;
        }

        private static uint GetSelectedTag(ComboBox combo)
        {
            if (combo.SelectedItem is ComboBoxItem item && TryGetTagValue(item.Tag, out uint v))
                return v;
            return 0u;
        }

        private static uint ParseRangeValue(TextBox box, PowerSetting setting, uint fallback)
        {
            if (uint.TryParse(box.Text, out uint v) && v >= setting.MinValue && v <= setting.MaxValue)
                return v;
            return fallback;
        }

        private const uint ATTRIB_ADVANCED = 0x00000001;
        private const uint ATTRIB_HIDDEN = 0x00000001;
        private const uint ATTRIB_USER_VISIBLE = 0x00001000;

        [DllImport("powrprof.dll", EntryPoint = "PowerReadSettingAttributes")]
        private static extern uint ReadAttributesNative(
            ref Guid SubGroupGuid, ref Guid PowerSettingGuid);

        [DllImport("powrprof.dll", EntryPoint = "PowerWriteSettingAttributes")]
        private static extern uint WriteAttributesNative(
            ref Guid SubGroupGuid, ref Guid PowerSettingGuid, uint Attributes);

        [DllImport("powrprof.dll", EntryPoint = "PowerReadValueIncrement")]
        private static extern uint ReadValueStepNative(
            IntPtr RootPowerKey, ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid, out uint ValueStep);

        private static uint ReadAttributes(Guid scheme, Guid sub, Guid setting)
        {
            return ReadAttributesNative(ref sub, ref setting);
        }

        private static uint ReadValueStep(Guid sub, Guid setting)
        {
            uint step = 0;
            ReadValueStepNative(IntPtr.Zero, ref sub, ref setting, out step);
            return step;
        }

        private static uint AlignToStep(uint value, uint lo, uint hi, uint step)
        {
            if (step == 0) step = 1;
            uint aligned = lo + (uint)Math.Round((double)(value - lo) / step) * step;
            if (aligned < lo) aligned = lo;
            if (aligned > hi) aligned = hi;
            return aligned;
        }

        private static bool IsSystemDarkMode()
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int v) return v == 0;
            return false;
        }

        private bool IsPinned(Guid g) => _favorites.Contains(g.ToString("B"));

        private void RefreshListRows()
        {
            if (_allRows == null || _allRows.Count == 0) { GroupsList.ItemsSource = _allRows; return; }

            string query = SearchBox?.Text?.Trim().ToLowerInvariant() ?? "";
            var visible = new List<SettingRow>();

            if (query.Length > 0)
            {
                foreach (var r in _allRows)
                {
                    if (r.IsSetting && r.Setting != null)
                    {
                        if (r.IsHidden && !_showHidden) continue;
                        string name = (r.Setting.FriendlyName ?? "").ToLowerInvariant();
                        if (name.Contains(query))
                        {
                            r.IsModified = _pendingChanges.ContainsKey(r.Setting.Guid);
                            visible.Add(r);
                        }
                    }
                }
            }
            else
            {
                var favRows = new List<SettingRow>();
                foreach (var r in _allRows)
                    if (r.IsSetting && r.Setting != null && IsPinned(r.Setting.Guid))
                    {
                        r.IsModified = _pendingChanges.ContainsKey(r.Setting.Guid);
                        favRows.Add(r);
                    }

                if (favRows.Count > 0)
                {
                    visible.Add(new SettingRow { IsGroup = true, Title = "★ 常用收藏" });
                    visible.AddRange(favRows);
                }

                int i = 0;
                while (i < _allRows.Count)
                {
                    var g = _allRows[i];
                    if (g.IsGroup)
                    {
                        int j = i + 1;
                        var members = new List<SettingRow>();
                        while (j < _allRows.Count && _allRows[j].IsSetting)
                        {
                            var s = _allRows[j];
                            if (!(s.IsHidden && !_showHidden))
                            {
                                s.IsModified = _pendingChanges.ContainsKey(s.Setting!.Guid);
                                members.Add(s);
                            }
                            j++;
                        }
                        if (members.Count > 0)
                        {
                            visible.Add(g);
                            visible.AddRange(members);
                        }
                        i = j;
                    }
                    else i++;
                }
            }
            GroupsList.ItemsSource = visible;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshListRows();
            if (!_suppressSearchSave)
            {
                _config.SearchText = SearchBox?.Text ?? "";
            }
        }

        private void ShowHidden_Changed(object sender, RoutedEventArgs e)
        {
            _showHidden = ShowHiddenChk?.IsChecked == true;
            RefreshListRows();
            SavePreferences();
        }

        private void UpdateFavoriteButton()
        {
            if (FavoriteBtn == null) return;
            if (_currentSetting != null && IsPinned(_currentSetting.Guid))
                FavoriteBtn.Content = "★ 已收藏";
            else
                FavoriteBtn.Content = "☆ 收藏";
        }

        private void FavoriteBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSetting == null) return;
            string key = _currentSetting.Guid.ToString("B");
            if (_favorites.Contains(key)) _favorites.Remove(key);
            else _favorites.Add(key);
            SavePreferences();
            UpdateFavoriteButton();
            RefreshListRows();
        }

        private void UnhideBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSetting == null) return;
            if (!_isAdminCached)
            {
                StyledMessageBox.Show(this, "修改设置属性需要管理员权限。", "需要管理员权限",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                uint attr = ReadAttributes(_activeSchemeGuid, _currentSetting.SubGroupGuid, _currentSetting.Guid);
                uint cleared = attr & ~ATTRIB_HIDDEN;
                if (cleared == attr)
                {
                    StyledMessageBox.Show(this, "该设置当前并未处于隐藏状态。", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                Guid sub = _currentSetting.SubGroupGuid;
                Guid set = _currentSetting.Guid;
                WriteAttributesNative(ref sub, ref set, cleared);

                _showHidden = true;
                if (ShowHiddenChk != null) ShowHiddenChk.IsChecked = true;
                SavePreferences();

                StyledMessageBox.Show(this, "已取消该设置的隐藏属性，重新加载后即可查看。", "完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this, $"操作失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RestoreDefaultBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSetting == null) return;
            if (!_isAdminCached)
            {
                StyledMessageBox.Show(this, "恢复默认值需要管理员权限。", "需要管理员权限",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                Guid scheme = _activeSchemeGuid;
                Guid sub = _currentSetting.SubGroupGuid;
                Guid set = _currentSetting.Guid;

                bool okAc = ReadACDefaultIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out uint dAc) == 0;
                bool okDc = ReadDCDefaultIndex(IntPtr.Zero, ref scheme, ref sub, ref set, out uint dDc) == 0;

                if (!okAc && !okDc)
                {
                    StyledMessageBox.Show(this, "无法读取该项的默认值。", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (okAc) PowerManager.WriteACValueIndex(scheme, sub, set, dAc);
                if (okDc) PowerManager.WriteDCValueIndex(scheme, sub, set, dDc);

                PowerNative.PowerSetActiveScheme(IntPtr.Zero, ref scheme);

                if (okAc)
                {
                    try { _currentSetting.AcValue = PowerManager.ReadACValueIndex(scheme, sub, set); }
                    catch { _currentSetting.AcValue = dAc; }
                }
                if (okDc)
                {
                    try { _currentSetting.DcValue = PowerManager.ReadDCValueIndex(scheme, sub, set); }
                    catch { _currentSetting.DcValue = dDc; }
                }

                _pendingChanges.Remove(_currentSetting.Guid);
                UpdateValueControls();
                UpdateModifiedVisual();
                RefreshListRows();

                StyledMessageBox.Show(this, "已恢复为默认值。", "完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this, $"恢复失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CopyCmdBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSetting == null) return;
            try
            {
                uint ac = ReadAcValue();
                uint dc = ReadDcValue();
                string sch = _activeSchemeGuid.ToString("B");
                string sbg = _currentSetting.SubGroupGuid.ToString("B");
                string stg = _currentSetting.Guid.ToString("B");
                string cmd = $"powercfg /setacvalueindex {sch} {sbg} {stg} {ac}"
                           + $"\npowercfg /setdcvalueindex {sch} {sbg} {stg} {dc}";
                Clipboard.SetText(cmd);
                StyledMessageBox.Show(this, "已复制 powercfg 命令到剪贴板：\n\n" + cmd, "复制成功",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this, $"复制失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshAttributesDisplay(PowerSetting setting)
        {
            if (setting == null) { AttributesText.Text = ""; return; }
            uint attr = 0;
            try { attr = ReadAttributes(_activeSchemeGuid, setting.SubGroupGuid, setting.Guid); }
            catch { AttributesText.Text = "（无法读取属性）"; return; }
            AttributesText.Text = FormatAttributes(attr);
        }

        private static string FormatAttributes(uint attr)
        {
            var tags = new List<string>();
            if ((attr & ATTRIB_ADVANCED) != 0) tags.Add("高级");
            if ((attr & ATTRIB_HIDDEN) != 0) tags.Add("隐藏");
            if ((attr & ATTRIB_USER_VISIBLE) != 0) tags.Add("用户可见");
            string named = tags.Count > 0 ? string.Join(" / ", tags) : "常规";
            return $"{named}（0x{attr:X}）";
        }

        private List<string> ComputeImportDiff(SettingsExport data)
        {
            var result = new List<string>();
            foreach (var entry in data.Entries)
            {
                if (!Guid.TryParse(entry.SubGroupGuid, out Guid sub)) continue;
                if (!Guid.TryParse(entry.SettingGuid, out Guid set)) continue;
                uint curAc = 0, curDc = 0;
                try { curAc = PowerManager.ReadACValueIndex(_activeSchemeGuid, sub, set); } catch { }
                try { curDc = PowerManager.ReadDCValueIndex(_activeSchemeGuid, sub, set); } catch { }
                if (curAc != entry.AcValue || curDc != entry.DcValue)
                {
                    string nm = string.IsNullOrEmpty(entry.FriendlyName) ? set.ToString("N") : entry.FriendlyName;
                    result.Add($"{nm}：AC {curAc}->{entry.AcValue}，DC {curDc}->{entry.DcValue}");
                }
            }
            return result;
        }

        private static string FormatDiffPreview(List<string> diffs)
        {
            if (diffs == null || diffs.Count == 0) return "（与当前值无差异，或全部一致）";
            const int max = 18;
            var shown = diffs.Count <= max ? diffs : diffs.GetRange(0, max);
            string body = string.Join("\n", shown);
            if (diffs.Count > max) body += $"\n…… 另有 {diffs.Count - max} 项变更";
            return $"共 {diffs.Count} 项将发生变化：\n{body}";
        }

        private static string BuildIniExport(SettingsExport data)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("[scheme]");
            sb.AppendLine($"name={data.SchemeName}");
            sb.AppendLine($"guid={data.SchemeGuid}");
            sb.AppendLine($"exportedAt={data.ExportedAt}");
            sb.AppendLine();
            sb.AppendLine("[settings]");
            foreach (var en in data.Entries)
                sb.AppendLine($"{en.SettingGuid}|{en.SubGroupGuid}={en.AcValue},{en.DcValue}|{en.FriendlyName}");
            return sb.ToString();
        }

        private static string BuildPowercfgScript(SettingsExport data)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("rem 由 PowerSettingsExplorer 生成，请始终以管理员身份运行");
            sb.AppendLine($"rem 来源方案：{data.SchemeName}  {data.SchemeGuid}  {data.ExportedAt}");
            foreach (var en in data.Entries)
            {
                sb.AppendLine($"powercfg /setacvalueindex {data.SchemeGuid} {en.SubGroupGuid} {en.SettingGuid} {en.AcValue}");
                sb.AppendLine($"powercfg /setdcvalueindex {data.SchemeGuid} {en.SubGroupGuid} {en.SettingGuid} {en.DcValue}");
            }
            sb.AppendLine("rem 写回后重新激活方案使设置生效");
            sb.AppendLine($"powercfg /setactive {data.SchemeGuid}");
            return sb.ToString();
        }

        private static readonly JsonSerializerOptions JsonWriteOptions =
            new() { WriteIndented = true };

        private async void ExportBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SettingsExport data = await Task.Run(CollectExportData);
                if (data.Entries.Count == 0)
                {
                    StyledMessageBox.Show(this,
                        "当前方案下没有可导出的设置项。",
                        "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var dlg = new SaveFileDialog
                {
                    Title = "导出电源设置",
                    Filter = "JSON 文件 (*.json)|*.json|powercfg 脚本 (*.txt)|*.txt|配置表 (*.ini)|*.ini|所有文件 (*.*)|*.*",
                    FilterIndex = 1,
                    FileName = $"PowerSettings_{SanitizeFileName(data.SchemeName)}_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (dlg.ShowDialog(this) != true) return;

                string ext = System.IO.Path.GetExtension(dlg.FileName).ToLowerInvariant();
                string content = ext == ".ini"
                    ? BuildIniExport(data)
                    : ext == ".txt"
                        ? BuildPowercfgScript(data)
                        : JsonSerializer.Serialize(data, JsonWriteOptions);

                File.WriteAllText(dlg.FileName, content, new System.Text.UTF8Encoding(false));
                StyledMessageBox.Show(this,
                    $"已导出 {data.Entries.Count} 项设置。",
                    "导出完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this,
                    $"导出失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ImportBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdminCached)
            {
                StyledMessageBox.Show(this,
                    "导入并应用电源设置需要管理员权限。\n请以管理员身份重新启动本程序。",
                    "需要管理员权限", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SettingsExport? data;
            try
            {
                var dlg = new OpenFileDialog
                {
                    Title = "导入电源设置",
                    Filter = "JSON 文件 (*.json)|*.json|所有文件 (*.*)|*.*"
                };
                if (dlg.ShowDialog(this) != true) return;
                string json = File.ReadAllText(dlg.FileName);
                data = JsonSerializer.Deserialize<SettingsExport>(json);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this,
                    $"读取或解析文件失败：\n{ex.Message}", "导入失败",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (data is null || data.Entries is null || data.Entries.Count == 0)
            {
                StyledMessageBox.Show(this,
                    "文件中没有可导入的设置项。",
                    "导入失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string preview = "（未能预先读取当前值以计算差异，将直接写入。）";
            try
            {
                var diffs = await Task.Run(() => ComputeImportDiff(data));
                preview = FormatDiffPreview(diffs);
            }
            catch { }

            var confirm = StyledMessageBox.Show(this,
                $"将写入以下变更并立即生效：\n\n{preview}\n\n"
                + $"快照来源方案：{data.SchemeName}\n导入前会自动备份当前全部设置。\n\n是否继续？",
                "确认导入", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                int applied = await Task.Run(() => ApplyImportData(data));
                _pendingChanges.Clear();
                ResetDetailPanel();
                await LoadSchemeContentAsync(_activeSchemeGuid);
                StyledMessageBox.Show(this,
                    $"已导入并应用 {applied} 项设置。",
                    "导入完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this,
                    $"导入失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private SettingsExport CollectExportData()
        {
            var data = new SettingsExport
            {
                SchemeGuid = _activeSchemeGuid.ToString("B"),
                SchemeName = PowerManager.GetSchemeFriendlyName(_activeSchemeGuid),
                ExportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };

            foreach (Guid subGuid in PowerManager.EnumerateSubGroups(_activeSchemeGuid))
            {
                foreach (Guid settingGuid in PowerManager.EnumerateSettings(_activeSchemeGuid, subGuid))
                {
                    uint ac = 0, dc = 0;
                    try { ac = PowerManager.ReadACValueIndex(_activeSchemeGuid, subGuid, settingGuid); } catch { }
                    try { dc = PowerManager.ReadDCValueIndex(_activeSchemeGuid, subGuid, settingGuid); } catch { }
                    string name = PowerManager.GetFriendlyName(_activeSchemeGuid, subGuid, settingGuid);
                    data.Entries.Add(new SettingEntry
                    {
                        SubGroupGuid = subGuid.ToString("B"),
                        SettingGuid = settingGuid.ToString("B"),
                        FriendlyName = name ?? "",
                        AcValue = ac,
                        DcValue = dc
                    });
                }
            }
            return data;
        }

        private int ApplyImportData(SettingsExport data)
        {
            int applied = 0;
            foreach (SettingEntry entry in data.Entries)
            {
                if (!Guid.TryParse(entry.SubGroupGuid, out Guid subGuid)) continue;
                if (!Guid.TryParse(entry.SettingGuid, out Guid settingGuid)) continue;
                try
                {
                    PowerManager.WriteACValueIndex(_activeSchemeGuid, subGuid, settingGuid, entry.AcValue);
                    PowerManager.WriteDCValueIndex(_activeSchemeGuid, subGuid, settingGuid, entry.DcValue);
                    applied++;
                }
                catch { }
            }
            if (applied > 0)
            {
                Guid scheme = _activeSchemeGuid;
                PowerNative.PowerSetActiveScheme(IntPtr.Zero, ref scheme);
            }
            return applied;
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Scheme";
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Trim();
        }

        private class SettingsExport
        {
            public string SchemeGuid { get; set; } = "";
            public string SchemeName { get; set; } = "";
            public string ExportedAt { get; set; } = "";
            public List<SettingEntry> Entries { get; set; } = new();
        }

        private class SettingEntry
        {
            public string SubGroupGuid { get; set; } = "";
            public string SettingGuid { get; set; } = "";
            public string FriendlyName { get; set; } = "";
            public uint AcValue { get; set; }
            public uint DcValue { get; set; }
        }
    }
}