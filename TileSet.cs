using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Simulate_Win11
{
    /// <summary>
    /// 单个瓦片图像的数据模型。
    /// 用于 Wave Function Collapse 算法，表示一种地图方块的纹理。
    /// </summary>
    public class TileImage
    {
        /// <summary>
        /// 瓦片的唯一标识符。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 瓦片的位图图像（裁剪为正方形后的纹理）。
        /// </summary>
        public BitmapSource Image { get; set; }

        /// <summary>
        /// 瓦片的权重，影响 WFC 算法中随机选择的概率。
        /// 权重越高，该瓦片被选中的概率越大。
        /// </summary>
        public float Weight { get; set; }
    }

    /// <summary>
    /// 瓦片集数据模型。
    /// 包含地图生成所需的所有瓦片图像及其邻接规则。
    /// 由 TileSetLoader 从文件夹中加载，供 WaveFunctionCollapse 使用。
    /// </summary>
    public class TileSet
    {
        /// <summary>
        /// 所有瓦片图像的列表。
        /// </summary>
        public List<TileImage> Tiles { get; set; } = new List<TileImage>();

        /// <summary>
        /// 邻接规则数组。
        /// 数组索引对应瓦片 ID，值为该瓦片在四个方向上允许相邻的瓦片 ID 集合。
        /// 若为 null，则表示允许任意瓦片相邻。
        /// </summary>
        public Dictionary<Direction, HashSet<int>>[] Adjacency { get; set; }

        /// <summary>
        /// 瓦片的像素尺寸（正方形边长）。
        /// </summary>
        public int TileSize { get; set; }

        /// <summary>
        /// 瓦片集的来源文件夹名称。
        /// </summary>
        public string SourceFileName { get; set; }
    }
}