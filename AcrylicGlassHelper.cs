using System;
using System.Windows.Media;
using Microsoft.Win32;

namespace Simulate_Win11
{
    /// <summary>
    /// Windows 11 亚克力/毛玻璃效果主题辅助类。
    /// 通过读取系统注册表检测当前 Windows 主题（深色/浅色），
    /// 并提供统一的文本颜色、背景颜色和画刷资源，
    /// 确保所有窗口组件保持一致的视觉风格。
    /// </summary>
    public static class AcrylicGlassHelper
    {
        /// <summary>缓存系统主题检测结果，避免重复读取注册表。</summary>
        private static bool? _isDarkTheme;

        /// <summary>
        /// 获取当前系统是否使用深色主题。
        /// 通过读取注册表键 "AppsUseLightTheme" 判断，
        /// 若注册表读取失败则默认认为是深色主题。
        /// </summary>
        public static bool IsDarkTheme
        {
            get
            {
                if (!_isDarkTheme.HasValue)
                    _isDarkTheme = ReadSystemTheme();
                return _isDarkTheme.Value;
            }
        }

        /// <summary>
        /// 从 Windows 注册表中读取主题设置。
        /// 路径：HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize
        /// 键值：AppsUseLightTheme（0 = 深色，非0 = 浅色）
        /// </summary>
        /// <returns>true 表示深色主题，false 表示浅色主题。</returns>
        private static bool ReadSystemTheme()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var value = key?.GetValue("AppsUseLightTheme");
                    if (value is int intVal)
                        return intVal == 0;
                }
            }
            catch { }
            return true;
        }

        /// <summary>Windows 11 强调色（蓝色系）。</summary>
        public static readonly Color AccentColor = Color.FromRgb(0x4C, 0x8B, 0xF5);

        /// <summary>
        /// 主文本颜色画刷（已冻结，可跨线程使用）。
        /// 深色主题下为浅灰色 (#E6E6E6)，浅色主题下为深灰色 (#1A1A1A)。
        /// </summary>
        public static Brush TextBrush
        {
            get
            {
                var c = IsDarkTheme ? Color.FromRgb(0xE6, 0xE6, 0xE6) : Color.FromRgb(0x1A, 0x1A, 0x1A);
                var b = new SolidColorBrush(c);
                b.Freeze();
                return b;
            }
        }

        /// <summary>
        /// 次要文本颜色画刷（已冻结，可跨线程使用）。
        /// 深色主题下为灰色 (#999999)，浅色主题下为灰色 (#666666)。
        /// 用于状态栏、提示文字等次要信息。
        /// </summary>
        public static Brush SubTextBrush
        {
            get
            {
                var c = IsDarkTheme ? Color.FromRgb(0x99, 0x99, 0x99) : Color.FromRgb(0x66, 0x66, 0x66);
                var b = new SolidColorBrush(c);
                b.Freeze();
                return b;
            }
        }

        /// <summary>主文本颜色（Color 类型）。</summary>
        public static Color TextColor => IsDarkTheme
            ? Color.FromRgb(0xE6, 0xE6, 0xE6)
            : Color.FromRgb(0x1A, 0x1A, 0x1A);

        /// <summary>次要文本颜色（Color 类型）。</summary>
        public static Color SubTextColor => IsDarkTheme
            ? Color.FromRgb(0x99, 0x99, 0x99)
            : Color.FromRgb(0x66, 0x66, 0x66);

        /// <summary>内容区域背景色。根据主题返回对应的半透明色。</summary>
        public static Color ContentBgColor => IsDarkTheme
            ? Color.FromArgb(0xEE, 0x0D, 0x0D, 0x14)
            : Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF);

        /// <summary>表面/卡片背景色。用于次要区域的背景。</summary>
        public static Color SurfaceColor => IsDarkTheme
            ? Color.FromArgb(0xE0, 0x1A, 0x1A, 0x24)
            : Color.FromArgb(0xE0, 0xF5, 0xF5, 0xFA);

        /// <summary>标题栏背景色。</summary>
        public static Color TitleBarColor => IsDarkTheme
            ? Color.FromArgb(0xF0, 0x24, 0x24, 0x2E)
            : Color.FromArgb(0xF0, 0xE8, 0xE8, 0xEE);

        /// <summary>
        /// 内容区域背景画刷（已冻结，可跨线程使用）。
        /// 用于应用程序窗口的内容区域。
        /// </summary>
        public static Brush ContentBackground
        {
            get
            {
                var b = new SolidColorBrush(ContentBgColor);
                b.Freeze();
                return b;
            }
        }
    }
}