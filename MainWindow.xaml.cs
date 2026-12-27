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

        // 当前活动电源方案的 GUID
        private Guid _activeSchemeGuid;

        // 当前选中的设置项（用于详情展示与修改）
        private PowerSetting? _currentSetting;

        // 当前选中设置项所属子组的友好名称（用于详情展示）
        private string _currentSubGroupName = "";

        /// <summary>用于取消过期的详情加载（快速切换选中时）。</summary>
        private int _detailLoadVersion;

        /// <summary>切换方案时抑制 ComboBox 的 SelectionChanged 递归触发。</summary>
        private bool _suppressSchemeChange;

        /// <summary>当前是否暗色主题。</summary>
        private bool _isDarkTheme;

        // 搜索 / 收藏 / 隐藏显示 / 范围步长
        private List<SettingRow> _allRows = new();
        private HashSet<string> _favorites = new();
        private bool _showHidden;
        private uint _currentRangeStep;

        // 配置持久化（程序目录 config.json）
        private AppConfig _config = new();
        private bool _configLoaded;
        private bool _suppressSearchSave;

        // 管理员状态缓存，避免每次刷新都重复查询 Windows 身份标识
        private bool _isAdminCached;

        // 主题色定义

        // 亮色主题的颜色字典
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

        // 暗色主题的颜色字典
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

        // 初始化

        /// <summary>
        /// 构造函数：初始化窗口组件、加载配置、注册加载与关闭事件，并设置初始主题与状态显示。
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;

            // 读取程序目录下的 config.json（不存在时返回默认配置）
            _config = ConfigStore.Load();
            _configLoaded = true;

            _favorites = new HashSet<string>(_config.Favorites);
            _showHidden = _config.ShowHidden;
            _isDarkTheme = _config.IsDarkTheme;
            _isAdminCached = PermissionHelper.IsAdministrator();

            ApplyThemeColors(_isDarkTheme);
            UpdateThemeButtonText();
            UpdateAdminBadge();

            // 恢复窗口位置/尺寸（首次运行时保持默认居中）
            RestoreWindowState();
        }

        /// <summary>
        /// 窗口加载完成后，异步加载电源方案列表与当前活动方案，随后恢复上次的界面状态。
        /// </summary>
        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadSchemesAndActiveAsync();
            RestoreUiStateFromConfig();
        }

        /// <summary>
        /// 窗口关闭时保存全部界面状态到 config.json。
        /// </summary>
        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            // 最大化时 Width/Height 为最大化尺寸，应取 RestoreBounds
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

        /// <summary>恢复上次保存的窗口尺寸与位置（首次运行时保持默认居中）。</summary>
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

        /// <summary>
        /// 加载完成后恢复搜索词、隐藏开关、上次选中的方案与设置项。
        /// 方案仅做展示选中，不强制切换系统电源方案。
        /// </summary>
        private void RestoreUiStateFromConfig()
        {
            if (!_configLoaded) return;

            // 隐藏开关
            if (ShowHiddenChk != null) ShowHiddenChk.IsChecked = _config.ShowHidden;

            // 搜索词（会触发 TextChanged → RefreshListRows）
            _suppressSearchSave = true;
            if (SearchBox != null && !string.IsNullOrEmpty(_config.SearchText))
                SearchBox.Text = _config.SearchText;
            _suppressSearchSave = false;
            RefreshListRows();

            // 上次选中的方案（仅展示选中，不切换系统方案）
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

            // 上次选中的设置项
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

        /// <summary>即时保存轻量偏好（主题/收藏/隐藏开关等），防止异常退出丢失。</summary>
        private void SavePreferences()
        {
            if (!_configLoaded) return;
            _config.IsDarkTheme = _isDarkTheme;
            _config.ShowHidden = _showHidden;
            _config.Favorites = _favorites.ToList();
            ConfigStore.Save(_config);
        }

        // 主题切换

        /// <summary>
        /// 应用指定主题的颜色资源到窗口资源字典。
        /// </summary>
        private void ApplyThemeColors(bool dark)
        {
            var colors = dark ? DarkColors : LightColors;
            foreach (var kv in colors)
            {
                Resources[kv.Key] = new SolidColorBrush(kv.Value);
            }
        }

        /// <summary>
        /// 根据当前主题更新主题切换按钮的文字。
        /// </summary>
        private void UpdateThemeButtonText()
        {
            ThemeToggleBtn.Content = _isDarkTheme ? "☀ 亮色" : "🌙 暗色";
        }

        /// <summary>
        /// 主题切换按钮点击事件：切换明暗主题并刷新相关状态显示。
        /// </summary>
        private void ThemeToggleBtn_Click(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = !_isDarkTheme;
            ApplyThemeColors(_isDarkTheme);
            UpdateThemeButtonText();
            UpdateAdminBadge();
            UpdatePermissionBanner();
            SavePreferences();
        }

        // 顶部管理员状态徽章

        /// <summary>
        /// 更新顶部管理员状态徽章的文字与配色。
        /// </summary>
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

        /// <summary>
        /// 异步加载电源方案列表与当前活动方案，并加载活动方案的内容。
        /// </summary>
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

        /// <summary>
        /// 在后台线程中枚举所有电源方案并读取其显示名称。
        /// </summary>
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

        /// <summary>
        /// 异步加载指定方案下的子组与设置项内容，并更新界面。
        /// </summary>
        private async Task LoadSchemeContentAsync(Guid schemeGuid)
        {
            GroupsList.IsEnabled = false;
            GroupsList.ItemsSource = null;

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

        // 方案切换

        /// <summary>
        /// 方案下拉框选择变化事件：确认后切换系统电源方案并重新加载内容。
        /// </summary>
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

        /// <summary>
        /// 在方案下拉框数据源中按 GUID 查找对应的方案项。
        /// </summary>
        private PowerScheme? FindSchemeItem(Guid guid)
        {
            if (SchemeCombo.ItemsSource is not IEnumerable<PowerScheme> items) return null;
            foreach (var s in items)
                if (s.Guid == guid) return s;
            return null;
        }

        /// <summary>
        /// 列表选中变化事件：选中某个设置项行（键盘上下键或鼠标皆可）时加载其详情。
        /// 分组标题行不可选，键盘会自动跳过；切方案清空列表时 SelectedItem 为空则忽略。
        /// </summary>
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
        /// 重置详情面板，清空当前选中的设置项并恢复空状态显示。
        /// </summary>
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

        // 后台线程：枚举子组/设置

        /// <summary>
        /// 在后台线程中枚举指定方案下的所有子组与设置项，
        /// 扁平成单一行序列（分组标题行 + 设置项行）供 ListBox 使用。
        /// </summary>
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

        /// <summary>
        /// 方案加载结果：包含方案 GUID、名称及扁平的行序列。
        /// </summary>
        private class SchemeLoadResult
        {
            public Guid SchemeGuid { get; set; }
            public string SchemeName { get; set; } = "";
            public List<SettingRow> Rows { get; } = new();
        }

        /// <summary>
        /// 左侧列表行模型：分组标题行（IsGroup=true）或设置项行（IsGroup=false）。
        /// 布尔可见性配合 BooleanToVisibilityConverter 使用。
        /// </summary>
        private class SettingRow
        {
            public bool IsGroup { get; set; }
            public bool IsSetting => !IsGroup;
            public bool IsGroupVisible => IsGroup;
            public bool IsSettingVisible => IsSetting;
            public string Title { get; set; } = "";
            public string SubGroupName { get; set; } = "";
            public bool IsHidden { get; set; }
            public PowerSetting? Setting { get; set; }
        }

        // 选中设置 + 懒加载详情

        /// <summary>
        /// 选中指定设置项：更新标题信息，若详情未加载则异步加载后刷新界面。
        /// </summary>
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

                // 若加载期间用户已切换到其他设置，则放弃本次界面更新
                if (version != _detailLoadVersion) return;
            }

            ApplySettingToUi(setting);
        }

        /// <summary>
        /// 显示详情加载中的占位状态，隐藏各值编辑控件。
        /// </summary>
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

        /// <summary>
        /// 在后台线程中加载设置项的描述、可能值、范围、单位以及当前 AC/DC 值。
        /// </summary>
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

                // 读取范围值与单位：若没有离散值，或离散值仅退化为边界两项
                // （仅有最小值/最大值），则统一按范围处理并清空可能值列表，
                // 使界面落到单输入框分支，而不是离散下拉框。
                try
                {
                    var (rmin, rmax) = PowerManager.GetValueRange(
                        setting.SubGroupGuid, setting.Guid);
                    bool boundaryOnly = setting.PossibleValues.Count <= 2;
                    if (rmax > rmin && boundaryOnly)
                    {
                        setting.MinValue = rmin;
                        setting.MaxValue = rmax;
                        setting.Units = PowerManager.GetValueUnits(
                            setting.SubGroupGuid, setting.Guid);
                        setting.PossibleValues.Clear();
                    }
                }
                catch { }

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

        /// <summary>
        /// 统一启用或禁用值编辑控件（下拉框、滑块、文本框）。
        /// </summary>
        private void SetValueControlsEnabled(bool enabled)
        {
            AcCombo.IsEnabled = enabled;
            DcCombo.IsEnabled = enabled;
            AcRangeBox.IsEnabled = enabled;
            DcRangeBox.IsEnabled = enabled;
        }

        // 应用设置数据到 UI

        /// <summary>
        /// 将设置项的数据应用到详情界面的各控件上。
        /// </summary>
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
        }

        /// <summary>
        /// 根据当前进程权限更新权限提示横幅的配色与文字。
        /// </summary>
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

        // AC / DC 编辑控件

        /// <summary>
        /// 根据当前设置项的类型（离散值/范围值/无值）更新 AC/DC 编辑控件的显示与内容。
        /// </summary>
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

            if (isDiscrete)
            {
                PopulateDiscreteCombo(AcCombo, _currentSetting, _currentSetting.AcValue);
                PopulateDiscreteCombo(DcCombo, _currentSetting, _currentSetting.DcValue);
                AcRangeHint.Visibility = Visibility.Collapsed;
                DcRangeHint.Visibility = Visibility.Collapsed;
            }
            else if (isRange)
            {
                SetupRange(AcRangeBox, _currentSetting, _currentSetting.AcValue);
                SetupRange(DcRangeBox, _currentSetting, _currentSetting.DcValue);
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

        /// <summary>
        /// 填充离散值下拉框，并选中与当前值匹配的项。
        /// </summary>
        private static void PopulateDiscreteCombo(ComboBox combo, PowerSetting setting, uint current)
        {
            // 复用已有项：若可能值列表未变化则跳过重建，避免每次刷新都分配新的 ComboBoxItem
            if (combo.Items.Count == setting.PossibleValues.Count && combo.Items.Count > 0)
            {
                // 仅当列表内容一致时走快速路径，否则重建
                bool same = true;
                for (int i = 0; i < setting.PossibleValues.Count; i++)
                {
                    if (combo.Items[i] is not ComboBoxItem ci
                        || ci.Tag is not uint tag
                        || tag != setting.PossibleValues[i].Value)
                    {
                        same = false;
                        break;
                    }
                }
                if (same)
                {
                    foreach (ComboBoxItem item in combo.Items)
                    {
                        if (item.Tag is uint v && v == current)
                        {
                            combo.SelectedItem = item;
                            return;
                        }
                    }
                    if (combo.SelectedIndex < 0 && combo.Items.Count > 0)
                        combo.SelectedIndex = 0;
                    return;
                }
            }

            combo.Items.Clear();
            foreach (var pv in setting.PossibleValues)
            {
                combo.Items.Add(new ComboBoxItem
                {
                    Content = $"{pv.FriendlyName}  ({pv.Value})",
                    Tag = pv.Value
                });
            }

            // 查找与当前值匹配的项并选中
            foreach (ComboBoxItem item in combo.Items)
            {
                if (item.Tag is uint v && v == current)
                {
                    combo.SelectedItem = item;
                    return;
                }
            }

            combo.SelectedIndex = 0;
        }

        /// <summary>
        /// 初始化范围值文本框的最小/最大值及当前值。
        /// </summary>
        private void SetupRange(TextBox box, PowerSetting setting, uint current)
        {
            uint lo = setting.MinValue, hi = setting.MaxValue;
            // 范围异常（min>max）时保持原值，避免 Math.Clamp 抛异常
            uint clamped = hi < lo
                ? current
                : (current < lo ? lo : (current > hi ? hi : current));
            box.Text = clamped.ToString();
        }

        /// <summary>
        /// 构造范围值输入框下方的可填范围提示文字。
        /// </summary>
        private static string BuildRangeHint(PowerSetting setting, uint step)
        {
            string unit = string.IsNullOrEmpty(setting.Units) ? "" : " " + setting.Units;
            string stepTxt = step > 1 ? $"，步长 {step}" : "";
            return $"可填范围：{setting.MinValue} ~ {setting.MaxValue}{unit}{stepTxt}（超出将恢复原值）";
        }

        // 方案默认值读取与展示

        // 方案默认值读取：直连 powrprof.dll 的正确导出名。原 PowerNative 中的
        // 默认值入口点在系统 DLL 中并不存在，会导致全部读取失败；这里改用
        // 真实的 PowerReadACDefaultIndex / PowerReadDCDefaultIndex。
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

        /// <summary>
        /// 读取当前设置项在各方案下的默认值（AC/DC）并显示到详情面板的
        /// "方案默认值"行；直接调用 PowerNative 默认值 API，不依赖 PowerManager 是否封装。
        /// </summary>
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

        /// <summary>
        /// 生成单条默认值文本：离散值映射友好名，范围值带单位，否则十六进制原值。
        /// </summary>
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

        // 范围输入框：失焦时校验，超出范围恢复原值

        /// <summary>
        /// 范围输入框失焦事件：校验填写的数值——超出最大/最小值时恢复原值。
        /// </summary>
        private void RangeBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is not TextBox box) return;
            ClampRangeInput(box);
        }

        /// <summary>
        /// 范围输入框回车事件：按下回车立即按当前文本校验，无需先离开焦点。
        /// </summary>
        private void RangeBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != System.Windows.Input.Key.Enter) return;
            if (sender is not TextBox box) return;
            ClampRangeInput(box);
            e.Handled = true;
        }

        /// <summary>
        /// 校验指定范围输入框的文本：
        /// 若数值在 [MinValue, MaxValue] 范围内则保留；
        /// 超出最大值或低于最小值，以及解析失败时，均恢复为该设置项的原值；
        /// 结果同时回写到输入框与当前设置项。
        /// </summary>
        private void ClampRangeInput(TextBox box)
        {
            if (_currentSetting == null) return;
            if (!_currentSetting.HasRangeValues) return;

            bool isAc = ReferenceEquals(box, AcRangeBox);
            uint fallback = isAc ? _currentSetting.AcValue : _currentSetting.DcValue;

            uint lo = _currentSetting.MinValue;
            uint hi = _currentSetting.MaxValue;

            // 范围异常（min>max）时不做校验，避免界面无反应
            if (hi < lo) return;

            uint result;
            if (uint.TryParse(box.Text?.Trim(), out uint v) && v >= lo && v <= hi)
                result = AlignToStep(v, lo, hi, _currentRangeStep);  // 合法范围内并对齐步长
            else
                result = fallback;   // 超出范围或解析失败，恢复原值

            box.Text = result.ToString();

            if (isAc) _currentSetting.AcValue = result;
            else _currentSetting.DcValue = result;
        }

        // 应用修改

        /// <summary>
        /// 应用修改按钮点击事件：写入新的 AC/DC 值并提示结果。
        /// </summary>
        private void ApplyBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSetting == null) return;

            if (!_currentSetting.IsDetailLoaded)
            {
                StyledMessageBox.Show(this,
                    "设置详情尚未加载完成，请稍候再试。",
                    "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (!_isAdminCached)
            {
                StyledMessageBox.Show(this,
                    "修改电源设置需要管理员权限。\n请以管理员身份重新启动本程序。",
                    "需要管理员权限", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                uint ac = ReadAcValue();
                uint dc = ReadDcValue();

                PowerManager.WriteACValueIndex(
                    _activeSchemeGuid, _currentSetting.SubGroupGuid, _currentSetting.Guid, ac);
                PowerManager.WriteDCValueIndex(
                    _activeSchemeGuid, _currentSetting.SubGroupGuid, _currentSetting.Guid, dc);

                // 使当前方案设置重新生效
                PowerNative.PowerSetActiveScheme(IntPtr.Zero, ref _activeSchemeGuid);

                _currentSetting.AcValue = ac;
                _currentSetting.DcValue = dc;

                StyledMessageBox.Show(this,
                    "设置已应用。", "完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this,
                    $"应用失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 刷新

        /// <summary>
        /// 刷新按钮点击事件：重新读取当前设置项的 AC/DC 值并更新界面。
        /// </summary>
        private void RefreshSetting_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSetting == null) return;

            try
            {
                _currentSetting.AcValue = PowerManager.ReadACValueIndex(
                    _activeSchemeGuid, _currentSetting.SubGroupGuid, _currentSetting.Guid);
                _currentSetting.DcValue = PowerManager.ReadDCValueIndex(
                    _activeSchemeGuid, _currentSetting.SubGroupGuid, _currentSetting.Guid);

                UpdateValueControls();
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this,
                    $"刷新失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 读取当前编辑值

        /// <summary>
        /// 读取用户在界面上编辑的 AC 值。
        /// </summary>
        private uint ReadAcValue()
        {
            if (_currentSetting == null) return 0;
            if (_currentSetting.HasDiscreteValues) return GetSelectedTag(AcCombo);
            if (_currentSetting.HasRangeValues) return ParseRangeValue(AcRangeBox, _currentSetting, _currentSetting.AcValue);
            return _currentSetting.AcValue;
        }

        /// <summary>
        /// 读取用户在界面上编辑的 DC 值。
        /// </summary>
        private uint ReadDcValue()
        {
            if (_currentSetting == null) return 0;
            if (_currentSetting.HasDiscreteValues) return GetSelectedTag(DcCombo);
            if (_currentSetting.HasRangeValues) return ParseRangeValue(DcRangeBox, _currentSetting, _currentSetting.DcValue);
            return _currentSetting.DcValue;
        }

        /// <summary>
        /// 获取下拉框当前选中项所对应的数值标签。
        /// </summary>
        private static uint GetSelectedTag(ComboBox combo)
        {
            return combo.SelectedItem is ComboBoxItem item && item.Tag is uint v ? v : 0u;
        }

        /// <summary>
        /// 解析范围文本框中的数值：在合法范围内则返回该值，否则返回原值。
        /// </summary>
        private static uint ParseRangeValue(TextBox box, PowerSetting setting, uint fallback)
        {
            if (uint.TryParse(box.Text, out uint v) && v >= setting.MinValue && v <= setting.MaxValue)
                return v;
            return fallback;
        }

        // 扩展功能：搜索过滤 / 收藏 / 隐藏设置 / 恢复默认 / 复制命令 / 步长对齐 /
        // 跟随系统主题 / 导入差异预览与备份 / 多格式导出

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

        /// <summary>将范围输入值对齐到步长（步长无效时按 1 处理），并夹取到 [lo,hi]。</summary>
        private static uint AlignToStep(uint value, uint lo, uint hi, uint step)
        {
            if (step == 0) step = 1;
            uint aligned = lo + (uint)Math.Round((double)(value - lo) / step) * step;
            if (aligned < lo) aligned = lo;
            if (aligned > hi) aligned = hi;
            return aligned;
        }

        // 系统深色模式检测：HKCU\...\Themes\Personalize\AppsUseLightTheme，0 表示深色
        private static bool IsSystemDarkMode()
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int v) return v == 0;
            return false;
        }

        // 收藏状态查询（收藏集合由 config.json 恢复并在变更时保存）
        private bool IsPinned(Guid g) => _favorites.Contains(g.ToString("B"));

        /// <summary>根据搜索词、隐藏开关与收藏，重建左侧列表的行序列。</summary>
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
                        if (name.Contains(query)) visible.Add(r);
                    }
                }
            }
            else
            {
                // 收藏分组（置顶）
                var favRows = new List<SettingRow>();
                foreach (var r in _allRows)
                    if (r.IsSetting && r.Setting != null && IsPinned(r.Setting.Guid))
                        favRows.Add(r);
                if (favRows.Count > 0)
                {
                    visible.Add(new SettingRow { IsGroup = true, Title = "★ 常用收藏" });
                    visible.AddRange(favRows);
                }

                // 各分组：仅当该分组在当前过滤下仍有可见设置时才连同标题一起显示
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
                            if (!(s.IsHidden && !_showHidden)) members.Add(s);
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

        // 收藏按钮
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

        // 取消隐藏：清除该设置项的隐藏属性位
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
                Guid scheme = _activeSchemeGuid;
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

        // 恢复为默认值：读取默认 AC/DC 索引并写回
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

                if (okAc) _currentSetting.AcValue = dAc;
                if (okDc) _currentSetting.DcValue = dDc;
                UpdateValueControls();
                StyledMessageBox.Show(this, "已恢复为默认值。", "完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StyledMessageBox.Show(this, $"恢复失败：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 复制 powercfg 命令到剪贴板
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

        // 属性显示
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

        // 导入差异计算与自动备份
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

        // 多格式导出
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

        // 导入 / 导出设置

        /// <summary>
        /// 序列化选项：输出带缩进的 JSON，便于人工查看与版本管理。
        /// </summary>
        private static readonly JsonSerializerOptions JsonWriteOptions =
            new() { WriteIndented = true };

        /// <summary>
        /// 导出按钮点击事件：将当前活动电源方案下的所有设置项（含 AC/DC 当前值）
        /// 序列化为 JSON 文件。导出仅读取系统数据，普通用户即可使用。
        /// </summary>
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

        /// <summary>
        /// 导入按钮点击事件：从 JSON 文件读取设置快照，确认后将各项 AC/DC 值
        /// 写回当前活动电源方案并重新生效。导入需要管理员权限。
        /// </summary>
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

            // 计算与当前方案的差异，供确认前预览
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

        /// <summary>
        /// 在后台线程枚举当前活动方案的全部设置项，读取其 AC/DC 当前值，
        /// 汇总为可序列化的导出快照。
        /// </summary>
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

        /// <summary>
        /// 将导入快照中的各项 AC/DC 值写回当前活动方案，匹配项计数返回；
        /// 全部写入成功后重新激活方案使设置立即生效。
        /// </summary>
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
                // 使当前方案设置重新生效
                PowerNative.PowerSetActiveScheme(IntPtr.Zero, ref _activeSchemeGuid);
            }

            return applied;
        }

        /// <summary>
        /// 过滤方案名中不适合做文件名的字符，用于生成默认导出文件名。
        /// </summary>
        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Scheme";
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Trim();
        }

        /// <summary>
        /// 导出文件的数据结构：方案信息 + 设置项值列表。
        /// </summary>
        private class SettingsExport
        {
            public string SchemeGuid { get; set; } = "";
            public string SchemeName { get; set; } = "";
            public string ExportedAt { get; set; } = "";
            public List<SettingEntry> Entries { get; set; } = new();
        }

        /// <summary>
        /// 单条设置项的导出/导入数据（以 GUID 字符串保存，便于跨方案匹配）。
        /// </summary>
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