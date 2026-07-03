using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Simulate_Win11
{
    /// <summary>
    /// 设置窗口。
    /// 提供用户修改头像、用户名和桌面壁纸的功能。
    /// 头像从 "/OtherFile/开始菜单/" 目录加载，壁纸从 "wallpaper" 目录加载。
    /// 支持预览所选头像和壁纸，点击应用/确定时持久化设置并刷新主窗口。
    /// 点击取消时恢复修改前的原始设置。
    /// </summary>
    public partial class SettingsWindow : Window
    {
        /// <summary>主窗口引用，用于应用设置后刷新界面。</summary>
        private readonly MainWindow _mainWindow;

        /// <summary>所有可用的壁纸文件路径列表。</summary>
        private readonly List<string> _wallpaperFiles = new List<string>();

        /// <summary>所有可用的头像文件路径列表。</summary>
        private readonly List<string> _avatarFiles = new List<string>();

        /// <summary>当前在列表框中选中的壁纸路径。</summary>
        private string _selectedWallpaper;

        /// <summary>当前在列表框中选中的头像文件名。</summary>
        private string _selectedAvatarFile;

        /// <summary>打开设置窗口时的原始用户名，用于取消时恢复。</summary>
        private string _originalUserName;

        /// <summary>打开设置窗口时的原始头像文件，用于取消时恢复。</summary>
        private string _originalAvatarFile;

        /// <summary>
        /// 创建设置窗口。
        /// 初始化用户信息，加载头像和壁纸列表。
        /// </summary>
        /// <param name="mainWindow">主窗口实例，用于同步设置。</param>
        public SettingsWindow(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            Owner = mainWindow;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            // 保存原始值以便取消时恢复
            _originalUserName = UserSettings.UserName;
            _originalAvatarFile = UserSettings.AvatarFile;
            _selectedAvatarFile = UserSettings.AvatarFile;

            TxtUserName.Text = UserSettings.UserName;
            LoadAvatars();
            LoadWallpapers();
        }

        /// <summary>
        /// 标题栏鼠标拖动事件，支持拖拽窗口移动。
        /// </summary>
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
                DragMove();
        }

        /// <summary>
        /// 从 "/OtherFile/开始菜单/" 目录加载所有图片作为头像候选项。
        /// 自动选中当前使用的头像，并设置预览。
        /// </summary>
        private void LoadAvatars()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var avatarDir = Path.GetFullPath(Path.Combine(
                baseDir, "..", "..", "OtherFile", "开始菜单"));

            if (!Directory.Exists(avatarDir)) return;

            var validExts = new HashSet<string> { ".jpg", ".jpeg", ".png", ".bmp" };
            var files = Directory.GetFiles(avatarDir)
                .Where(f => validExts.Contains(Path.GetExtension(f)?.ToLowerInvariant()))
                .OrderBy(f => Path.GetFileName(f));

            var bitmaps = new List<BitmapImage>();
            foreach (var f in files)
            {
                _avatarFiles.Add(f);
                try
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(f, UriKind.Absolute);
                    bi.DecodePixelWidth = 56;   // 缩小加载以提升性能
                    bi.EndInit();
                    bi.Freeze();
                    bitmaps.Add(bi);
                }
                catch
                {
                    bitmaps.Add(null);
                }
            }

            AvatarListBox.ItemsSource = bitmaps;

            // 选中当前使用的头像
            int currentIndex = _avatarFiles.FindIndex(f =>
                string.Equals(Path.GetFileName(f), UserSettings.AvatarFile,
                    StringComparison.OrdinalIgnoreCase));
            if (currentIndex >= 0)
            {
                AvatarListBox.SelectedIndex = currentIndex;
            }
        }

        /// <summary>
        /// 头像列表选择变更事件。
        /// 更新选中的头像文件并刷新右侧预览图。
        /// </summary>
        private void AvatarListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AvatarListBox.SelectedIndex < 0) return;
            _selectedAvatarFile = Path.GetFileName(_avatarFiles[AvatarListBox.SelectedIndex]);

            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(_avatarFiles[AvatarListBox.SelectedIndex], UriKind.Absolute);
                bi.DecodePixelWidth = 64;
                bi.EndInit();
                bi.Freeze();
                AvatarPreview.Fill = new ImageBrush(bi) { Stretch = Stretch.UniformToFill };
            }
            catch { }
        }

        /// <summary>
        /// 用户名文本变更事件（实际处理在应用时完成）。
        /// </summary>
        private void TxtUserName_TextChanged(object sender, TextChangedEventArgs e)
        {
            // handled on apply
        }

        /// <summary>
        /// 从 "wallpaper" 目录加载所有图片作为壁纸候选项。
        /// 搜索多个可能的目录路径，按文件名排序。
        /// </summary>
        private void LoadWallpapers()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var searchDirs = new[]
            {
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "wallpaper")),
                Path.GetFullPath(Path.Combine(baseDir, "wallpaper")),
                Path.GetFullPath(Path.Combine(baseDir, "..", "wallpaper")),
            };

            var validExts = new HashSet<string> { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };

            foreach (var dir in searchDirs)
            {
                if (!Directory.Exists(dir)) continue;
                var files = Directory.GetFiles(dir)
                    .Where(f => validExts.Contains(Path.GetExtension(f)?.ToLowerInvariant()))
                    .OrderBy(f => Path.GetFileName(f));
                foreach (var f in files)
                {
                    if (!_wallpaperFiles.Contains(f))
                        _wallpaperFiles.Add(f);
                }
            }

            if (_wallpaperFiles.Count == 0)
            {
                TxtNoWallpaper.Visibility = Visibility.Visible;
                WallpaperListBox.Visibility = Visibility.Collapsed;
            }
            else
            {
                WallpaperListBox.ItemsSource = _wallpaperFiles.Select(f => Path.GetFileName(f)).ToList();
            }
        }

        /// <summary>
        /// 壁纸列表选择变更事件。
        /// 更新选中的壁纸路径并刷新预览图。
        /// </summary>
        private void WallpaperListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WallpaperListBox.SelectedIndex < 0) return;
            _selectedWallpaper = _wallpaperFiles[WallpaperListBox.SelectedIndex];

            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(_selectedWallpaper, UriKind.Absolute);
                bi.DecodePixelWidth = 280;
                bi.EndInit();
                bi.Freeze();
                PreviewImage.Source = bi;
            }
            catch
            {
                PreviewImage.Source = null;
            }
        }

        /// <summary>
        /// 应用当前所有设置变更。
        /// 持久化用户名、头像、壁纸到 UserSettings 和主窗口。
        /// </summary>
        private void ApplySettings()
        {
            // 应用用户名
            string newName = TxtUserName.Text?.Trim();
            if (!string.IsNullOrEmpty(newName))
                UserSettings.UserName = newName;

            // 应用头像
            if (!string.IsNullOrEmpty(_selectedAvatarFile))
                UserSettings.AvatarFile = _selectedAvatarFile;

            // 刷新主窗口的用户信息显示
            _mainWindow.UpdateUserInfo();

            // 应用壁纸
            if (!string.IsNullOrEmpty(_selectedWallpaper))
            {
                _mainWindow.SetWallpaperFromFile(_selectedWallpaper);
                _mainWindow.CurrentWallpaperPath = _selectedWallpaper;
            }
        }

        /// <summary>
        /// "应用"按钮：应用设置但不关闭窗口。
        /// </summary>
        private void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            ApplySettings();
        }

        /// <summary>
        /// "确定"按钮：应用设置并关闭窗口。
        /// </summary>
        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            ApplySettings();
            Close();
        }

        /// <summary>
        /// "取消"按钮：恢复原始设置并关闭窗口。
        /// </summary>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            // 恢复原始用户名和头像
            UserSettings.UserName = _originalUserName;
            UserSettings.AvatarFile = _originalAvatarFile;
            _mainWindow.UpdateUserInfo();
            Close();
        }
    }
}
