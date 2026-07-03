using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

namespace Simulate_Win11
{
    /// <summary>
    /// 任务栏按钮信息。
    /// 封装应用窗口在任务栏上显示所需的数据：窗口引用、图标、标题等。
    /// </summary>
    public class TaskbarButtonInfo
    {
        /// <summary>关联的应用窗口。</summary>
        public AppWindow Window { get; set; }

        /// <summary>任务栏上显示的简短名称。</summary>
        public string ShortName { get; set; }

        /// <summary>窗口完整标题。</summary>
        public string Title { get; set; }

        /// <summary>图标文件路径。</summary>
        public string IconFile { get; set; }
    }

    /// <summary>
    /// 图标文件路径到 ImageSource 的转换器。
    /// 用于数据绑定，将图标文件路径字符串转换为可显示的图片源。
    /// </summary>
    public class IconFileToImageConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return MainWindow.LoadIconImage(value as string);
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return null;
        }
    }

    /// <summary>
    /// 主窗口 - 模拟 Windows 11 桌面。
    /// 是整个应用的核心，管理桌面图标、任务栏、应用窗口、开始菜单、
    /// 系统托盘、壁纸设置等所有桌面级功能。
    /// 启动时先显示开机动画（BootScreen），动画结束后加载桌面。
    /// </summary>
    public partial class MainWindow : Window
    {
        private WindowManager _windowManager;
        private string _currentWallpaperPath;
        private readonly ObservableCollection<TaskbarButtonInfo> _taskbarItems = new ObservableCollection<TaskbarButtonInfo>();

        public string CurrentWallpaperPath
        {
            get => _currentWallpaperPath;
            set => _currentWallpaperPath = value;
        }

        public static readonly RoutedCommand ToggleStartMenuCommand = new RoutedCommand();

        public static readonly IValueConverter ShortNameConverter = new TitleToShortNameConverter();

        public MainWindow()
        {
            InitializeComponent();
            StartClock();
            SetupStartButton();
            SetupKeyBindings();
            SetupLoadedEvent();
            ScheduleEnsureIcons();
        }

        /// <summary>启动任务栏时钟，每秒更新一次时间。</summary>
        private void StartClock()
        {
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, e) =>
            {
                ClockTextBlock.Text = DateTime.Now.ToString("HH:mm");
            };
            timer.Start();
        }

        /// <summary>绑定开始按钮点击事件。</summary>
        private void SetupStartButton()
        {
            StartButton.Click += (s, e) => ToggleStartMenu();
        }

        /// <summary>绑定键盘快捷键（Win 键模拟）。</summary>
        private void SetupKeyBindings()
        {
            var cmdBinding = new CommandBinding(ToggleStartMenuCommand, (s, e) => ToggleStartMenu());
            this.CommandBindings.Add(cmdBinding);
        }

        /// <summary>切换开始菜单的弹出与关闭状态。</summary>
        private void ToggleStartMenu()
        {
            if (StartMenuPopup.IsOpen)
            {
                StartMenuPopup.IsOpen = false;
            }
            else
            {
                var btnPos = StartButton.PointToScreen(new Point(0, 0));
                var wPos = this.PointToScreen(new Point(0, 0));
                StartMenuPopup.PlacementTarget = StartButton;
                StartMenuPopup.HorizontalOffset = 0;
                StartMenuPopup.VerticalOffset = -(StartMenuPopup.ActualHeight + 8);
                StartMenuPopup.IsOpen = true;
            }
        }

        /// <summary>
        /// 设置窗口加载和关闭事件。
        /// 加载时：恢复虚拟文件系统、壁纸、窗口管理器、任务栏、开始菜单、桌面图标。
        /// 关闭时：保存图标位置和虚拟文件系统数据。
        /// </summary>
        private void SetupLoadedEvent()
        {
            this.Loaded += (s, e) =>
            {
                AppExtensions.LoadVfsFromDisk();
                TryLoadDefaultWallpaper();
                _windowManager = new WindowManager(DesktopCanvas);
                BindTaskbar();
                PopulateStartMenu();
                SubscribeIconEvents();
                EnsureDesktopIcons();
                RestoreIconPositions();
            };

            this.Closing += (s, e) =>
            {
                SaveIconPositions();
                AppExtensions.SaveVfsToDisk();
            };
        }

        /// <summary>绑定任务栏数据源，关联窗口管理器中的窗口列表。</summary>
        private void BindTaskbar()
        {
            TaskbarWindows.ItemsSource = _taskbarItems;

            SyncTaskbarItems();
            _windowManager.Windows.CollectionChanged += (s, e) => SyncTaskbarItems();
            _windowManager.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(WindowManager.ActiveWindow))
                    SyncTaskbarItems();
            };
        }

        /// <summary>同步任务栏项列表。从窗口管理器获取所有窗口，创建对应的任务栏按钮信息。</summary>
        private void SyncTaskbarItems()
        {
            _taskbarItems.Clear();
            foreach (var aw in _windowManager.Windows)
            {
                var appInfo = AppRegistry.Find(aw.Title);
                _taskbarItems.Add(new TaskbarButtonInfo
                {
                    Window = aw,
                    Title = aw.Title,
                    ShortName = appInfo != null ? appInfo.ShortName :
                        (aw.Title.Length > 2 ? aw.Title.Substring(0, 2) : aw.Title),
                    IconFile = appInfo?.IconFile
                });
            }
        }

        /// <summary>
        /// 从本地文件加载图标图片。
        /// 在 Icon 目录下查找指定文件名的图标，返回冻结的 BitmapImage（可跨线程使用）。
        /// </summary>
        /// <param name="iconFileName">图标文件名（如 "Browser.png"）。</param>
        /// <returns>加载的 ImageSource，失败则返回 null。</returns>
        public static ImageSource LoadIconImage(string iconFileName)
        {
            if (string.IsNullOrEmpty(iconFileName)) return null;
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var iconPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                    baseDir, "..", "..", "Icon", iconFileName));
                if (System.IO.File.Exists(iconPath))
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(iconPath, UriKind.Absolute);
                    bi.EndInit();
                    bi.Freeze();
                    return bi;
                }
            }
            catch { }
            return null;
        }

        /// <summary>加载用户头像图片到开始菜单中。</summary>
        private void LoadAvatar()
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var imgPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                    baseDir, "..", "..", "OtherFile", "开始菜单", UserSettings.AvatarFile));

                if (System.IO.File.Exists(imgPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(imgPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    AvatarBrush.ImageSource = bitmap;
                }
            }
            catch { }
        }

        /// <summary>更新用户信息显示：刷新头像和用户名。</summary>
        public void UpdateUserInfo()
        {
            LoadAvatar();
            if (TxtStartUserName != null)
                TxtStartUserName.Text = UserSettings.UserName;
        }

        /// <summary>
        /// 填充开始菜单内容。
        /// 加载头像、添加快捷应用图标到任务栏固定区域、填充所有应用列表。
        /// </summary>
        private void PopulateStartMenu()
        {
            LoadAvatar();

            foreach (var app in AppRegistry.PinnedApps)
            {
                var iconImage = LoadIconImage(app.IconFile);
                var btn = new Button
                {
                    Width = 34,
                    Height = 34,
                    Margin = new Thickness(2, 0, 2, 0),
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    Tag = app.Name,
                    ToolTip = app.Name,
                    Content = iconImage != null
                        ? new Image { Source = iconImage, Width = 20, Height = 20, Stretch = Stretch.Uniform }
                        : (object)app.ShortName
                };
                btn.Click += StartAppButton_Click;
                TaskbarPinnedIcons.Children.Add(btn);
            }

            foreach (var app in AppRegistry.AllApps)
            {
                StartAllApps.Items.Add(app.Name);
            }
        }

        /// <summary>开始菜单中的应用按钮点击事件。启动对应应用并关闭开始菜单。</summary>
        private void StartAppButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string appName)
            {
                LaunchAppByName(appName);
                StartMenuPopup.IsOpen = false;
            }
        }

        /// <summary>开始菜单中所有应用列表的选择变更事件。启动选中的应用。</summary>
        private void StartAllApps_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StartAllApps.SelectedItem is string appName && !string.IsNullOrEmpty(appName))
            {
                LaunchAppByName(appName);
                StartMenuPopup.IsOpen = false;
                StartAllApps.SelectedIndex = -1;
            }
        }

        /// <summary>
        /// 根据应用名称启动应用。
        /// 创建 AppWindow 并添加到窗口管理器中，对于"设置"应用则打开独立窗口。
        /// </summary>
        /// <param name="appName">应用名称（在 AppRegistry 中注册的名称）。</param>
        /// <param name="filePath">可选的文件路径参数（如记事本打开文件）。</param>
        public void LaunchAppByName(string appName, string filePath = null)
        {
            var app = AppRegistry.Find(appName);
            if (app == null) return;

            if (app.Name == "设置")
            {
                OpenSettingsWindow();
                return;
            }

            var content = app.CreateContent(filePath);
            if (content == null) return;

            var aw = new AppWindow { Title = app.Name };
            aw.SetContent(content);
            aw.Width = app.WindowWidth;
            aw.Height = app.WindowHeight;
            aw.StoredWidth = app.WindowWidth;
            aw.StoredHeight = app.WindowHeight;

            var rnd = new Random();
            var left = 120 + rnd.Next(0, 160);
            var top = 120 + rnd.Next(0, 120);
            _windowManager.AddWindow(aw, left, top);
        }

        /// <summary>
        /// 任务栏窗口按钮点击事件。
        /// 点击已激活窗口则最小化，点击已最小化窗口则还原，否则将窗口置前。
        /// </summary>
        private void TaskbarWindowButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TaskbarButtonInfo info && info.Window != null)
            {
                var aw = info.Window;
                if (_windowManager.ActiveWindow == aw && DesktopCanvas.Children.Contains(aw))
                {
                    _windowManager.MinimizeWindow(aw);
                }
                else if (DesktopCanvas.Children.Contains(aw))
                {
                    _windowManager.BringToFront(aw);
                }
                else
                {
                    _windowManager.RestoreWindow(aw);
                }
            }
        }

        /// <summary>延迟调度桌面图标的确保和位置恢复，避免初始化时机问题。</summary>
        private void ScheduleEnsureIcons()
        {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    EnsureDesktopIcons();
                    RestoreIconPositions();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Dispatcher EnsureDesktopIcons error: " + ex.Message);
                }
            }));
        }

        /// <summary>订阅桌面图标的事件（打开和删除）。</summary>
        private void SubscribeIconEvents()
        {
            foreach (var child in DesktopCanvas.Children)
            {
                if (child is DesktopIcon icon)
                {
                    icon.OpenRequested += DesktopIcon_OpenRequested;
                    icon.DeleteRequested += DesktopIcon_DeleteRequested;
                }
            }
        }

        /// <summary>从文件路径设置桌面壁纸，并持久化到配置文件。</summary>
        /// <param name="filePath">壁纸图片的绝对路径。</param>
        public void SetWallpaperFromFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(filePath, UriKind.Absolute);
                bi.EndInit();
                bi.Freeze();

                var brush = new ImageBrush(bi) { Stretch = Stretch.UniformToFill };
                DesktopCanvas.Background = brush;
                _currentWallpaperPath = filePath;
                PersistWallpaperPath(filePath);
            }
            catch
            {
            }
        }

        /// <summary>持久化壁纸路径到配置文件。</summary>
        private void PersistWallpaperPath(string path)
        {
            try
            {
                var data = DesktopSettingsStore.Load();
                data.WallpaperPath = path;
                DesktopSettingsStore.Save(data);
            }
            catch { }
        }

        /// <summary>桌面图标双击打开事件。启动对应名称的应用。</summary>
        private void DesktopIcon_OpenRequested(object sender, EventArgs e)
        {
            if (sender is DesktopIcon icon)
            {
                LaunchAppByName(icon.Title);
            }
        }

        /// <summary>桌面图标右键删除事件。从画布中移除图标。</summary>
        private void DesktopIcon_DeleteRequested(object sender, EventArgs e)
        {
            if (sender is DesktopIcon icon)
            {
                DesktopCanvas.Children.Remove(icon);
            }
        }

        /// <summary>打开独立的设置窗口。</summary>
        public void OpenSettingsWindow()
        {
            var settings = new SettingsWindow(this);
            settings.ShowDialog();
        }

        /// <summary>
        /// 确保桌面图标存在。
        /// 检查预设的应用图标列表，对于缺失的图标进行创建并添加到桌面画布中。
        /// 图标按顺序排列在桌面左侧，间距 128px。
        /// </summary>
        private void EnsureDesktopIcons()
        {
            var desired = new[]
            {
                "记事本", "终端", "浏览器", "计算器", "地图生成器", "迷宫游戏", "设置"
            };

            double startX = 152;
            double startY = 24;
            double spacingY = 128;

            for (int i = 0; i < desired.Length; i++)
            {
                var title = desired[i];
                var existing = DesktopCanvas.Children.OfType<DesktopIcon>().ToArray();
                bool exists = existing.Any(di => string.Equals(di.Title, title, StringComparison.OrdinalIgnoreCase));
                if (exists) continue;

                try
                {
                    var icon = new DesktopIcon { Title = title };
                    icon.OpenRequested += DesktopIcon_OpenRequested;
                    icon.DeleteRequested += DesktopIcon_DeleteRequested;
                    DesktopCanvas.Children.Add(icon);
                    Canvas.SetLeft(icon, startX);
                    Canvas.SetTop(icon, startY + i * spacingY);
                    Panel.SetZIndex(icon, 100);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("EnsureDesktopIcons error: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// 尝试加载默认壁纸。
        /// 按优先级查找：配置文件中的路径、项目根目录下的 wallpaper 文件、
        /// wallpaper 目录下的第一个图片文件。
        /// </summary>
        private void TryLoadDefaultWallpaper()
        {
            var layout = DesktopSettingsStore.Load();
            if (!string.IsNullOrEmpty(layout.WallpaperPath) && File.Exists(layout.WallpaperPath))
            {
                SetWallpaperFromFile(layout.WallpaperPath);
                return;
            }

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var sourceDir = Path.GetFullPath(Path.Combine(baseDir, "..", ".."));

            var candidates = new[] { "wallpaper.jpg", "wallpaper.png", "wallpaper.jpeg", "wallpaper.bmp" };
            foreach (var c in candidates)
            {
                var p = Path.Combine(sourceDir, c);
                if (File.Exists(p)) { SetWallpaperFromFile(p); return; }
            }

            var wallpaperDir = Path.Combine(sourceDir, "wallpaper");
            if (Directory.Exists(wallpaperDir))
            {
                var validExts = new HashSet<string> { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
                var files = Directory.GetFiles(wallpaperDir)
                    .Where(f => validExts.Contains(Path.GetExtension(f)?.ToLowerInvariant()))
                    .ToArray();
                if (files.Length > 0) SetWallpaperFromFile(files[0]);
            }
        }

        /// <summary>
        /// 保存图标位置到配置文件。
        /// 收集所有桌面图标的位置和元数据，连同壁纸路径和用户设置一起持久化。
        /// </summary>
        private void SaveIconPositions()
        {
            var data = new LayoutData();
            var icons = DesktopCanvas.Children.OfType<DesktopIcon>().ToArray();
            foreach (var icon in icons)
            {
                data.Icons.Add(new IconLayoutData
                {
                    Title = icon.Title,
                    Left = Canvas.GetLeft(icon),
                    Top = Canvas.GetTop(icon),
                    IconFile = icon.IconFile
                });
            }
            data.WallpaperPath = _currentWallpaperPath;
            data.UserName = UserSettings.UserName;
            data.AvatarFile = UserSettings.AvatarFile;
            DesktopSettingsStore.Save(data);
        }

        /// <summary>从配置文件恢复图标位置。根据标题匹配，还原对应的坐标。</summary>
        private void RestoreIconPositions()
        {
            var data = DesktopSettingsStore.Load();
            if (data.Icons.Count == 0) return;

            var icons = DesktopCanvas.Children.OfType<DesktopIcon>().ToArray();
            foreach (var icon in icons)
            {
                var match = data.Icons.FirstOrDefault(
                    d => string.Equals(d.Title, icon.Title, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    if (!double.IsNaN(match.Left)) Canvas.SetLeft(icon, match.Left);
                    if (!double.IsNaN(match.Top)) Canvas.SetTop(icon, match.Top);
                }
            }
        }

        private void CloseAllPopups()
        {
            VolumePopup.IsOpen = false;
            NetworkPopup.IsOpen = false;
            InputPopup.IsOpen = false;
            PowerPopup.IsOpen = false;
        }

        private void ShowPopup(Popup popup, FrameworkElement placementTarget)
        {
            CloseAllPopups();
            popup.PlacementTarget = placementTarget;
            popup.HorizontalOffset = 0;
            popup.VerticalOffset = 0;
            popup.IsOpen = true;
        }

        private void BtnVolume_Click(object sender, RoutedEventArgs e)
        {
            if (VolumePopup.IsOpen)
            {
                VolumePopup.IsOpen = false;
                return;
            }
            ShowPopup(VolumePopup, BtnVolume);
        }

        private void BtnMute_Click(object sender, RoutedEventArgs e)
        {
            if (BtnMute.IsChecked == true)
            {
                VolumeSlider.Value = 0;
            }
            else
            {
                VolumeSlider.Value = 50;
            }
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!this.IsLoaded) return;

            int val = (int)VolumeSlider.Value;
            TxtVolumePercent.Text = val + "%";

            if (val == 0)
            {
                TxtVolumeIcon.Text = "🔇";
                BtnMute.IsChecked = true;
            }
            else if (val < 33)
            {
                TxtVolumeIcon.Text = "🔈";
                BtnMute.IsChecked = false;
            }
            else if (val < 66)
            {
                TxtVolumeIcon.Text = "🔉";
                BtnMute.IsChecked = false;
            }
            else
            {
                TxtVolumeIcon.Text = "🔊";
                BtnMute.IsChecked = false;
            }
        }

        private void BtnNetwork_Click(object sender, RoutedEventArgs e)
        {
            if (NetworkPopup.IsOpen)
            {
                NetworkPopup.IsOpen = false;
                return;
            }
            ShowPopup(NetworkPopup, BtnNetwork);
        }

        private void BtnWifiToggle_Click(object sender, RoutedEventArgs e)
        {
            if (BtnWifiToggle.IsChecked == true)
            {
                NetworkManager.IsConnected = true;
                TxtWifiStatus.Text = "Wi-Fi";
                TxtWifiDetail.Text = "已连接";
            }
            else
            {
                NetworkManager.IsConnected = false;
                TxtWifiStatus.Text = "Wi-Fi 已关闭";
                TxtWifiDetail.Text = "点击打开";
            }
        }

        private void BtnInputMethod_Click(object sender, RoutedEventArgs e)
        {
            if (InputPopup.IsOpen)
            {
                InputPopup.IsOpen = false;
                return;
            }
            ShowPopup(InputPopup, BtnInputMethod);
        }

        private void BtnPower_Click(object sender, RoutedEventArgs e)
        {
            StartMenuPopup.IsOpen = false;
            if (PowerPopup.IsOpen)
            {
                PowerPopup.IsOpen = false;
                return;
            }
            ShowPopup(PowerPopup, StartButton);
        }

        private void BtnSleep_Click(object sender, RoutedEventArgs e)
        {
            PowerPopup.IsOpen = false;

            var dlg = new ConfirmationDialog("睡眠", "确定要让系统进入睡眠模式吗？\n点击屏幕任意位置可唤醒。", "确定休眠");
            dlg.Owner = this;
            dlg.ShowDialog();

            if (dlg.Confirmed)
            {
                SleepOverlay.Visibility = Visibility.Visible;
            }
        }

        private void SleepOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            SleepOverlay.Visibility = Visibility.Collapsed;
        }

        private void BtnRestart_Click(object sender, RoutedEventArgs e)
        {
            PowerPopup.IsOpen = false;

            var dlg = new ConfirmationDialog("重新启动", "确定要重新启动系统吗？\n未保存的工作将丢失。", "重新启动");
            dlg.Owner = this;
            dlg.ShowDialog();

            if (dlg.Confirmed)
            {
                try
                {
                    var exePath = System.Reflection.Assembly.GetEntryAssembly().Location;
                    System.Diagnostics.Process.Start(exePath);
                }
                catch { }
                Application.Current.Shutdown();
            }
        }

        private void BtnShutdown_Click(object sender, RoutedEventArgs e)
        {
            PowerPopup.IsOpen = false;

            var dlg = new ConfirmationDialog("关机", "确定要关闭系统吗？\n未保存的工作将丢失。", "关机");
            dlg.Owner = this;
            dlg.ShowDialog();

            if (dlg.Confirmed)
            {
                Application.Current.Shutdown();
            }
        }
    }

    public class TitleToShortNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            var title = value as string;
            if (string.IsNullOrEmpty(title)) return "?";

            var appInfo = AppRegistry.Find(title);
            if (appInfo != null) return appInfo.ShortName;

            return title.Length > 2 ? title.Substring(0, 2) : title;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class BoolToSwitchBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool isChecked && isChecked)
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF4C8BF5"));
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF3A3A3E"));
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
