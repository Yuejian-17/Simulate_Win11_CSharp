using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulate_Win11
{
    /// <summary>
    /// 四个基本方向枚举。
    /// 用于瓦片邻接关系中确定相邻方向。
    /// </summary>
    public enum Direction
    {
        /// <summary>上/北</summary>
        North,
        /// <summary>下/南</summary>
        South,
        /// <summary>右/东</summary>
        East,
        /// <summary>左/西</summary>
        West
    }

    /// <summary>
    /// 瓦片类型定义。
    /// 每个瓦片有一个唯一 ID、一个权重（用于概率选择），
    /// 以及一个邻接规则表：指示每个方向可以相邻的瓦片 ID 集合。
    /// </summary>
    public class TileType
    {
        /// <summary>瓦片唯一标识符。</summary>
        public int Id { get; }

        /// <summary>瓦片权重，用于随机坍缩时的概率计算。权重越大越容易被选中。</summary>
        public float Weight { get; }

        /// <summary>
        /// 邻接规则表。
        /// 键为方向，值为该方向上允许相邻的所有瓦片 ID 集合。
        /// </summary>
        public Dictionary<Direction, HashSet<int>> Adjacency { get; }

        /// <summary>
        /// 创建指定 ID 和权重的瓦片类型。
        /// </summary>
        /// <param name="id">瓦片唯一 ID。</param>
        /// <param name="weight">出现权重，默认为 1。</param>
        public TileType(int id, float weight = 1f)
        {
            Id = id;
            Weight = weight;
            Adjacency = new Dictionary<Direction, HashSet<int>>
            {
                { Direction.North, new HashSet<int>() },
                { Direction.South, new HashSet<int>() },
                { Direction.East, new HashSet<int>() },
                { Direction.West, new HashSet<int>() }
            };
        }

        /// <summary>
        /// 添加单个方向上的允许邻居瓦片。
        /// </summary>
        /// <param name="direction">邻接方向。</param>
        /// <param name="tileId">允许相邻的瓦片 ID。</param>
        public void AddAllowedNeighbor(Direction direction, int tileId)
        {
            Adjacency[direction].Add(tileId);
        }

        /// <summary>
        /// 批量添加某个方向上的允许邻居瓦片。
        /// </summary>
        /// <param name="direction">邻接方向。</param>
        /// <param name="tileIds">允许相邻的瓦片 ID 集合。</param>
        public void AddAllowedNeighbors(Direction direction, IEnumerable<int> tileIds)
        {
            foreach (var id in tileIds)
                Adjacency[direction].Add(id);
        }
    }

    /// <summary>
    /// WFC 算法的单步状态快照。
    /// 用于逐步可视化，记录当前所有格子的可能性集合、
    /// 已坍缩的瓦片、最后一次坍缩的位置和瓦片 ID。
    /// </summary>
    public class WfcState
    {
        /// <summary>每个格子上可能的瓦片 ID 集合（未坍缩时）。</summary>
        public HashSet<int>[,] Possibilities { get; }

        /// <summary>已确定瓦片 ID 的格子（null 表示尚未坍缩）。</summary>
        public int?[,] Collapsed { get; }

        /// <summary>最后一次坍缩的 X 坐标。</summary>
        public int LastCollapsedX { get; }

        /// <summary>最后一次坍缩的 Y 坐标。</summary>
        public int LastCollapsedY { get; }

        /// <summary>最后一次坍缩选中的瓦片 ID。</summary>
        public int LastCollapsedTile { get; }

        /// <summary>地图宽度（瓦片数）。</summary>
        public int Width { get; }

        /// <summary>地图高度（瓦片数）。</summary>
        public int Height { get; }

        /// <summary>是否所有格子都已坍缩完成。</summary>
        public bool IsComplete { get; internal set; }

        /// <summary>是否发生了矛盾（无合法瓦片可选）。</summary>
        public bool IsContradiction { get; internal set; }

        /// <summary>矛盾的具体描述信息。</summary>
        public string ContradictionMessage { get; internal set; }

        /// <summary>
        /// 创建 WFC 状态快照。
        /// </summary>
        public WfcState(int width, int height, HashSet<int>[,] possibilities, int?[,] collapsed, int lastX, int lastY, int lastTile)
        {
            Width = width;
            Height = height;
            Possibilities = possibilities;
            Collapsed = collapsed;
            LastCollapsedX = lastX;
            LastCollapsedY = lastY;
            LastCollapsedTile = lastTile;
            IsComplete = false;
            IsContradiction = false;
        }
    }

    /// <summary>
    /// 波函数坍缩（Wave Function Collapse）算法实现。
    /// 用于程序化生成符合邻接约束的瓦片地图。
    /// 
    /// 算法流程：
    /// 1. 初始化：每个格子包含所有可能的瓦片 ID。
    /// 2. 观察：选择熵最小（可能性最少）的格子。
    /// 3. 坍缩：根据权重随机选择一个瓦片。
    /// 4. 传播：根据邻接规则缩小相邻格子的可能性范围。
    /// 5. 重复直到所有格子坍缩或发生矛盾。
    /// 
    /// 支持重试机制：当发生矛盾时自动重新生成最多 maxRetries 次。
    /// </summary>
    public class WaveFunctionCollapse
    {
        /// <summary>完整的瓦片集（包含邻接规则和权重）。</summary>
        private readonly List<TileType> _tileset;

        /// <summary>地图宽度。</summary>
        private readonly int _width;

        /// <summary>地图高度。</summary>
        private readonly int _height;

        /// <summary>最大重试次数。当生成发生矛盾时重新尝试。</summary>
        private readonly int _maxRetries;

        /// <summary>随机数生成器，用于熵最大的格子选择和加权坍缩。</summary>
        private readonly Random _rng;

        /// <summary>所有四个方向的数组，便于迭代。</summary>
        private static readonly Direction[] AllDirections = { Direction.North, Direction.South, Direction.East, Direction.West };

        /// <summary>
        /// 获取指定方向的相反方向。
        /// 由于邻接是对称的（如果 A 的 East 可以连接 B，则 B 的 West 可以连接 A），
        /// 需要此方法来建立双向邻接关系。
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
        /// 使用 TileType 列表直接创建 WFC 实例。
        /// </summary>
        /// <param name="tileset">完整的瓦片类型列表。</param>
        /// <param name="width">目标地图宽度。</param>
        /// <param name="height">目标地图高度。</param>
        /// <param name="seed">随机种子，为 null 时使用随机种子。</param>
        /// <param name="maxRetries">矛盾时的最大重试次数。</param>
        public WaveFunctionCollapse(List<TileType> tileset, int width, int height, int? seed = null, int maxRetries = 10)
        {
            _tileset = tileset ?? throw new ArgumentNullException(nameof(tileset));
            if (_tileset.Count == 0) throw new ArgumentException("Tileset must not be empty.", nameof(tileset));
            _width = width;
            _height = height;
            _maxRetries = maxRetries;
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        /// <summary>
        /// 使用 TileSet 数据对象创建 WFC 实例。
        /// 将 TileSet 中的邻接规则转换为 TileType 格式。
        /// 如果 TileSet 没有提供邻接规则，则使用全连接规则（所有瓦片都可以相邻）。
        /// </summary>
        /// <param name="tileSet">TileSet 数据对象（通常由 TileSetLoader 生成）。</param>
        /// <param name="width">目标地图宽度。</param>
        /// <param name="height">目标地图高度。</param>
        /// <param name="seed">随机种子，为 null 时使用随机种子。</param>
        /// <param name="maxRetries">矛盾时的最大重试次数。</param>
        public WaveFunctionCollapse(TileSet tileSet, int width, int height, int? seed = null, int maxRetries = 10)
        {
            if (tileSet == null) throw new ArgumentNullException(nameof(tileSet));
            if (tileSet.Tiles.Count == 0) throw new ArgumentException("TileSet must contain at least one tile.", nameof(tileSet));

            _tileset = new List<TileType>();
            foreach (var tile in tileSet.Tiles)
            {
                var tt = new TileType(tile.Id, tile.Weight);
                if (tileSet.Adjacency != null && tileSet.Adjacency.Length > tile.Id)
                {
                    // 使用预定义的邻接规则
                    var adj = tileSet.Adjacency[tile.Id];
                    foreach (var kv in adj)
                    {
                        tt.AddAllowedNeighbors(kv.Key, kv.Value);
                    }
                }
                else
                {
                    // 未定义邻接规则时：所有瓦片都允许相邻（全连接）
                    for (int j = 0; j < tileSet.Tiles.Count; j++)
                    {
                        tt.AddAllowedNeighbor(Direction.North, j);
                        tt.AddAllowedNeighbor(Direction.South, j);
                        tt.AddAllowedNeighbor(Direction.East, j);
                        tt.AddAllowedNeighbor(Direction.West, j);
                    }
                }
                _tileset.Add(tt);
            }

            _width = width;
            _height = height;
            _maxRetries = maxRetries;
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        /// <summary>
        /// 一次性生成完整地图。
        /// 返回 width x height 的整型二维数组，每个元素为该位置的瓦片 ID。
        /// 发生矛盾时自动重试，超过最大次数后抛出异常。
        /// </summary>
        /// <returns>生成的瓦片地图（ID 数组）。</returns>
        public int[,] Generate()
        {
            for (int attempt = 0; attempt < _maxRetries; attempt++)
            {
                try
                {
                    var state = InitializeGrid();
                    RunCore(state.possibilities, state.collapsed);
                    return CollapsedToArray(state.collapsed);
                }
                catch (ContradictionException)
                {
                    if (attempt == _maxRetries - 1)
                        throw;
                }
            }
            throw new InvalidOperationException("WFC failed: all retry attempts resulted in contradictions.");
        }

        /// <summary>
        /// 逐步生成地图，每次坍缩一个格子后返回当前状态。
        /// 用于在 UI 中可视化 WFC 的生成过程。
        /// </summary>
        /// <returns>每个步骤的 WfcState 序列。</returns>
        public IEnumerable<WfcState> GenerateStepByStep()
        {
            for (int attempt = 0; attempt < _maxRetries; attempt++)
            {
                var state = InitializeGrid();
                var stepResult = RunStepByStep(state.possibilities, state.collapsed);
                foreach (var s in stepResult)
                {
                    if (s.IsContradiction && attempt < _maxRetries - 1)
                        break;
                    yield return s;
                }
                if (!stepResult.IsFailed)
                    yield break;
            }
            throw new InvalidOperationException("WFC failed: all retry attempts resulted in contradictions.");
        }

        /// <summary>
        /// 初始化网格：所有格子包含全部可能的瓦片 ID。
        /// </summary>
        private GridState InitializeGrid()
        {
            var allTileIds = new HashSet<int>(_tileset.Select(t => t.Id));
            var possibilities = new HashSet<int>[_width, _height];
            var collapsed = new int?[_width, _height];
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    possibilities[x, y] = new HashSet<int>(allTileIds);
                }
            }
            return new GridState { possibilities = possibilities, collapsed = collapsed };
        }

        /// <summary>
        /// 核心算法循环：不断选择熵最小的格子、坍缩、传播，直到完成。
        /// </summary>
        private void RunCore(HashSet<int>[,] possibilities, int?[,] collapsed)
        {
            while (true)
            {
                var cell = FindMinimumEntropyCell(possibilities, collapsed);
                if (cell.x < 0) return;  // 所有格子已坍缩
                Collapse(possibilities, collapsed, cell.x, cell.y);
                Propagate(possibilities, collapsed);
            }
        }

        /// <summary>
        /// 逐步执行算法：每次坍缩一个格子后生成状态快照。
        /// 如果发生矛盾则捕获异常并标记失败。
        /// </summary>
        private StepByStepResult RunStepByStep(HashSet<int>[,] possibilities, int?[,] collapsed)
        {
            var result = new StepByStepResult();
            try
            {
                while (true)
                {
                    var cell = FindMinimumEntropyCell(possibilities, collapsed);
                    if (cell.x < 0)
                    {
                        // 所有格子都已坍缩，生成完成状态
                        var finalState = new WfcState(_width, _height, ClonePossibilities(possibilities), (int?[,])collapsed.Clone(), -1, -1, -1);
                        finalState.IsComplete = true;
                        result.Add(finalState);
                        break;
                    }

                    var chosenTile = Collapse(possibilities, collapsed, cell.x, cell.y);
                    Propagate(possibilities, collapsed);
                    result.Add(new WfcState(_width, _height, ClonePossibilities(possibilities), (int?[,])collapsed.Clone(), cell.x, cell.y, chosenTile));
                }
            }
            catch (ContradictionException ex)
            {
                // 矛盾：生成矛盾状态
                var contradictionState = new WfcState(_width, _height, ClonePossibilities(possibilities), (int?[,])collapsed.Clone(), -1, -1, -1);
                contradictionState.IsContradiction = true;
                contradictionState.ContradictionMessage = ex.Message;
                result.Add(contradictionState);
                result.IsFailed = true;
            }
            return result;
        }

        /// <summary>
        /// 将可空瓦片数组转换为普通整型数组。
        /// 未坍缩的格子用 -1 表示。
        /// </summary>
        private static int[,] CollapsedToArray(int?[,] collapsed)
        {
            var result = new int[collapsed.GetLength(0), collapsed.GetLength(1)];
            for (int y = 0; y < collapsed.GetLength(1); y++)
            {
                for (int x = 0; x < collapsed.GetLength(0); x++)
                {
                    result[x, y] = collapsed[x, y] ?? -1;
                }
            }
            return result;
        }

        /// <summary>
        /// 查找熵最小（可能性最少）但未坍缩的格子。
        /// 熵最小意味着该格子的选择最少，优先坍缩这些格子可以减少矛盾概率。
        /// 如果有多个熵相同的候选格，随机选择一个。
        /// </summary>
        /// <returns>找到的格子坐标。如果没有未坍缩的格子则返回 (-1, -1)。</returns>
        private (int x, int y) FindMinimumEntropyCell(HashSet<int>[,] possibilities, int?[,] collapsed)
        {
            int minCount = int.MaxValue;
            var candidates = new List<(int x, int y)>();

            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    if (collapsed[x, y].HasValue) continue;  // 已坍缩则跳过
                    int count = possibilities[x, y].Count;
                    if (count < minCount)
                    {
                        minCount = count;
                        candidates.Clear();
                        candidates.Add((x, y));
                    }
                    else if (count == minCount)
                    {
                        candidates.Add((x, y));
                    }
                }
            }

            if (candidates.Count == 0)
                return (-1, -1);

            // 随机选择一个候选格（打破对称性）
            return candidates[_rng.Next(candidates.Count)];
        }

        /// <summary>
        /// 坍缩指定格子：根据权重从可能性中随机选择最终瓦片。
        /// 选择后该格子的可能性集合缩小为仅包含选中瓦片。
        /// </summary>
        /// <param name="x">格子 X 坐标。</param>
        /// <param name="y">格子 Y 坐标。</param>
        /// <returns>选中的瓦片 ID。</returns>
        private int Collapse(HashSet<int>[,] possibilities, int?[,] collapsed, int x, int y)
        {
            var options = possibilities[x, y];
            if (options.Count == 0)
                throw new ContradictionException(string.Format("Contradiction at ({0}, {1}): no possible tiles.", x, y));

            // 按权重进行加权随机选择
            float totalWeight = options.Sum(id => _tileset.First(t => t.Id == id).Weight);
            float roll = (float)(_rng.NextDouble() * totalWeight);
            float cumulative = 0f;
            int chosen = options.First();
            foreach (var id in options)
            {
                cumulative += _tileset.First(t => t.Id == id).Weight;
                if (roll <= cumulative)
                {
                    chosen = id;
                    break;
                }
            }

            possibilities[x, y] = new HashSet<int> { chosen };
            collapsed[x, y] = chosen;
            return chosen;
        }

        /// <summary>
        /// 传播约束：根据已坍缩格子的邻接规则，限制相邻格子的可能性。
        /// 使用队列进行广度优先的约束传播。
        /// 当某个相邻格子的可能性被减少时，将其加入队列以继续传播。
        /// 如果任何格子的可能性变为空集，则抛出矛盾异常。
        /// </summary>
        private void Propagate(HashSet<int>[,] possibilities, int?[,] collapsed)
        {
            // 将所有已坍缩的格子加入传播队列
            var queue = new Queue<(int x, int y)>();
            for (int y = 0; y < _height; y++)
                for (int x = 0; x < _width; x++)
                    if (collapsed[x, y].HasValue)
                        queue.Enqueue((x, y));

            while (queue.Count > 0)
            {
                var item = queue.Dequeue();
                int cx = item.x;
                int cy = item.y;

                if (!collapsed[cx, cy].HasValue) continue;

                int tileId = collapsed[cx, cy].Value;
                var tile = _tileset.First(t => t.Id == tileId);

                // 检查四个方向的相邻格子
                foreach (var dir in AllDirections)
                {
                    var nb = GetNeighbor(cx, cy, dir);
                    if (!IsValid(nb.x, nb.y)) continue;
                    if (collapsed[nb.x, nb.y].HasValue) continue;

                    var allowed = tile.Adjacency[dir];
                    var neighborOptions = possibilities[nb.x, nb.y];
                    int before = neighborOptions.Count;

                    // 取交集：只保留与当前瓦片兼容的瓦片
                    neighborOptions.IntersectWith(allowed);

                    if (neighborOptions.Count == 0)
                        throw new ContradictionException(string.Format(
                            "Contradiction at ({0}, {1}): no valid tiles after propagation from ({2}, {3}).",
                            nb.x, nb.y, cx, cy));

                    // 如果可能性减少了，需要继续从此格子向外传播
                    if (neighborOptions.Count < before)
                        queue.Enqueue((nb.x, nb.y));
                }
            }
        }

        /// <summary>
        /// 检查坐标是否在地图范围内。
        /// </summary>
        private bool IsValid(int x, int y)
        {
            return x >= 0 && x < _width && y >= 0 && y < _height;
        }

        /// <summary>
        /// 获取指定坐标在指定方向上的相邻格坐标。
        /// </summary>
        private (int x, int y) GetNeighbor(int x, int y, Direction d)
        {
            switch (d)
            {
                case Direction.North: return (x, y - 1);
                case Direction.South: return (x, y + 1);
                case Direction.East: return (x + 1, y);
                case Direction.West: return (x - 1, y);
                default: throw new ArgumentOutOfRangeException(nameof(d));
            }
        }

        /// <summary>
        /// 深拷贝可能性数组（用于生成状态快照）。
        /// </summary>
        private static HashSet<int>[,] ClonePossibilities(HashSet<int>[,] source)
        {
            var w = source.GetLength(0);
            var h = source.GetLength(1);
            var clone = new HashSet<int>[w, h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    clone[x, y] = new HashSet<int>(source[x, y]);
            return clone;
        }

        /// <summary>
        /// 网格的内部表示结构：可能性数组 + 已坍缩数组。
        /// </summary>
        private struct GridState
        {
            public HashSet<int>[,] possibilities;
            public int?[,] collapsed;
        }

        /// <summary>
        /// 逐步执行结果容器。
        /// 包含每一步的状态列表和整体是否失败的标记。
        /// 实现 IEnumerable 以支持 foreach 遍历。
        /// </summary>
        private class StepByStepResult : IEnumerable<WfcState>
        {
            private readonly List<WfcState> _states = new List<WfcState>();

            /// <summary>是否在生成过程中发生了矛盾。</summary>
            public bool IsFailed { get; set; }

            public void Add(WfcState state)
            {
                _states.Add(state);
            }

            public IEnumerator<WfcState> GetEnumerator()
            {
                return _states.GetEnumerator();
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }
        }
    }

    /// <summary>
    /// WFC 算法矛盾异常。
    /// 当某个格子的可能性集合在传播后变为空时抛出，
    /// 表示无法找到满足所有邻接约束的有效瓦片。
    /// </summary>
    public class ContradictionException : Exception
    {
        public ContradictionException(string message) : base(message) { }
    }
}