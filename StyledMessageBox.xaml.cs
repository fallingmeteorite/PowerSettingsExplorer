// StyledMessageBox.xaml.cs
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace PowerSettingsExplorer
{
    internal static class StyledMessageBox
    {
        // 加载 XAML 资源字典（按钮模板）
        private static ResourceDictionary? _templates;

        private static ResourceDictionary Templates
        {
            get
            {
                if (_templates == null)
                {
                    _templates = new ResourceDictionary
                    {
                        Source = new Uri(
                            "pack://application:,,,/PowerSettingsExplorer;component/StyledMessageBox.xaml",
                            UriKind.Absolute)
                    };
                }
                return _templates;
            }
        }

        // 缓存图标徽章的固定颜色画刷，避免每次弹窗都新建并冻结 Brush
        private static readonly SolidColorBrush ErrorBrush = CreateFrozen(Color.FromRgb(0xE5, 0x48, 0x4D));
        private static readonly SolidColorBrush WarningBrush = CreateFrozen(Color.FromRgb(0xE8, 0x91, 0x3D));
        private static readonly SolidColorBrush InfoBrush = CreateFrozen(Color.FromRgb(0x3D, 0x8B, 0xE8));
        private static readonly SolidColorBrush WhiteBrush = CreateFrozen(Colors.White);

        private static SolidColorBrush CreateFrozen(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static MessageBoxResult Show(Window owner, string message, string caption)
        {
            return Show(owner, message, caption, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public static MessageBoxResult Show(Window owner, string message, string caption,
            MessageBoxButton button, MessageBoxImage icon)
        {
            var result = MessageBoxResult.None;
            var dlg = new Window
            {
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                SizeToContent = SizeToContent.WidthAndHeight,
                WindowStartupLocation = owner != null
                    ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                ShowInTaskbar = false,
                Owner = owner,
                MinWidth = 400,
                MaxWidth = 500,
                Title = caption,
                Opacity = 0
            };

            var transparentLayer = new Border { Margin = new Thickness(18) };

            // 安全获取面板背景：owner 可能为 null，资源也可能不是 Brush
            Brush panelBg = Brushes.White;
            if (owner != null && owner.Resources["PanelBg"] is Brush b) panelBg = b;

            var root = new Border
            {
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(26, 22, 26, 20),
                SnapsToDevicePixels = true,
                UseLayoutRounding = true,
                Background = panelBg
            };
            root.SetResourceReference(Border.BorderBrushProperty, "CardBorder");
            root.BorderThickness = new Thickness(1);

            root.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 28,
                ShadowDepth = 5,
                Direction = 270,
                Opacity = 0.32
            };

            var stack = new StackPanel();

            // 头部：图标 + 标题
            var head = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };
            head.Children.Add(BuildIconBadge(icon));

            var title = new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(caption) ? "提示" : caption,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(13, 0, 0, 0)
            };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            head.Children.Add(title);
            stack.Children.Add(head);

            var divider = new Border { Height = 1, Margin = new Thickness(0, 16, 0, 14) };
            divider.SetResourceReference(Border.BackgroundProperty, "BorderColor");
            stack.Children.Add(divider);

            var msg = new TextBlock
            {
                Text = message ?? string.Empty,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 6),
                LineHeight = 22
            };
            msg.SetResourceReference(TextBlock.ForegroundProperty, "TextBody");
            stack.Children.Add(msg);

            var btns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };

            // 按钮：模板从独立 XAML 资源字典加载
            void AddButton(string content, bool primary, MessageBoxResult value, bool isDefault)
            {
                var b = new Button
                {
                    Content = content,
                    MinWidth = 104,
                    Height = 38,
                    Padding = new Thickness(18, 0, 18, 0),
                    Margin = new Thickness(12, 0, 0, 0),
                    IsDefault = isDefault,
                    Cursor = Cursors.Hand,
                    FontSize = 14,
                    FontWeight = FontWeights.Medium
                };

                b.Template = (ControlTemplate)Templates[
                    primary ? "PrimaryButtonTemplate" : "SecondaryButtonTemplate"];

                // 文字颜色跟随主题（主按钮固定白色字）
                if (primary)
                {
                    b.Foreground = WhiteBrush;
                }
                else
                {
                    b.SetResourceReference(Control.ForegroundProperty, "SecondaryBtnFg");
                }

                b.Click += (s, e) => { result = value; dlg.DialogResult = true; };
                btns.Children.Add(b);
            }

            if (button == MessageBoxButton.YesNo)
            {
                AddButton("取消", false, MessageBoxResult.No, false);
                AddButton("确定", true, MessageBoxResult.Yes, true);
            }
            else
            {
                AddButton("确定", true, MessageBoxResult.OK, true);
            }

            stack.Children.Add(btns);
            root.Child = stack;
            transparentLayer.Child = root;
            dlg.Content = transparentLayer;

            root.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { dlg.DragMove(); } catch { }
                }
            };

            dlg.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    result = (button == MessageBoxButton.YesNo)
                        ? MessageBoxResult.No : MessageBoxResult.OK;
                    dlg.DialogResult = true;
                }
            };

            // 进入动画
            dlg.ContentRendered += (s, e) =>
            {
                dlg.Opacity = 0;
                var fade = new DoubleAnimation(
                    0, 1, new Duration(TimeSpan.FromMilliseconds(200)))
                {
                    EasingFunction = new QuadraticEase
                    { EasingMode = EasingMode.EaseOut }
                };
                dlg.BeginAnimation(Window.OpacityProperty, fade);

                var originTop = dlg.Top;
                dlg.Top = originTop + 14;
                var topAnim = new DoubleAnimation(
                    originTop + 14, originTop, new Duration(TimeSpan.FromMilliseconds(240)));
                topAnim.EasingFunction = new QuadraticEase
                { EasingMode = EasingMode.EaseOut };
                dlg.BeginAnimation(Window.TopProperty, topAnim);
            };

            dlg.ShowDialog();
            return result;
        }

        private static Border BuildIconBadge(MessageBoxImage icon)
        {
            string glyph;
            SolidColorBrush badgeBrush;
            switch (icon)
            {
                case MessageBoxImage.Error:
                    glyph = "x"; badgeBrush = ErrorBrush; break;
                case MessageBoxImage.Warning:
                    glyph = "!"; badgeBrush = WarningBrush; break;
                case MessageBoxImage.Question:
                    glyph = "?"; badgeBrush = InfoBrush; break;
                default:
                    glyph = "i"; badgeBrush = InfoBrush; break;
            }

            var badge = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(10),
                Background = badgeBrush
            };
            var g = new TextBlock
            {
                Text = glyph,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = WhiteBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            g.SetResourceReference(TextBlock.ForegroundProperty, "HeaderText");
            badge.Child = g;

            badge.Effect = new DropShadowEffect
            {
                Color = badgeBrush.Color,
                BlurRadius = 14,
                ShadowDepth = 0,
                Opacity = 0.4
            };
            return badge;
        }
    }
}