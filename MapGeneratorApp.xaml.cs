using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Simulate_Win11
{
    /// <summary>
    /// 地图生成器应用程序。
    /// 基于波函数坍缩（WFC）算法生成程序化瓦片地图。
    /// 支持加载瓦片集文件夹、可视化逐步生成过程（动画模式）、
    /// 一次性生成完整地图、调整地图尺寸，以及导出为 PNG 图片。
    /// 生成过程可通过动画速度滑块控制。
    /// </summary>
    public partial class MapGeneratorApp : UserControl
    {
        private DispatcherTimer _stepTimer;
        private IEnumerator<WfcState> _stepEnumerator;
        private int[,] _finalMap;
        private int _tileSize;
        private TileSet _tileSet;

        public MapGeneratorApp()
        {
            InitializeComponent();
            BtnGenerate.Click += BtnGenerate_Click;
            BtnExport.Click += BtnExport_Click;
            BtnImportTiles.Click += BtnImportTiles_Click;
            this.Loaded += MapGeneratorApp_Loaded;
            this.SizeChanged += MapGeneratorApp_SizeChanged;
        }

        private void MapGeneratorApp_Loaded(object sender, RoutedEventArgs e)
        {
            if (MapCanvas.ActualWidth < 10 || MapCanvas.ActualHeight < 10)
            {
                MapCanvas.Width = Math.Max(this.ActualWidth * 0.6, 200);
                MapCanvas.Height = Math.Max(this.ActualHeight * 0.8, 200);
            }

            if (_tileSet == null)
            {
                var mapTileDir = FindMapTileDirectory();
                if (mapTileDir != null)
                {
                    try
                    {
                        _tileSet = TileSetLoader.LoadFromFolder(mapTileDir);
                        TxtStatus.Text = string.Format("已加载瓦片集: MapTile ({0} 种瓦片, {1}px)",
                            _tileSet.Tiles.Count, _tileSet.TileSize);
                        UpdateTilePreview();
                        return;
                    }
                    catch { }
                }

                _tileSet = CreateDefaultTileSet();
                UpdateTilePreview();
            }
        }

        private void MapGeneratorApp_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_finalMap != null && MapCanvas.Children.Count > 0 && MapCanvas.Width > 0)
            {
                CanvasScrollViewer.InvalidateMeasure();
            }
        }

        private static string FindMapTileDirectory()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var searchDirs = new[]
            {
                Path.GetFullPath(Path.Combine(baseDir, "MapTile")),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "MapTile")),
                Path.GetFullPath(Path.Combine(baseDir, "..", "MapTile")),
            };

            return searchDirs.FirstOrDefault(Directory.Exists);
        }

        private static TileSet CreateDefaultTileSet()
        {
            var colors = new[]
            {
                Color.FromRgb(58, 134, 255),
                Color.FromRgb(255, 107, 107),
                Color.FromRgb(81, 207, 102),
                Color.FromRgb(255, 200, 55),
            };

            int tileSize = 16;
            var tiles = new List<TileImage>();
            for (int i = 0; i < colors.Length; i++)
            {
                var bytes = new byte[tileSize * tileSize * 4];
                for (int p = 0; p < tileSize * tileSize; p++)
                {
                    bytes[p * 4] = colors[i].B;
                    bytes[p * 4 + 1] = colors[i].G;
                    bytes[p * 4 + 2] = colors[i].R;
                    bytes[p * 4 + 3] = 255;
                }
                var bmp = BitmapSource.Create(tileSize, tileSize, 96, 96, PixelFormats.Bgra32, null, bytes, tileSize * 4);
                bmp.Freeze();
                tiles.Add(new TileImage { Id = i, Image = bmp, Weight = 1f });
            }

            var adjacency = new Dictionary<Direction, HashSet<int>>[tiles.Count];
            for (int i = 0; i < tiles.Count; i++)
            {
                adjacency[i] = new Dictionary<Direction, HashSet<int>>
                {
                    { Direction.North, new HashSet<int>() },
                    { Direction.South, new HashSet<int>() },
                    { Direction.East, new HashSet<int>() },
                    { Direction.West, new HashSet<int>() }
                };
            }

            adjacency[0][Direction.North].UnionWith(new[] { 0, 1, 3 });
            adjacency[0][Direction.South].UnionWith(new[] { 0, 2, 3 });
            adjacency[0][Direction.East].UnionWith(new[] { 0, 1, 2 });
            adjacency[0][Direction.West].UnionWith(new[] { 0, 1, 2 });

            adjacency[1][Direction.North].UnionWith(new[] { 0, 1, 2 });
            adjacency[1][Direction.South].UnionWith(new[] { 0, 1, 3 });
            adjacency[1][Direction.East].UnionWith(new[] { 1, 2, 3 });
            adjacency[1][Direction.West].UnionWith(new[] { 0, 1, 3 });

            adjacency[2][Direction.North].UnionWith(new[] { 0, 2, 3 });
            adjacency[2][Direction.South].UnionWith(new[] { 0, 1, 2 });
            adjacency[2][Direction.East].UnionWith(new[] { 0, 2, 3 });
            adjacency[2][Direction.West].UnionWith(new[] { 0, 1, 3 });

            adjacency[3][Direction.North].UnionWith(new[] { 1, 2, 3 });
            adjacency[3][Direction.South].UnionWith(new[] { 0, 2, 3 });
            adjacency[3][Direction.East].UnionWith(new[] { 1, 2, 3 });
            adjacency[3][Direction.West].UnionWith(new[] { 0, 1, 2 });

            return new TileSet
            {
                Tiles = tiles,
                Adjacency = adjacency,
                TileSize = tileSize,
                SourceFileName = "默认四色"
            };
        }

        private void BtnImportTiles_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp",
                Title = "选择瓦片图片（可多选）",
                Multiselect = true
            };

            if (dialog.ShowDialog() != true || dialog.FileNames.Length == 0) return;

            try
            {
                int tileSize = 0;
                var rawTiles = new List<TileSetLoader.RawImportTile>();

                for (int i = 0; i < dialog.FileNames.Length; i++)
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(dialog.FileNames[i], UriKind.Absolute);
                    bitmap.EndInit();

                    var bytes = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
                    bitmap.CopyPixels(bytes, bitmap.PixelWidth * 4, 0);

                    if (i == 0)
                    {
                        tileSize = Math.Min(bitmap.PixelWidth, bitmap.PixelHeight);
                    }
                    else
                    {
                        int thisSize = Math.Min(bitmap.PixelWidth, bitmap.PixelHeight);
                        if (thisSize != tileSize)
                        {
                            MessageBox.Show(
                                string.Format("瓦片尺寸不一致: {0} 是 {1}px，期望 {2}px",
                                    Path.GetFileName(dialog.FileNames[i]), thisSize, tileSize),
                                "导入瓦片错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    rawTiles.Add(new TileSetLoader.RawImportTile
                    {
                        Data = bytes,
                        OrigWidth = bitmap.PixelWidth,
                        OrigHeight = bitmap.PixelHeight
                    });
                }

                _tileSet = TileSetLoader.LoadFromRawTiles(rawTiles, tileSize);
                TxtTileSize.Text = tileSize.ToString();
                UpdateTilePreview();
                TxtStatus.Text = string.Format("已加载 {0} 张瓦片 ({1} 种, {2}px)",
                    dialog.FileNames.Length, _tileSet.Tiles.Count, _tileSet.TileSize);
                ClearCanvas();
                _finalMap = null;
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "加载失败: " + ex.Message;
                MessageBox.Show(ex.Message, "导入瓦片错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnGenerate_Click(object sender, RoutedEventArgs e)
        {
            StopStepTimer();

            if (_tileSet == null)
            {
                TxtStatus.Text = "请先导入瓦片集";
                return;
            }

            if (!int.TryParse(TxtWidth.Text, out int width) || width < 2 || width > 100)
            {
                TxtStatus.Text = "宽度需为 2-100 的整数";
                return;
            }
            if (!int.TryParse(TxtHeight.Text, out int height) || height < 2 || height > 100)
            {
                TxtStatus.Text = "高度需为 2-100 的整数";
                return;
            }
            if (!int.TryParse(TxtTileSize.Text, out _tileSize) || _tileSize < 8 || _tileSize > 128)
            {
                TxtStatus.Text = "瓦片大小需为 8-128 的整数";
                return;
            }

            int? seed = null;
            if (int.TryParse(TxtSeed.Text.Trim(), out int parsedSeed))
                seed = parsedSeed;

            try
            {
                var wfc = new WaveFunctionCollapse(_tileSet, width, height, seed);

                if (ChkStepByStep.IsChecked == true)
                {
                    if (!int.TryParse(TxtStepDelay.Text, out int delay) || delay < 10)
                        delay = 50;

                    _stepEnumerator = wfc.GenerateStepByStep().GetEnumerator();
                    ClearCanvas();
                    TxtStatus.Text = "开始逐步生成...";
                    BtnGenerate.IsEnabled = false;

                    _stepTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delay) };
                    _stepTimer.Tick += StepTimer_Tick;
                    _stepTimer.Start();
                }
                else
                {
                    _finalMap = wfc.Generate();
                    DrawMap(_finalMap, width, height);
                    TxtStatus.Text = string.Format("生成完成: {0}×{1}", width, height);
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "生成失败: " + ex.Message;
                BtnGenerate.IsEnabled = true;
            }
        }

        private void StepTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (_stepEnumerator == null || !_stepEnumerator.MoveNext())
                {
                    StopStepTimer();
                    TxtStatus.Text = "逐步生成完成";
                    BtnGenerate.IsEnabled = true;
                    return;
                }

                var state = _stepEnumerator.Current;
                if (state.IsComplete)
                {
                    DrawFromState(state);
                    TxtStatus.Text = string.Format("生成完成: {0}×{1}", state.Width, state.Height);
                    _finalMap = ToIntArray(state.Collapsed);
                    StopStepTimer();
                    BtnGenerate.IsEnabled = true;
                }
                else if (state.IsContradiction)
                {
                    TxtStatus.Text = "矛盾: " + state.ContradictionMessage;
                    StopStepTimer();
                    BtnGenerate.IsEnabled = true;
                }
                else
                {
                    DrawFromState(state);
                    TxtStatus.Text = string.Format("坍缩 ({0}, {1}) → 瓦片 {2}",
                        state.LastCollapsedX, state.LastCollapsedY, state.LastCollapsedTile);
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "错误: " + ex.Message;
                StopStepTimer();
                BtnGenerate.IsEnabled = true;
            }
        }

        private void StopStepTimer()
        {
            if (_stepTimer != null)
            {
                _stepTimer.Stop();
                _stepTimer.Tick -= StepTimer_Tick;
                _stepTimer = null;
            }
            _stepEnumerator = null;
        }

        private void ClearCanvas()
        {
            MapCanvas.Children.Clear();
        }

        private void DrawMap(int[,] map, int width, int height)
        {
            ClearCanvas();
            int tileCount = _tileSet.Tiles.Count;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int tileId = map[x, y];
                    if (tileId < 0 || tileId >= tileCount)
                    {
                        tileId = Math.Abs(tileId) % tileCount;
                    }

                    if (_tileSet.Tiles[tileId].Image != null)
                    {
                        var img = new Image
                        {
                            Source = _tileSet.Tiles[tileId].Image,
                            Width = _tileSize,
                            Height = _tileSize,
                            Stretch = Stretch.Fill
                        };
                        Canvas.SetLeft(img, x * _tileSize);
                        Canvas.SetTop(img, y * _tileSize);
                        MapCanvas.Children.Add(img);
                    }
                    else
                    {
                        var rect = new System.Windows.Shapes.Rectangle
                        {
                            Width = _tileSize,
                            Height = _tileSize,
                            Fill = new SolidColorBrush(Colors.Gray),
                            Stroke = new SolidColorBrush(Color.FromRgb(30, 30, 40)),
                            StrokeThickness = 1,
                        };
                        Canvas.SetLeft(rect, x * _tileSize);
                        Canvas.SetTop(rect, y * _tileSize);
                        MapCanvas.Children.Add(rect);
                    }
                }
            }
            MapCanvas.Width = width * _tileSize;
            MapCanvas.Height = height * _tileSize;
        }

        private void DrawFromState(WfcState state)
        {
            ClearCanvas();
            int w = state.Width;
            int h = state.Height;
            int tileCount = _tileSet.Tiles.Count;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (state.Collapsed[x, y].HasValue)
                    {
                        int tileId = state.Collapsed[x, y].Value;
                        if (tileId >= 0 && tileId < tileCount && _tileSet.Tiles[tileId].Image != null)
                        {
                            var img = new Image
                            {
                                Source = _tileSet.Tiles[tileId].Image,
                                Width = _tileSize,
                                Height = _tileSize,
                                Stretch = Stretch.Fill
                            };
                            Canvas.SetLeft(img, x * _tileSize);
                            Canvas.SetTop(img, y * _tileSize);
                            MapCanvas.Children.Add(img);
                        }
                        else
                        {
                            var rect = new System.Windows.Shapes.Rectangle
                            {
                                Width = _tileSize,
                                Height = _tileSize,
                                Fill = new SolidColorBrush(Colors.White),
                                Stroke = new SolidColorBrush(Color.FromRgb(30, 30, 40)),
                                StrokeThickness = 1,
                            };
                            Canvas.SetLeft(rect, x * _tileSize);
                            Canvas.SetTop(rect, y * _tileSize);
                            MapCanvas.Children.Add(rect);
                        }
                    }
                    else
                    {
                        int count = state.Possibilities[x, y].Count;
                        byte gray = (byte)(30 + count * 20);
                        var rect = new System.Windows.Shapes.Rectangle
                        {
                            Width = _tileSize,
                            Height = _tileSize,
                            Fill = new SolidColorBrush(Color.FromRgb(gray, gray, gray)),
                            Stroke = new SolidColorBrush(Color.FromRgb(30, 30, 40)),
                            StrokeThickness = 1,
                        };
                        Canvas.SetLeft(rect, x * _tileSize);
                        Canvas.SetTop(rect, y * _tileSize);
                        MapCanvas.Children.Add(rect);
                    }
                }
            }
            MapCanvas.Width = w * _tileSize;
            MapCanvas.Height = h * _tileSize;
        }

        private void UpdateTilePreview()
        {
            TilePreview.Children.Clear();
            if (_tileSet == null) return;

            foreach (var tile in _tileSet.Tiles)
            {
                var border = new Border
                {
                    Width = 44,
                    Height = 44,
                    Margin = new Thickness(2),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(80, 80, 90)),
                    BorderThickness = new Thickness(1),
                    Background = tile.Image != null
                        ? (Brush)(new ImageBrush(tile.Image) { Stretch = Stretch.Uniform })
                        : (Brush)new SolidColorBrush(Colors.Gray)
                };
                TilePreview.Children.Add(border);
            }
        }

        private static int[,] ToIntArray(int?[,] collapsed)
        {
            var result = new int[collapsed.GetLength(0), collapsed.GetLength(1)];
            for (int y = 0; y < collapsed.GetLength(1); y++)
                for (int x = 0; x < collapsed.GetLength(0); x++)
                    result[x, y] = collapsed[x, y] ?? -1;
            return result;
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (MapCanvas.Children.Count == 0)
            {
                TxtStatus.Text = "画布为空，请先生成地图";
                return;
            }

            try
            {
                double actualW = MapCanvas.Width;
                double actualH = MapCanvas.Height;
                if (actualW <= 0 || actualH <= 0) return;

                MapCanvas.Measure(new Size(actualW, actualH));
                MapCanvas.Arrange(new Rect(0, 0, actualW, actualH));

                int w = (int)Math.Ceiling(actualW);
                int h = (int)Math.Ceiling(actualH);
                var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(MapCanvas);

                var dialog = new SaveFileDialog
                {
                    Filter = "PNG Image|*.png",
                    DefaultExt = ".png",
                    FileName = "wfc_map.png"
                };

                if (dialog.ShowDialog() == true)
                {
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(rtb));
                    using (var stream = new FileStream(dialog.FileName, FileMode.Create))
                    {
                        encoder.Save(stream);
                    }
                    TxtStatus.Text = "已导出: " + dialog.FileName;
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "导出失败: " + ex.Message;
            }
        }
    }
}
