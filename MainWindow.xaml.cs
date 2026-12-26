using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PowerSettingsExplorer.Models;
using PowerSettingsExplorer.Native;
using PowerSettingsExplorer.Services;

namespace PowerSettingsExplorer
{
    public partial class MainWindow : Window
    {
        // 字段

        // 当前活动电源方案的 GUID
        private Guid _activeSchemeGuid;

        // 当前选中的设置项（用于详情展示与修改）
        private PowerSetting? _currentSetting;

        // 抑制滑块与文本框之间双向同步时的事件递归
        private bool _suppressEvents;

        /// <summary>用于取消过期的详情加载（快速切换选中时）。</summary>
        private int _detailLoadVersion;

        /// <summary>切换方案时抑制 ComboBox 的 SelectionChanged 递归触发。</summary>
        private bool _suppressSchemeChange;

        /// <summary>当前是否暗色主题。</summary>
        private bool _isDarkTheme;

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
        /// 构造函数：初始化窗口组件、注册加载事件并设置初始主题与状态显示。
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;

            // 启动时初始化主题资源（亮色）
            ApplyThemeColors(_isDarkTheme);
            UpdateThemeButtonText();
            UpdateAdminBadge();
        }

        /// <summary>
        /// 窗口加载完成后，异步加载电源方案列表与当前活动方案。
        /// </summary>
        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadSchemesAndActiveAsync();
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
        }

        // 顶部管理员状态徽章

        /// <summary>
        /// 更新顶部管理员状态徽章的文字与配色。
        /// </summary>
        private void UpdateAdminBadge()
        {
            bool isAdmin = PermissionHelper.IsAdministrator();
            var bgKey = isAdmin ? "PermAdminBg" : "PermUserBg";
            var fgKey = isAdmin ? "PermAdminFg" : "PermUserFg";

            AdminBadge.Background = (Brush)Resources[bgKey];
            AdminBadgeText.Foreground = (Brush)Resources[fgKey];
            AdminBadgeText.Text = isAdmin
                ? "✔ 管理员启动"
                : "⚠ 普通用户启动";
        }

        // 加载方案列表 + 当前活动方案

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
                MessageBox.Show(this,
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
                GroupsList.ItemsSource = result.SubGroups;
            }
            catch (Exception ex)
            {
                ActiveSchemeText.Text = "加载失败";
                MessageBox.Show(this,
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

            var confirm = MessageBox.Show(this,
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
                MessageBox.Show(this,
                    $"切换电源方案失败：\n{ex.Message}",
                    "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                _suppressSchemeChange = true;
                SchemeCombo.SelectedItem = FindSchemeItem(_activeSchemeGuid);
                _suppressSchemeChange = false;
                return;
            }

            ResetDetailPanel();
            await LoadSchemeContentAsync(scheme.Guid);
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
            SettingGuidText.Text = "";
            SubGroupGuidText.Text = "";
            SchemeGuidText.Text = "";

            PossibleValuesList.ItemsSource = null;
            PossibleValuesList.Visibility = Visibility.Collapsed;
            RangeDisplayPanel.Visibility = Visibility.Collapsed;
            NoPossibleValuesText.Visibility = Visibility.Collapsed;
        }

        // 后台线程：枚举子组/设置

        /// <summary>
        /// 在后台线程中枚举指定方案下的所有子组与设置项，构造加载结果。
        /// </summary>
        private static SchemeLoadResult CollectSchemeData(Guid schemeGuid)
        {
            var result = new SchemeLoadResult
            {
                SchemeGuid = schemeGuid,
                SchemeName = PowerManager.GetSchemeFriendlyName(schemeGuid)
            };

            var subGroups = PowerManager.EnumerateSubGroups(schemeGuid);

            foreach (Guid subGuid in subGroups)
            {
                var subGroup = new PowerSubGroup
                {
                    Guid = subGuid,
                    FriendlyName = PowerManager.GetFriendlyName(schemeGuid, subGuid, null)
                };
                if (string.IsNullOrEmpty(subGroup.FriendlyName))
                    subGroup.FriendlyName = subGuid.ToString();

                var settingGuids = PowerManager.EnumerateSettings(schemeGuid, subGuid);
                foreach (Guid settingGuid in settingGuids)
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

                    subGroup.Settings.Add(setting);
                }

                result.SubGroups.Add(subGroup);
            }

            return result;
        }

        /// <summary>
        /// 方案加载结果：包含方案 GUID、名称及子组列表。
        /// </summary>
        private class SchemeLoadResult
        {
            public Guid SchemeGuid { get; set; }
            public string SchemeName { get; set; } = "";
            public List<PowerSubGroup> SubGroups { get; } = new();
        }

        // 选中设置 + 懒加载详情

        /// <summary>
        /// 设置项卡片鼠标左键点击事件：选中该设置项并异步加载详情。
        /// </summary>
        private void SettingItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is PowerSetting setting)
            {
                _ = SelectSettingAsync(setting);
                e.Handled = true;
            }
        }

        /// <summary>
        /// 选中指定设置项：更新标题信息，若详情未加载则异步加载后刷新界面。
        /// </summary>
        private async Task SelectSettingAsync(PowerSetting setting)
        {
            _currentSetting = setting;
            EmptyState.Visibility = Visibility.Collapsed;
            DetailPanel.Visibility = Visibility.Visible;

            SettingNameText.Text = setting.FriendlyName;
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
                        MessageBox.Show(this,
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

                // 无离散可能值时，尝试读取范围值与单位
                if (setting.PossibleValues.Count == 0)
                {
                    try
                    {
                        var (min, max) = PowerManager.GetValueRange(
                            setting.SubGroupGuid, setting.Guid);
                        if (max > min)
                        {
                            setting.MinValue = min;
                            setting.MaxValue = max;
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

        /// <summary>
        /// 统一启用或禁用值编辑控件（下拉框、滑块、文本框）。
        /// </summary>
        private void SetValueControlsEnabled(bool enabled)
        {
            AcCombo.IsEnabled = enabled;
            DcCombo.IsEnabled = enabled;
            AcSlider.IsEnabled = enabled;
            DcSlider.IsEnabled = enabled;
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
        }

        /// <summary>
        /// 根据当前进程权限更新权限提示横幅的配色与文字。
        /// </summary>
        private void UpdatePermissionBanner()
        {
            if (PermissionHelper.IsAdministrator())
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
            }
            else if (isRange)
            {
                SetupRange(AcSlider, AcRangeBox, _currentSetting, _currentSetting.AcValue);
                SetupRange(DcSlider, DcRangeBox, _currentSetting, _currentSetting.DcValue);
            }
        }

        /// <summary>
        /// 填充离散值下拉框，并选中与当前值匹配的项。
        /// </summary>
        private static void PopulateDiscreteCombo(ComboBox combo, PowerSetting setting, uint current)
        {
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
        /// 初始化范围值滑块与文本框的最小/最大值及当前值。
        /// </summary>
        private void SetupRange(Slider slider, TextBox box, PowerSetting setting, uint current)
        {
            _suppressEvents = true;
            slider.Minimum = setting.MinValue;
            slider.Maximum = setting.MaxValue;
            // 范围较小的时候启用刻度吸附
            slider.IsSnapToTickEnabled = (setting.MaxValue - setting.MinValue) <= 1000;
            slider.TickFrequency = 1;
            slider.Value = current;
            box.Text = current.ToString();
            _suppressEvents = false;
        }

        // 滑块 / 文本框 双向同步

        /// <summary>
        /// 滑块值变化事件：将滑块值同步到对应的文本框。
        /// </summary>
        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_suppressEvents || _currentSetting == null) return;
            if (sender is not Slider slider) return;

            var box = ReferenceEquals(slider, AcSlider) ? AcRangeBox : DcRangeBox;
            uint v = (uint)Math.Round(slider.Value);
            if (box.Text != v.ToString())
                box.Text = v.ToString();
        }

        /// <summary>
        /// 范围文本框内容变化事件：将文本框值同步到对应的滑块（并做范围钳制）。
        /// </summary>
        private void RangeBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressEvents || _currentSetting == null) return;
            if (sender is not TextBox box) return;

            var slider = ReferenceEquals(box, AcRangeBox) ? AcSlider : DcSlider;
            if (uint.TryParse(box.Text, out uint v))
            {
                uint clamped = Math.Clamp(v, _currentSetting.MinValue, _currentSetting.MaxValue);
                if ((uint)Math.Round(slider.Value) != clamped)
                {
                    _suppressEvents = true;
                    slider.Value = clamped;
                    _suppressEvents = false;
                }
            }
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
                MessageBox.Show(this,
                    "设置详情尚未加载完成，请稍候再试。",
                    "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (!PermissionHelper.IsAdministrator())
            {
                MessageBox.Show(this,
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

                MessageBox.Show(this,
                    "设置已应用。", "完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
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
                MessageBox.Show(this,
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
            if (_currentSetting.HasRangeValues) return ParseRangeValue(AcRangeBox, _currentSetting);
            return _currentSetting.AcValue;
        }

        /// <summary>
        /// 读取用户在界面上编辑的 DC 值。
        /// </summary>
        private uint ReadDcValue()
        {
            if (_currentSetting == null) return 0;
            if (_currentSetting.HasDiscreteValues) return GetSelectedTag(DcCombo);
            if (_currentSetting.HasRangeValues) return ParseRangeValue(DcRangeBox, _currentSetting);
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
        /// 解析范围文本框中的数值并钳制到合法范围内。
        /// </summary>
        private static uint ParseRangeValue(TextBox box, PowerSetting setting)
        {
            if (uint.TryParse(box.Text, out uint v))
                return Math.Clamp(v, setting.MinValue, setting.MaxValue);
            return setting.AcValue;
        }
    }
}