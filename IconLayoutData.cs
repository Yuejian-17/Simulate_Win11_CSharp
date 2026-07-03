using System;

namespace Simulate_Win11
{
    /// <summary>
    /// 桌面图标的布局数据模型。
    /// 用于序列化和反序列化桌面上每个图标的位置和属性信息，
    /// 实现桌面布局的持久化存储。
    /// </summary>
    [Serializable]
    public class IconLayoutData
    {
        /// <summary>
        /// 图标的标题/显示名称。
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// 图标在桌面画布上的 X 坐标（水平位置）。
        /// </summary>
        public double Left { get; set; }

        /// <summary>
        /// 图标在桌面画布上的 Y 坐标（垂直位置）。
        /// </summary>
        public double Top { get; set; }

        /// <summary>
        /// 图标使用的图片文件名（如 "记事本.png"）。
        /// </summary>
        public string IconFile { get; set; }

        /// <summary>
        /// 桌面壁纸的文件路径。
        /// 注意：此属性已迁移到 LayoutData 级别，此处保留以兼容旧版数据格式。
        /// </summary>
        public string WallpaperPath { get; set; }
    }
}