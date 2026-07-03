using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Simulate_Win11
{
    /// <summary>
    /// 资源生成器。
    /// 用于在程序首次运行时自动生成所需的图标和壁纸等资源文件。
    /// 为每个桌面应用生成带有彩色圆形渐变效果的 PNG 图标，
    /// 确保即使原始图标文件丢失也能正常显示。
    /// </summary>
    public static class ResourceGenerator
    {
        /// <summary>
        /// 各应用名称对应的主题色映射。
        /// 用于生成图标时的渐变色和轮廓色。
        /// </summary>
        private static readonly Dictionary<string, Color> IconColors = new Dictionary<string, Color>
        {
            { "此电脑", Color.FromRgb(0x4C, 0x8B, 0xF5) },
            { "回收站", Color.FromRgb(0x4C, 0xAF, 0x50) },
            { "文件管理器", Color.FromRgb(0xFF, 0xC1, 0x07) },
            { "记事本", Color.FromRgb(0x29, 0xB6, 0xF6) },
            { "终端", Color.FromRgb(0x30, 0x30, 0x30) },
            { "浏览器", Color.FromRgb(0xFF, 0x98, 0x00) },
            { "计算器", Color.FromRgb(0x9C, 0x27, 0xB0) },
            { "地图生成器", Color.FromRgb(0x00, 0x96, 0x88) },
            { "迷宫游戏", Color.FromRgb(0xF4, 0x43, 0x36) },
            { "设置", Color.FromRgb(0x60, 0x7D, 0x8B) },
        };

        /// <summary>
        /// 确保所有必需的资源文件和目录存在。
        /// 检查并创建 Icon 目录和 wallpaper 目录，
        /// 为每个应用生成默认图标（如果文件不存在）。
        /// </summary>
        public static void EnsureResourcesExist()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var sourceDir = Path.GetFullPath(Path.Combine(baseDir, "..", ".."));
            EnsureIconFolder(Path.Combine(sourceDir, "Icon"));
            Directory.CreateDirectory(Path.Combine(sourceDir, "wallpaper"));
        }

        /// <summary>
        /// 确保 Icon 目录存在，并为每个配置的应用生成 PNG 图标。
        /// 图标为 48x48 像素的圆形渐变色块，带高光和暗影效果。
        /// 如果图标文件已存在则跳过生成。
        /// </summary>
        /// <param name="iconDir">Icon 目录的完整路径。</param>
        private static void EnsureIconFolder(string iconDir)
        {
            Directory.CreateDirectory(iconDir);

            foreach (var kvp in IconColors)
            {
                var filePath = Path.Combine(iconDir, kvp.Key + ".png");
                if (File.Exists(filePath)) continue;   // 已存在则跳过

                try
                {
                    var size = 48;
                    var half = size / 2;
                    var quarter = size / 4;
                    var threeQuarter = size * 3 / 4;
                    var eighth = size / 8;

                    var pixels = new byte[size * size * 4];
                    var color = kvp.Value;
                    // 计算三种衍生色：高亮色（亮部）、暗色（轮廓）、亮色（顶部高光）
                    var lighter = Color.FromRgb(
                        (byte)Math.Min(255, color.R + 60),
                        (byte)Math.Min(255, color.G + 60),
                        (byte)Math.Min(255, color.B + 60));
                    var darker = Color.FromRgb(
                        (byte)Math.Max(0, color.R - 40),
                        (byte)Math.Max(0, color.G - 40),
                        (byte)Math.Max(0, color.B - 40));
                    var shine = Color.FromRgb(
                        (byte)Math.Min(255, color.R + 100),
                        (byte)Math.Min(255, color.G + 100),
                        (byte)Math.Min(255, color.B + 100));

                    // 逐像素绘制圆形渐变图标
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            var idx = (y * size + x) * 4;
                            var dx = x - half;
                            var dy = y - half;
                            var dist = Math.Sqrt(dx * dx + dy * dy);

                            // 圆形外部：完全透明
                            if (dist > half - 2)
                            {
                                pixels[idx + 0] = 0;
                                pixels[idx + 1] = 0;
                                pixels[idx + 2] = 0;
                                pixels[idx + 3] = 0;
                            }
                            // 圆形边缘：深色描边
                            else if (dist > half - 4)
                            {
                                pixels[idx + 0] = (byte)(darker.B * 0.8);
                                pixels[idx + 1] = (byte)(darker.G * 0.8);
                                pixels[idx + 2] = (byte)(darker.R * 0.8);
                                pixels[idx + 3] = 255;
                            }
                            else
                            {
                                double factor;
                                // 顶部区域：向高光过渡
                                if (y < quarter)
                                {
                                    var t = (double)(y - 0) / quarter;
                                    factor = 0.3 + t * 0.7;
                                    var r = (byte)(color.R + (shine.R - color.R) * (1 - t));
                                    var g = (byte)(color.G + (shine.G - color.G) * (1 - t));
                                    var b = (byte)(color.B + (shine.B - color.B) * (1 - t));
                                    pixels[idx + 0] = b;
                                    pixels[idx + 1] = g;
                                    pixels[idx + 2] = r;
                                    pixels[idx + 3] = 255;
                                    continue;
                                }
                                // 底部区域：向暗色过渡
                                else if (y > threeQuarter)
                                {
                                    factor = 0.3 + (double)(size - y) / quarter * 0.5;
                                }
                                else
                                {
                                    factor = 1.0;
                                }

                                var cr = (byte)(color.R * factor + darker.R * (1 - factor) / 2);
                                var cg = (byte)(color.G * factor + darker.G * (1 - factor) / 2);
                                var cb = (byte)(color.B * factor + darker.B * (1 - factor) / 2);
                                pixels[idx + 0] = cb;
                                pixels[idx + 1] = cg;
                                pixels[idx + 2] = cr;
                                pixels[idx + 3] = 255;
                            }
                        }
                    }

                    // 编码为 PNG 并保存到文件
                    var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
                    using (var fs = new FileStream(filePath, FileMode.Create))
                    {
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(bmp));
                        encoder.Save(fs);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("ResourceGenerator icon error: " + ex.Message);
                }
            }
        }

    }
}
