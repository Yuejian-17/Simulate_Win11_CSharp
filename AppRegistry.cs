using System;
using System.Collections.Generic;
using System.Windows;

namespace Simulate_Win11
{
    /// <summary>
    /// 应用程序信息模型。
    /// 描述一个可启动的桌面应用的元数据，包括名称、图标、窗口尺寸，
    /// 以及创建应用内容的工厂方法。
    /// </summary>
    public class AppInfo
    {
        /// <summary>应用的全称（如 "记事本"、"终端"）。</summary>
        public string Name { get; set; }

        /// <summary>应用的短名称/简称，用于任务栏按钮显示（如 "记"、"终"）。</summary>
        public string ShortName { get; set; }

        /// <summary>应用的图标文件名（相对于 Icon 目录）。</summary>
        public string IconFile { get; set; }

        /// <summary>窗口默认宽度（像素），默认 800。</summary>
        public int WindowWidth { get; set; } = 800;

        /// <summary>窗口默认高度（像素），默认 600。</summary>
        public int WindowHeight { get; set; } = 600;

        /// <summary>
        /// 创建应用的 UI 内容控件。
        /// 根据应用名称创建对应的 UserControl 实例，并可选地传入文件路径。
        /// </summary>
        /// <param name="filePath">可选的文件路径，用于记事本等需要打开文件的应用。</param>
        /// <returns>应用的 UI 控件，若名称为未知则返回 null。</returns>
        public UIElement CreateContent(string filePath = null)
        {
            switch ((Name ?? string.Empty).Trim())
            {
                case "记事本":
                    var notepad = new NotepadApp();
                    if (!string.IsNullOrEmpty(filePath))
                        notepad.OpenFilePath(filePath);
                    return notepad;
                case "终端": return new TerminalApp();
                case "浏览器": return new BrowserApp();
                case "计算器": return new CalculatorApp();
                case "地图生成器": return new MapGeneratorApp();
                case "迷宫游戏": return new MazeGameApp();
                case "This PC":
                    var explorerPC = new FileExplorer();
                    explorerPC.Load(App.VirtualFileSystem);
                    return explorerPC;
                case "Documents":
                    App.VirtualFileSystem.CreateFolder("/Documents");
                    var explorerDocs = new FileExplorer();
                    explorerDocs.Load(App.VirtualFileSystem);
                    explorerDocs.NavigateToFolder("/Documents");
                    return explorerDocs;
                case "Recycle Bin": return new RecycleBinApp();
                default: return null;
            }
        }
    }

    /// <summary>
    /// 应用程序注册表。
    /// 维护系统中所有可用的应用程序列表，以及任务栏上固定显示的应用程序列表。
    /// 提供按名称查找应用的功能。
    /// </summary>
    public static class AppRegistry
    {
        /// <summary>
        /// 系统中所有应用程序的完整列表。
        /// 包括桌面快捷方式应用和系统应用（此电脑、回收站、文档）。
        /// </summary>
        public static readonly List<AppInfo> AllApps = new List<AppInfo>
        {
            new AppInfo { Name = "记事本", ShortName = "记", IconFile = "记事本.png", WindowWidth = 800, WindowHeight = 600 },
            new AppInfo { Name = "终端", ShortName = "终", IconFile = "终端.png", WindowWidth = 800, WindowHeight = 600 },
            new AppInfo { Name = "浏览器", ShortName = "浏", IconFile = "浏览器.png", WindowWidth = 800, WindowHeight = 600 },
            new AppInfo { Name = "计算器", ShortName = "算", IconFile = "计算器.png", WindowWidth = 400, WindowHeight = 600 },
            new AppInfo { Name = "地图生成器", ShortName = "图", IconFile = "地图生成器.png", WindowWidth = 800, WindowHeight = 600 },
            new AppInfo { Name = "迷宫游戏", ShortName = "迷", IconFile = "迷宫游戏.png", WindowWidth = 800, WindowHeight = 600 },
            new AppInfo { Name = "设置", ShortName = "设", IconFile = "设置.png", WindowWidth = 420, WindowHeight = 420 },
            new AppInfo { Name = "This PC", ShortName = "PC", IconFile = "此电脑.png", WindowWidth = 900, WindowHeight = 600 },
            new AppInfo { Name = "Recycle Bin", ShortName = "回", IconFile = "回收站.png", WindowWidth = 600, WindowHeight = 400 },
            new AppInfo { Name = "Documents", ShortName = "文", IconFile = "文件管理器.png", WindowWidth = 900, WindowHeight = 600 },
        };

        /// <summary>
        /// 默认固定在任务栏上的应用列表。
        /// 包括：记事本、终端、计算器、设置。
        /// </summary>
        public static readonly List<AppInfo> PinnedApps = new List<AppInfo>
        {
            Find("记事本"),
            Find("终端"),
            Find("计算器"),
            Find("设置"),
        }.FindAll(a => a != null);

        /// <summary>
        /// 按应用名称查找 AppInfo（不区分大小写）。
        /// </summary>
        /// <param name="name">应用名称。</param>
        /// <returns>找到的 AppInfo，未找到则返回 null。</returns>
        public static AppInfo Find(string name)
        {
            return AllApps.Find(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// 按应用的短名称查找 AppInfo（不区分大小写）。
        /// </summary>
        /// <param name="shortName">短名称（如 "记"）。</param>
        /// <returns>找到的 AppInfo，未找到则返回 null。</returns>
        public static AppInfo FindByShortName(string shortName)
        {
            return AllApps.Find(a => string.Equals(a.ShortName, shortName, StringComparison.OrdinalIgnoreCase));
        }
    }
}