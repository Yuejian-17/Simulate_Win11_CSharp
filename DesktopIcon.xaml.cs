using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Simulate_Win11
{
    /// <summary>
    /// 桌面图标控件。
    /// 表示桌面上的一个快捷方式，包含图标和标题。
    /// 支持拖拽移动（带网格吸附）、双击打开、右键菜单（打开/删除）。
    /// 图标优先从 IconFile 属性指定的文件加载，回退到按标题从 Icon 目录匹配。
    /// </summary>
    public partial class DesktopIcon : UserControl
    {
        private bool _isDragging;
        private double _dragOffsetX;
        private double _dragOffsetY;
        private double _initialLeft;
        private double _initialTop;
        private const double DragThreshold = 4.0;
        private const double SnapGrid = 120.0;
        private const double SnapOffset = (120.0 - 96.0) / 2.0;

        private static readonly Dictionary<string, string> TitleToIconFile = new Dictionary<string, string>
        {
            { "This PC", "此电脑.png" },
            { "Recycle Bin", "回收站.png" },
            { "Documents", "文件管理器.png" },
            { "记事本", "记事本.png" },
            { "终端", "终端.png" },
            { "浏览器", "浏览器.png" },
            { "计算器", "计算器.png" },
            { "地图生成器", "地图生成器.png" },
            { "迷宫游戏", "迷宫游戏.png" },
            { "设置", "设置.png" },
        };

        public event System.EventHandler OpenRequested;
        public event System.EventHandler DeleteRequested;

        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title), typeof(string), typeof(DesktopIcon), new PropertyMetadata("Icon", OnTitleChanged));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        // 可选：显式指定图标文件名（相对于 Icon 目录），优先于基于 Title 的匹配
        public static readonly DependencyProperty IconFileProperty = DependencyProperty.Register(
            nameof(IconFile), typeof(string), typeof(DesktopIcon), new PropertyMetadata(null, OnIconFileChanged));

        public string IconFile
        {
            get => (string)GetValue(IconFileProperty);
            set => SetValue(IconFileProperty, value);
        }

        private static void OnIconFileChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DesktopIcon icon)
            {
                try
                {
                    if (e.NewValue is string fname && !string.IsNullOrWhiteSpace(fname))
                    {
                        icon.TryLoadIconByFileName(fname);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("DesktopIcon OnIconFileChanged error: " + ex.Message);
                }
            }
        }

        private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DesktopIcon icon)
            {
                if (icon.TitleText != null)
                {
                    icon.TitleText.Text = e.NewValue as string;
                }
                try
                {
                    icon.TryLoadIcon(e.NewValue as string);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("DesktopIcon.TryLoadIcon error: " + ex.Message);
                }
            }
        }

        public DesktopIcon()
        {
            InitializeComponent();
            SetupContextMenu();
            try
            {
                if (!string.IsNullOrEmpty(this.Title))
                {
                    TryLoadIcon(this.Title);
                }
                else
                {
                    this.Dispatcher.BeginInvoke(new Action(() => TryLoadIcon(this.Title)));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("DesktopIcon ctor TryLoadIcon error: " + ex.Message);
            }
        }

        private void SetupContextMenu()
        {
            var contextMenu = new ContextMenu
            {
                Style = (Style)Application.Current.FindResource("BaseContextMenuStyle")
            };

            var menuItemStyle = (Style)Application.Current.FindResource("MenuItemStyle");
            var menuItemDangerStyle = (Style)Application.Current.FindResource("MenuItemDangerStyle");

            var openItem = new MenuItem { Header = "打开", Style = menuItemStyle };
            openItem.Click += (s, e) =>
            {
                OpenRequested?.Invoke(this, EventArgs.Empty);
            };

            var deleteItem = new MenuItem { Header = "删除", Style = menuItemDangerStyle };
            deleteItem.Click += (s, e) =>
            {
                var result = System.Windows.MessageBox.Show(
                    string.Format("确定要从桌面移除 \"{0}\" 吗？", this.Title),
                    "删除快捷方式", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes)
                {
                    DeleteRequested?.Invoke(this, EventArgs.Empty);
                }
            };

            contextMenu.Items.Add(openItem);
            contextMenu.Items.Add(new Separator());
            contextMenu.Items.Add(deleteItem);

            this.ContextMenu = contextMenu;
        }

        // 在视觉树中查找第一个指定类型的子元素
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T t) return t;
                var found = FindVisualChild<T>(child);
                if (found != null) return found;
            }
            return null;
        }

        // 尝试根据标题在项目的 Icon 文件夹中查找并加载图片
        private void TryLoadIcon(string title)
        {
            try
            {
                // 找到 Border（如果 XAML 中命名为 IconBorder 可直接使用；这里做通用查找）
                Border iconBorder = null;
                try
                {
                    iconBorder = this.IconBorder;
                }
                catch { iconBorder = null; }
                if (iconBorder == null)
                {
                    iconBorder = FindVisualChild<Border>(this);
                }

                if (iconBorder == null) return;

                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var searchPaths = new[]
                {
                    Path.GetFullPath(Path.Combine(baseDir, "..", "..", "Icon")),
                    Path.GetFullPath(Path.Combine(baseDir, "Icon")),
                    Path.GetFullPath(Path.Combine(baseDir, "..", "Icon")),
                };
                var p = searchPaths.FirstOrDefault(Directory.Exists);
                if (p == null)
                {
                    System.Diagnostics.Debug.WriteLine("DesktopIcon: Icon folder not found");
                    return;
                }

                var files = Directory.GetFiles(p, "*.png");
                if (files.Length == 0)
                {
                    System.Diagnostics.Debug.WriteLine("DesktopIcon: no png files in Icon folder: " + p);
                    return;
                }

                string chosen = null;

                if (!string.IsNullOrEmpty(title) && TitleToIconFile.TryGetValue(title, out var mappedFile))
                {
                    chosen = Path.Combine(p, mappedFile);
                    if (!File.Exists(chosen)) chosen = null;
                }

                if (chosen == null && !string.IsNullOrEmpty(title))
                {
                    // normalize by removing non-alphanumeric chars so 'This PC' matches 'This_PC'
                    Func<string, string> normalize = s => new string((s ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
                    var normalized = normalize(title);
                    // 尝试直接匹配文件名（正规化后）
                    chosen = files.FirstOrDefault(f => normalize(Path.GetFileNameWithoutExtension(f)) == normalized)
                             ?? files.FirstOrDefault(f => normalize(Path.GetFileNameWithoutExtension(f)).Contains(normalized))
                             ?? files.FirstOrDefault(f => normalized.Contains(normalize(Path.GetFileNameWithoutExtension(f))));
                }

                if (chosen == null) chosen = files.FirstOrDefault();

                if (chosen != null)
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(chosen, UriKind.Absolute);
                    bi.EndInit();
                    bi.Freeze();
                    iconBorder.Background = new ImageBrush(bi) { Stretch = Stretch.Uniform };
                    System.Diagnostics.Debug.WriteLine("DesktopIcon: loaded icon for '" + title + "' -> " + chosen);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("DesktopIcon TryLoadIcon error: " + ex.Message);
            }
        }

        private void TryLoadIconByFileName(string fileName)
        {
            try
            {
                Border iconBorder = null;
                try { iconBorder = this.IconBorder; } catch { iconBorder = null; }
                if (iconBorder == null) iconBorder = FindVisualChild<Border>(this);
                if (iconBorder == null) return;

                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var searchPaths = new[]
                {
                    Path.GetFullPath(Path.Combine(baseDir, "..", "..", "Icon")),
                    Path.GetFullPath(Path.Combine(baseDir, "Icon")),
                    Path.GetFullPath(Path.Combine(baseDir, "..", "Icon")),
                };
                var p = searchPaths.FirstOrDefault(Directory.Exists);
                if (p == null) return;

                string candidate = Path.Combine(p, fileName);
                if (!File.Exists(candidate))
                {
                    // try with png extension
                    candidate = Path.Combine(p, fileName + ".png");
                }
                if (!File.Exists(candidate)) return;

                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(candidate, UriKind.Absolute);
                bi.EndInit();
                bi.Freeze();
                iconBorder.Background = new ImageBrush(bi) { Stretch = Stretch.Uniform };
                System.Diagnostics.Debug.WriteLine("DesktopIcon: loaded explicit icon file -> " + candidate);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("TryLoadIconByFileName error: " + ex.Message);
            }
        }

        protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);

            if (e.ClickCount == 2 && !_isDragging)
            {
                OpenRequested?.Invoke(this, System.EventArgs.Empty);
                e.Handled = true;
                return;
            }

            _isDragging = false;
            _dragOffsetX = e.GetPosition(this).X;
            _dragOffsetY = e.GetPosition(this).Y;
            _initialLeft = Canvas.GetLeft(this);
            _initialTop = Canvas.GetTop(this);

            if (double.IsNaN(_initialLeft)) _initialLeft = 0;
            if (double.IsNaN(_initialTop)) _initialTop = 0;

            if (CaptureMouse())
            {
                e.Handled = true;
            }
        }

        protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (!IsMouseCaptured) return;

            var parentCanvas = this.Parent as Canvas;
            if (parentCanvas == null) return;

            var mousePos = e.GetPosition(parentCanvas);

            var newLeft = mousePos.X - _dragOffsetX;
            var newTop = mousePos.Y - _dragOffsetY;

            if (!_isDragging)
            {
                if (Math.Abs(newLeft - _initialLeft) < DragThreshold && Math.Abs(newTop - _initialTop) < DragThreshold)
                    return;
                _isDragging = true;
            }

            var maxLeft = Math.Max(0, parentCanvas.ActualWidth - this.ActualWidth);
            var maxTop = Math.Max(0, parentCanvas.ActualHeight - this.ActualHeight);
            newLeft = Math.Max(0, Math.Min(newLeft, maxLeft));
            newTop = Math.Max(0, Math.Min(newTop, maxTop));

            Canvas.SetLeft(this, newLeft);
            Canvas.SetTop(this, newTop);
        }

        protected override void OnMouseLeftButtonUp(System.Windows.Input.MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);

            if (!IsMouseCaptured) return;

            var wasDragging = _isDragging;
            ReleaseMouseCapture();

            if (wasDragging)
            {
                var currentLeft = Canvas.GetLeft(this);
                var currentTop = Canvas.GetTop(this);

                var snappedLeft = Math.Round((currentLeft - SnapOffset) / SnapGrid) * SnapGrid + SnapOffset;
                var snappedTop = Math.Round((currentTop - SnapOffset) / SnapGrid) * SnapGrid + SnapOffset;

                if (this.Parent is Canvas canvas)
                {
                    var maxLeft = Math.Max(0, canvas.ActualWidth - this.ActualWidth);
                    var maxTop = Math.Max(0, canvas.ActualHeight - this.ActualHeight);
                    snappedLeft = Math.Max(0, Math.Min(snappedLeft, maxLeft));
                    snappedTop = Math.Max(0, Math.Min(snappedTop, maxTop));
                }

                Canvas.SetLeft(this, snappedLeft);
                Canvas.SetTop(this, snappedTop);

                e.Handled = true;
            }

            _isDragging = false;
        }

        protected override void OnLostMouseCapture(System.Windows.Input.MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            _isDragging = false;
        }
    }
}