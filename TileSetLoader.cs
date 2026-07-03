using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Simulate_Win11
{
    /// <summary>
    /// 瓦片集加载器。
    /// 负责从文件夹加载瓦片图片、分析边缘匹配度、生成 WFC 算法所需的邻接规则。
    /// 
    /// 支持两种模式：
    /// 1. 地图瓦片模式：如果文件按 "Tile0.png, Tile1.png..." 命名且数量在 4-10 之间，
    ///    使用预定义的硬编码邻接规则（针对地图瓦片集优化）。
    /// 2. 通用模式：通过比较相邻瓦片的边缘像素差异自动生成邻接规则。
    ///    如果边缘平均色差小于容差阈值，则认为两个瓦片可以相邻。
    /// </summary>
    public static class TileSetLoader
    {
        /// <summary>边缘采样点数。从瓦片边缘等距采样此数量的像素进行比较。</summary>
        private const int EdgeSampleCount = 7;

        /// <summary>边缘匹配容差。两个瓦片边缘的平均像素差小于此值则认为可以相邻。</summary>
        private const int EdgeTolerance = 30;

        /// <summary>
        /// 原始导入瓦片数据。
        /// 包含像素字节数组和原始尺寸，用于后续裁剪和归一化处理。
        /// </summary>
        public class RawImportTile
        {
            /// <summary>BGRA 格式的像素数据。</summary>
            public byte[] Data { get; set; }

            /// <summary>原始图片宽度。</summary>
            public int OrigWidth { get; set; }

            /// <summary>原始图片高度。</summary>
            public int OrigHeight { get; set; }
        }

        /// <summary>
        /// 从文件夹加载瓦片图片集。
        /// 按文件名中的数字自然排序，统一裁剪为正方形，自动生成邻接规则。
        /// </summary>
        /// <param name="folderPath">包含瓦片图片的文件夹路径。</param>
        /// <returns>包含瓦片图像和邻接规则的 TileSet 对象。</returns>
        public static TileSet LoadFromFolder(string folderPath)
        {
            if (!Directory.Exists(folderPath))
                throw new DirectoryNotFoundException("瓦片文件夹不存在: " + folderPath);

            var validExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".bmp" };
            var files = Directory.GetFiles(folderPath)
                .Where(f => validExts.Contains(Path.GetExtension(f)))
                .OrderBy(f => NaturalNumericKey(f))
                .ToArray();

            if (files.Length == 0)
                throw new InvalidOperationException("文件夹中没有找到图片文件");

            var rawTiles = new List<RawTile>();
            int tileSize = 0;

            // 逐文件加载、解码、裁剪为正方形
            for (int i = 0; i < files.Length; i++)
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(files[i], UriKind.Absolute);
                bitmap.EndInit();

                if (i == 0)
                {
                    tileSize = Math.Min(bitmap.PixelWidth, bitmap.PixelHeight);
                    if (tileSize < 8)
                        throw new InvalidOperationException("瓦片尺寸过小 (最小 8px)");
                }
                else
                {
                    int thisSize = Math.Min(bitmap.PixelWidth, bitmap.PixelHeight);
                    if (thisSize != tileSize)
                        throw new InvalidOperationException(
                            string.Format("瓦片尺寸不一致: {0} 是 {1}px，期望 {2}px",
                                Path.GetFileName(files[i]), thisSize, tileSize));
                }

                var bytes = BitmapSourceToBytes(bitmap);
                var cropped = CropToSquare(bytes, tileSize, bitmap.PixelWidth, bitmap.PixelHeight);
                rawTiles.Add(new RawTile { Data = cropped, Size = tileSize });
            }

            // 检查是否为地图瓦片模式（使用预定义硬编码邻接规则）
            bool usePredefined = IsMapTilePattern(files, rawTiles.Count);
            var adjacency = usePredefined ? GetHardcodedAdjacency(rawTiles.Count) : null;

            return BuildTileSet(rawTiles, tileSize, Path.GetFileName(folderPath), adjacency);
        }

        /// <summary>
        /// 生成自然排序键：提取文件名中的数字部分并补零，
        /// 使 "Tile2.png" 排在 "Tile10.png" 之前。
        /// </summary>
        private static string NaturalNumericKey(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var digits = new string(name.Where(char.IsDigit).ToArray());
            if (digits.Length > 0 && int.TryParse(digits, out int num))
                return num.ToString("D8");
            return name;
        }

        /// <summary>
        /// 检查文件列表是否符合地图瓦片命名模式（Tile0, Tile1, ...）。
        /// 符合模式且数量 >= 4 时使用硬编码邻接规则。
        /// </summary>
        private static bool IsMapTilePattern(string[] files, int count)
        {
            if (count < 4) return false;
            for (int i = 0; i < count; i++)
            {
                var name = Path.GetFileNameWithoutExtension(files[i]);
                if (!name.StartsWith("Tile", StringComparison.OrdinalIgnoreCase))
                    return false;
                if (!int.TryParse(name.Substring(4), out int n) || n != i)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 从原始瓦片数据列表加载瓦片集。
        /// 适用于从程序内部传入而非文件系统的场景。
        /// </summary>
        /// <param name="rawImports">原始瓦片数据列表。</param>
        /// <param name="tileSize">目标正方形瓦片尺寸。</param>
        /// <returns>构建好的 TileSet。</returns>
        public static TileSet LoadFromRawTiles(List<RawImportTile> rawImports, int tileSize)
        {
            if (rawImports == null || rawImports.Count == 0)
                throw new InvalidOperationException("没有提供瓦片数据");

            var rawTiles = new List<RawTile>();
            foreach (var imp in rawImports)
            {
                var cropped = CropToSquare(imp.Data, tileSize, imp.OrigWidth, imp.OrigHeight);
                rawTiles.Add(new RawTile { Data = cropped, Size = tileSize });
            }

            return BuildTileSet(rawTiles, tileSize, "导入瓦片");
        }

        /// <summary>
        /// 将非正方形的像素数据裁剪为指定尺寸的正方形。
        /// 裁剪起点为 (0, 0)，如果源图小于目标尺寸则不足部分为透明（默认零值）。
        /// </summary>
        /// <param name="srcBytes">源像素数据（BGRA 格式）。</param>
        /// <param name="targetSize">目标正方形边长。</param>
        /// <param name="srcWidth">源图宽度。</param>
        /// <param name="srcHeight">源图高度。</param>
        /// <returns>裁剪后的正方形像素数据。</returns>
        private static byte[] CropToSquare(byte[] srcBytes, int targetSize, int srcWidth, int srcHeight)
        {
            var cropped = new byte[targetSize * targetSize * 4];
            int srcStride = srcWidth * 4;
            int copyWidth = Math.Min(srcWidth, targetSize);
            int copyHeight = Math.Min(srcHeight, targetSize);
            for (int y = 0; y < copyHeight; y++)
            {
                int srcOffset = y * srcStride;
                int dstOffset = y * targetSize * 4;
                Array.Copy(srcBytes, srcOffset, cropped, dstOffset, copyWidth * 4);
            }
            return cropped;
        }

        /// <summary>
        /// 构建 TileSet 对象：创建 BitmapSource、生成或使用预定义邻接规则。
        /// 在自动模式下会对瓦片进行去重处理。
        /// </summary>
        /// <param name="rawTiles">原始瓦片数据列表。</param>
        /// <param name="tileSize">瓦片尺寸。</param>
        /// <param name="sourceName">来源名称（用于显示）。</param>
        /// <param name="predefinedAdjacency">预定义的邻接规则，为 null 时自动生成。</param>
        /// <returns>构建好的 TileSet。</returns>
        private static TileSet BuildTileSet(List<RawTile> rawTiles, int tileSize, string sourceName,
            Dictionary<Direction, HashSet<int>>[] predefinedAdjacency = null)
        {
            List<RawTile> sourceTiles;
            if (predefinedAdjacency != null)
            {
                // 硬编码模式：不移除重复瓦片（因为规则是基于 ID 的）
                sourceTiles = rawTiles;
            }
            else
            {
                // 自动模式：移除完全相同的瓦片以避免冗余
                sourceTiles = DeduplicateTiles(rawTiles, tileSize);
            }

            // 将 RawTile 转换为 TileImage（包含 WPF BitmapSource）
            var tiles = new List<TileImage>();
            for (int i = 0; i < sourceTiles.Count; i++)
            {
                var tileBmp = CreateBitmapSource(sourceTiles[i].Data, tileSize);
                tiles.Add(new TileImage
                {
                    Id = i,
                    Image = tileBmp,
                    Weight = 1f
                });
            }

            var adjacency = predefinedAdjacency ?? GenerateAdjacencyRules(sourceTiles, tileSize);

            var result = new TileSet
            {
                Adjacency = adjacency,
                TileSize = tileSize,
                SourceFileName = sourceName
            };
            result.Tiles.AddRange(tiles);
            return result;
        }

        /// <summary>
        /// 将 BitmapSource 转换为 BGRA 字节数组。
        /// 每个像素 4 字节：B, G, R, A。
        /// </summary>
        private static byte[] BitmapSourceToBytes(BitmapSource bitmap)
        {
            int width = bitmap.PixelWidth;
            int height = bitmap.PixelHeight;
            int stride = width * 4;
            var bytes = new byte[height * stride];
            bitmap.CopyPixels(bytes, stride, 0);
            return bytes;
        }

        /// <summary>
        /// 从瓦片像素数据创建 BitmapSource。
        /// 创建后 Freeze 以便跨线程使用。
        /// </summary>
        private static BitmapSource CreateBitmapSource(byte[] tileData, int tileSize)
        {
            int stride = tileSize * 4;
            var bmp = BitmapSource.Create(tileSize, tileSize, 96, 96, PixelFormats.Bgra32, null, tileData, stride);
            bmp.Freeze();
            return bmp;
        }

        /// <summary>
        /// 去除完全相同的重复瓦片。
        /// 通过计算像素数据的哈希签名判断重复。
        /// </summary>
        /// <returns>去重后的瓦片列表。</returns>
        private static List<RawTile> DeduplicateTiles(List<RawTile> rawTiles, int tileSize)
        {
            var unique = new List<RawTile>();
            var signatures = new Dictionary<string, int>();

            foreach (var tile in rawTiles)
            {
                string sig = ComputeTileSignature(tile.Data);
                if (!signatures.ContainsKey(sig))
                {
                    signatures[sig] = unique.Count;
                    unique.Add(tile);
                }
            }

            return unique;
        }

        /// <summary>
        /// 计算瓦片像素数据的哈希签名。
        /// 对每 4 个字节（一个像素）累加哈希值，忽略 Alpha 通道。
        /// </summary>
        private static string ComputeTileSignature(byte[] data)
        {
            int hash = 0;
            for (int i = 0; i < data.Length; i += 4)
            {
                hash = unchecked(hash * 31 + data[i] + data[i + 1] + data[i + 2]);
            }
            return hash.ToString("X8");
        }

        /// <summary>
        /// 自动生成瓦片邻接规则。
        /// 比较每对瓦片的相邻边缘：
        /// - 检查瓦片 A 的 East 边缘与瓦片 B 的 West 边缘
        /// - 检查瓦片 A 的 South 边缘与瓦片 B 的 North 边缘
        /// 如果边缘像素平均差异小于容差，则允许相邻。
        /// 对于没有任何匹配的方向，使用全连接规则（允许连接所有瓦片）。
        /// </summary>
        /// <param name="tiles">瓦片列表。</param>
        /// <param name="tileSize">瓦片尺寸。</param>
        /// <returns>邻接规则数组，索引为瓦片 ID。</returns>
        private static Dictionary<Direction, HashSet<int>>[] GenerateAdjacencyRules(List<RawTile> tiles, int tileSize)
        {
            int count = tiles.Count;
            var rules = new Dictionary<Direction, HashSet<int>>[count];
            for (int i = 0; i < count; i++)
            {
                rules[i] = new Dictionary<Direction, HashSet<int>>
                {
                    { Direction.North, new HashSet<int>() },
                    { Direction.South, new HashSet<int>() },
                    { Direction.East, new HashSet<int>() },
                    { Direction.West, new HashSet<int>() }
                };
            }

            // 双向比较所有瓦片对
            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    // 水平方向：i 的 East 匹配 j 的 West
                    if (EdgesMatch(tiles[i], tiles[j], Direction.East, tileSize))
                    {
                        rules[i][Direction.East].Add(j);
                        rules[j][Direction.West].Add(i);
                    }
                    // 垂直方向：i 的 South 匹配 j 的 North
                    if (EdgesMatch(tiles[i], tiles[j], Direction.South, tileSize))
                    {
                        rules[i][Direction.South].Add(j);
                        rules[j][Direction.North].Add(i);
                    }
                }
            }

            // 对于无匹配的方向，使用全连接规则（防止 WFC 算法死锁）
            for (int i = 0; i < count; i++)
            {
                if (rules[i][Direction.North].Count == 0)
                    rules[i][Direction.North] = new HashSet<int>(Enumerable.Range(0, count));
                if (rules[i][Direction.South].Count == 0)
                    rules[i][Direction.South] = new HashSet<int>(Enumerable.Range(0, count));
                if (rules[i][Direction.East].Count == 0)
                    rules[i][Direction.East] = new HashSet<int>(Enumerable.Range(0, count));
                if (rules[i][Direction.West].Count == 0)
                    rules[i][Direction.West] = new HashSet<int>(Enumerable.Range(0, count));
            }

            return rules;
        }

        /// <summary>
        /// 获取硬编码的地图瓦片邻接规则。
        /// 针对 Tile0-Tile9 的标准地图瓦片集，
        /// 定义了每个瓦片在四个方向上可以相邻的瓦片集合。
        /// 同时自动补充对称的邻接规则。
        /// </summary>
        /// <param name="tileCount">实际可用的瓦片数量。</param>
        /// <returns>邻接规则数组。</returns>
        private static Dictionary<Direction, HashSet<int>>[] GetHardcodedAdjacency(int tileCount)
        {
            var rawData = new Dictionary<int, int[]>[10];

            // 每个瓦片的四个方向允许的相邻瓦片 ID
            // 格式：{ North邻居, South邻居, East邻居, West邻居 }
            AddAdjacency(rawData, 0,  new[] { 6, 7, 8, 9 }, new[] { 3, 6 },       new[] { 1, 2 },       new[] { 2, 5, 8, 9 });
            AddAdjacency(rawData, 1,  new[] { 6, 7, 8, 9 }, new[] { 4, 7 },       new[] { 1, 2 },       new[] { 0, 1 });
            AddAdjacency(rawData, 2,  new[] { 6, 7, 8, 9 }, new[] { 5, 8 },       new[] { 0, 3, 6, 9 }, new[] { 0, 1 });
            AddAdjacency(rawData, 3,  new[] { 0, 3 },       new[] { 3, 6 },       new[] { 4, 5 },       new[] { 2, 5, 8, 9 });
            AddAdjacency(rawData, 4,  new[] { 1, 4 },       new[] { 4, 7 },       new[] { 4, 5 },       new[] { 3, 4 });
            AddAdjacency(rawData, 5,  new[] { 2, 5 },       new[] { 5, 8 },       new[] { 0, 3, 6, 9 }, new[] { 3, 4 });
            AddAdjacency(rawData, 6,  new[] { 0, 3 },       new[] { 0, 1, 2, 9 }, new[] { 7, 8 },       new[] { 2, 5, 8, 9 });
            AddAdjacency(rawData, 7,  new[] { 1, 4 },       new[] { 0, 1, 2, 9 }, new[] { 7, 8 },       new[] { 6, 7 });
            AddAdjacency(rawData, 8,  new[] { 2, 5 },       new[] { 0, 1, 2, 9 }, new[] { 0, 3, 6, 9 }, new[] { 6, 7 });
            AddAdjacency(rawData, 9,  new[] { 6, 7, 8, 9 }, new[] { 0, 1, 2, 9 }, new[] { 0, 3, 6, 9 }, new[] { 2, 5, 8, 9 });

            int count = Math.Min(tileCount, rawData.Length);
            var rules = new Dictionary<Direction, HashSet<int>>[count];
            for (int i = 0; i < count; i++)
            {
                rules[i] = new Dictionary<Direction, HashSet<int>>
                {
                    { Direction.North, new HashSet<int>(rawData[i][0]) },
                    { Direction.South, new HashSet<int>(rawData[i][1]) },
                    { Direction.East, new HashSet<int>(rawData[i][2]) },
                    { Direction.West, new HashSet<int>(rawData[i][3]) },
                };
            }

            // 自动补充对称邻接规则
            for (int i = 0; i < count; i++)
            {
                foreach (var dirKv in rules[i])
                {
                    var dir = dirKv.Key;
                    var opposite = Opposite(dir);
                    foreach (var j in dirKv.Value)
                    {
                        if (j < count)
                            rules[j][opposite].Add(i);
                    }
                }
            }

            return rules;
        }

        /// <summary>
        /// 添加单个瓦片的邻接规则到原始数据字典。
        /// </summary>
        private static void AddAdjacency(Dictionary<int, int[]>[] data, int idx,
            int[] north, int[] south, int[] east, int[] west)
        {
            data[idx] = new Dictionary<int, int[]>
            {
                { 0, north },   // North
                { 1, south },   // South
                { 2, east },    // East
                { 3, west },    // West
            };
        }

        /// <summary>
        /// 获取指定方向的相反方向。
        /// </summary>
        private static Direction Opposite(Direction d)
        {
            switch (d)
            {
                case Direction.North: return Direction.South;
                case Direction.South: return Direction.North;
                case Direction.East: return Direction.West;
                case Direction.West: return Direction.East;
                default: throw new ArgumentOutOfRangeException(nameof(d));
            }
        }

        /// <summary>
        /// 判断两个瓦片在指定方向上的边缘是否匹配。
        /// East 方向：比较 A 的右边缘与 B 的左边缘。
        /// South 方向：比较 A 的下边缘与 B 的上边缘。
        /// </summary>
        private static bool EdgesMatch(RawTile a, RawTile b, Direction dir, int tileSize)
        {
            switch (dir)
            {
                case Direction.East:
                    return CompareEdge(a.Data, b.Data, tileSize, true, false);
                case Direction.South:
                    return CompareEdge(a.Data, b.Data, tileSize, false, true);
                default:
                    return false;
            }
        }

        /// <summary>
        /// 比较两个瓦片的指定边缘。
        /// 沿边缘等距采样，计算每个采样点的 BGR 三通道差异之和，
        /// 如果平均差异小于容差则判定为匹配。
        /// </summary>
        /// <param name="eastWest">为 true 时比较水平边缘（A 右 vs B 左）。</param>
        /// <param name="northSouth">为 true 时比较垂直边缘（A 下 vs B 上）。</param>
        private static bool CompareEdge(byte[] a, byte[] b, int tileSize, bool eastWest, bool northSouth)
        {
            int samples = Math.Min(EdgeSampleCount, tileSize);
            int step = tileSize / Math.Max(samples, 1);
            int totalDiff = 0;
            int pixelCount = 0;

            for (int i = 0; i < samples; i++)
            {
                int idxA, idxB;
                if (eastWest)
                {
                    // A 的最右列 vs B 的最左列
                    idxA = (i * step * tileSize + (tileSize - 1)) * 4;
                    idxB = (i * step * tileSize + 0) * 4;
                }
                else
                {
                    // A 的最下行 vs B 的最上行
                    idxA = ((tileSize - 1) * tileSize + i * step) * 4;
                    idxB = (0 * tileSize + i * step) * 4;
                }

                int diff = Math.Abs(a[idxA] - b[idxB])
                         + Math.Abs(a[idxA + 1] - b[idxB + 1])
                         + Math.Abs(a[idxA + 2] - b[idxB + 2]);
                totalDiff += diff;
                pixelCount += 3;
            }

            double avgDiff = (double)totalDiff / Math.Max(pixelCount, 1);
            return avgDiff <= EdgeTolerance;
        }

        /// <summary>
        /// 内部瓦片数据表示：像素字节数组 + 尺寸。
        /// </summary>
        private class RawTile
        {
            /// <summary>BGRA 格式的像素数据（正方形）。</summary>
            public byte[] Data { get; set; }

            /// <summary>瓦片边长（像素）。</summary>
            public int Size { get; set; }
        }
    }
}