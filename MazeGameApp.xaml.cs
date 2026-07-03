using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Simulate_Win11
{
    /// <summary>
    /// 迷宫游戏应用程序。
    /// 使用深度优先搜索（DFS）算法随机生成迷宫，
    /// 玩家通过键盘方向键控制角色移动，目标是到达右下角出口。
    /// 支持四种难度（Easy/Normal/Hard/Hell），难度越高迷宫越大。
    /// </summary>
    public partial class MazeGameApp : UserControl
    {
        private enum Difficulty
        {
            Easy,
            Normal,
            Hard,
            Hell
        }

        private Difficulty _difficulty = Difficulty.Normal;

        private bool[,] _wallN;
        private bool[,] _wallS;
        private bool[,] _wallE;
        private bool[,] _wallW;
        private bool[,] _visited;

        private int _cols;
        private int _rows;
        private int _playerCol;
        private int _playerRow;
        private int _goalCol;
        private int _goalRow;
        private double _cellW;
        private double _cellH;
        private bool _gameOver;

        private int _stepCount;
        private int _elapsedSeconds;
        private DispatcherTimer _timer;

        private Rectangle _playerRect;
        private Rectangle _goalRect;

        public MazeGameApp()
        {
            InitializeComponent();
            MazeCanvas.Focusable = true;
            MazeCanvas.Loaded += MazeCanvas_Loaded;
            MazeCanvas.SizeChanged += MazeCanvas_SizeChanged;
            MazeCanvas.KeyDown += MazeCanvas_KeyDown;

            UpdateDifficultyLabel();
        }

        private static (int cols, int rows) GetGridSize(Difficulty diff)
        {
            switch (diff)
            {
                case Difficulty.Easy: return (40, 30);
                case Difficulty.Normal: return (60, 45);
                case Difficulty.Hard: return (80, 60);
                case Difficulty.Hell: return (100, 75);
                default: return (60, 45);
            }
        }

        private static string DifficultyName(Difficulty diff)
        {
            switch (diff)
            {
                case Difficulty.Easy: return "简单";
                case Difficulty.Normal: return "普通";
                case Difficulty.Hard: return "困难";
                case Difficulty.Hell: return "地狱";
                default: return "普通";
            }
        }

        private void UpdateDifficultyLabel()
        {
            var (cols, rows) = GetGridSize(_difficulty);
            TxtDifficultyLabel.Text = string.Format("难度：{0}", DifficultyName(_difficulty));
        }

        private void ShowStartScreen()
        {
            StartScreen.Visibility = Visibility.Visible;
            DifficultyScreen.Visibility = Visibility.Collapsed;
            GameScreen.Visibility = Visibility.Collapsed;
            BtnRestart.Visibility = Visibility.Collapsed;
            BtnBackToMenu.Visibility = Visibility.Collapsed;
            TxtDifficulty.Visibility = Visibility.Collapsed;
            TxtStatus.Text = "选择难度后点击「开始游戏」";
        }

        private void ShowDifficultyScreen()
        {
            StartScreen.Visibility = Visibility.Collapsed;
            DifficultyScreen.Visibility = Visibility.Visible;
            GameScreen.Visibility = Visibility.Collapsed;
        }

        private void ShowGameScreen()
        {
            StartScreen.Visibility = Visibility.Collapsed;
            DifficultyScreen.Visibility = Visibility.Collapsed;
            GameScreen.Visibility = Visibility.Visible;
            BtnRestart.Visibility = Visibility.Visible;
            BtnBackToMenu.Visibility = Visibility.Visible;
            TxtDifficulty.Visibility = Visibility.Visible;
            TxtDifficulty.Text = DifficultyName(_difficulty);
        }

        private void BtnStartGame_Click(object sender, RoutedEventArgs e)
        {
            ShowGameScreen();
            StartNewGame();
        }

        private void BtnDifficulty_Click(object sender, RoutedEventArgs e)
        {
            ShowDifficultyScreen();
        }

        private void BtnDifficultyBack_Click(object sender, RoutedEventArgs e)
        {
            ShowStartScreen();
        }

        private void BtnEasy_Click(object sender, RoutedEventArgs e)
        {
            _difficulty = Difficulty.Easy;
            UpdateDifficultyLabel();
            ShowStartScreen();
        }

        private void BtnNormal_Click(object sender, RoutedEventArgs e)
        {
            _difficulty = Difficulty.Normal;
            UpdateDifficultyLabel();
            ShowStartScreen();
        }

        private void BtnHard_Click(object sender, RoutedEventArgs e)
        {
            _difficulty = Difficulty.Hard;
            UpdateDifficultyLabel();
            ShowStartScreen();
        }

        private void BtnHell_Click(object sender, RoutedEventArgs e)
        {
            _difficulty = Difficulty.Hell;
            UpdateDifficultyLabel();
            ShowStartScreen();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            var parent = this.Parent;
            while (parent != null && !(parent is AppWindow))
                parent = LogicalTreeHelper.GetParent(parent);
            if (parent is AppWindow aw)
                aw.CloseWindow();
        }

        private void BtnRestart_Click(object sender, RoutedEventArgs e)
        {
            StartNewGame();
        }

        private void BtnWinRestart_Click(object sender, RoutedEventArgs e)
        {
            StartNewGame();
        }

        private void BtnBackToMenu_Click(object sender, RoutedEventArgs e)
        {
            StopTimer();
            ShowStartScreen();
        }

        private void StartNewGame()
        {
            var (cols, rows) = GetGridSize(_difficulty);
            _cols = cols;
            _rows = rows;
            GenerateMaze();
            DrawMaze();
            ResetPlayer();
            StartTimer();
            TxtStatus.Text = "使用方向键移动，到达右下角即为胜利";
            TxtDifficulty.Text = DifficultyName(_difficulty);
            MazeCanvas.Focus();
        }

        private void MazeCanvas_Loaded(object sender, RoutedEventArgs e)
        {
            MazeCanvas.Focus();
        }

        private void MazeCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.NewSize.Width > 0 && e.NewSize.Height > 0 && _wallN != null)
            {
                DrawMaze();
                PlacePlayer();
                PlaceGoal();
            }
        }

        private void GenerateMaze()
        {
            _wallN = new bool[_cols, _rows];
            _wallS = new bool[_cols, _rows];
            _wallE = new bool[_cols, _rows];
            _wallW = new bool[_cols, _rows];
            _visited = new bool[_cols, _rows];

            for (int x = 0; x < _cols; x++)
            {
                for (int y = 0; y < _rows; y++)
                {
                    _wallN[x, y] = true;
                    _wallS[x, y] = true;
                    _wallE[x, y] = true;
                    _wallW[x, y] = true;
                }
            }

            var rng = new Random();
            var stack = new Stack<(int x, int y)>();
            int startX = 0;
            int startY = 0;
            _visited[startX, startY] = true;
            stack.Push((startX, startY));

            while (stack.Count > 0)
            {
                var (cx, cy) = stack.Peek();
                var neighbors = new List<(int nx, int ny, string dir)>();

                if (cx > 0 && !_visited[cx - 1, cy])
                    neighbors.Add((cx - 1, cy, "W"));
                if (cx < _cols - 1 && !_visited[cx + 1, cy])
                    neighbors.Add((cx + 1, cy, "E"));
                if (cy > 0 && !_visited[cx, cy - 1])
                    neighbors.Add((cx, cy - 1, "N"));
                if (cy < _rows - 1 && !_visited[cx, cy + 1])
                    neighbors.Add((cx, cy + 1, "S"));

                if (neighbors.Count > 0)
                {
                    var (nx, ny, dir) = neighbors[rng.Next(neighbors.Count)];
                    RemoveWall(cx, cy, nx, ny, dir);
                    _visited[nx, ny] = true;
                    stack.Push((nx, ny));
                }
                else
                {
                    stack.Pop();
                }
            }
        }

        private void RemoveWall(int x1, int y1, int x2, int y2, string dir)
        {
            switch (dir)
            {
                case "N":
                    _wallN[x1, y1] = false;
                    _wallS[x2, y2] = false;
                    break;
                case "S":
                    _wallS[x1, y1] = false;
                    _wallN[x2, y2] = false;
                    break;
                case "E":
                    _wallE[x1, y1] = false;
                    _wallW[x2, y2] = false;
                    break;
                case "W":
                    _wallW[x1, y1] = false;
                    _wallE[x2, y2] = false;
                    break;
            }
        }

        private void DrawMaze()
        {
            MazeCanvas.Children.Clear();
            double canvasW = MazeCanvas.ActualWidth;
            double canvasH = MazeCanvas.ActualHeight;
            if (canvasW <= 0 || canvasH <= 0) return;

            _cellW = canvasW / _cols;
            _cellH = canvasH / _rows;

            var wallBrush = new SolidColorBrush(Color.FromArgb(180, 100, 200, 255));
            double wallThickness = Math.Max(1.0, Math.Min(_cellW, _cellH) * 0.06);

            for (int x = 0; x < _cols; x++)
            {
                for (int y = 0; y < _rows; y++)
                {
                    double left = x * _cellW;
                    double top = y * _cellH;

                    if (_wallN[x, y])
                        DrawLine(left, top, left + _cellW, top, wallBrush, wallThickness);

                    if (_wallS[x, y])
                        DrawLine(left, top + _cellH, left + _cellW, top + _cellH, wallBrush, wallThickness);

                    if (_wallW[x, y])
                        DrawLine(left, top, left, top + _cellH, wallBrush, wallThickness);

                    if (_wallE[x, y])
                        DrawLine(left + _cellW, top, left + _cellW, top + _cellH, wallBrush, wallThickness);
                }
            }

            _goalCol = _cols - 1;
            _goalRow = _rows - 1;
            PlaceGoal();
            PlacePlayer();
        }

        private void DrawLine(double x1, double y1, double x2, double y2, Brush brush, double thickness)
        {
            var line = new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = brush,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            MazeCanvas.Children.Add(line);
        }

        private void PlaceGoal()
        {
            if (_goalRect != null)
                MazeCanvas.Children.Remove(_goalRect);

            if (_cellW <= 0 || _cellH <= 0) return;

            double margin = Math.Max(1, _cellW * 0.25);
            _goalRect = new Rectangle
            {
                Width = _cellW - margin * 2,
                Height = _cellH - margin * 2,
                Fill = new SolidColorBrush(Color.FromArgb(120, 255, 215, 0)),
                RadiusX = 2,
                RadiusY = 2,
            };
            Canvas.SetLeft(_goalRect, _goalCol * _cellW + margin);
            Canvas.SetTop(_goalRect, _goalRow * _cellH + margin);
            Panel.SetZIndex(_goalRect, 0);
            MazeCanvas.Children.Add(_goalRect);
        }

        private void PlacePlayer()
        {
            if (_playerRect != null)
                MazeCanvas.Children.Remove(_playerRect);

            if (_cellW <= 0 || _cellH <= 0) return;

            double margin = Math.Max(1, _cellW * 0.2);
            _playerRect = new Rectangle
            {
                Width = _cellW - margin * 2,
                Height = _cellH - margin * 2,
                Fill = new SolidColorBrush(Color.FromRgb(255, 80, 80)),
                RadiusX = 2,
                RadiusY = 2,
            };
            Canvas.SetLeft(_playerRect, _playerCol * _cellW + margin);
            Canvas.SetTop(_playerRect, _playerRow * _cellH + margin);
            Panel.SetZIndex(_playerRect, 10);
            MazeCanvas.Children.Add(_playerRect);
        }

        private void ResetPlayer()
        {
            _playerCol = 0;
            _playerRow = 0;
            _stepCount = 0;
            _elapsedSeconds = 0;
            _gameOver = false;
            WinOverlay.Visibility = Visibility.Collapsed;

            PlacePlayer();
            UpdateHUD();
        }

        private void StartTimer()
        {
            StopTimer();
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        private void StopTimer()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Tick -= Timer_Tick;
                _timer = null;
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_gameOver) return;
            _elapsedSeconds++;
            UpdateHUD();
        }

        private void UpdateHUD()
        {
            TxtTimer.Text = string.Format("时间: {0:D2}:{1:D2}", _elapsedSeconds / 60, _elapsedSeconds % 60);
            TxtSteps.Text = string.Format("步数: {0}", _stepCount);
        }

        private void MazeCanvas_KeyDown(object sender, KeyEventArgs e)
        {
            if (_gameOver) return;
            if (_wallN == null) return;

            int newCol = _playerCol;
            int newRow = _playerRow;

            switch (e.Key)
            {
                case Key.Up:
                case Key.W:
                    if (!_wallN[_playerCol, _playerRow]) newRow--;
                    break;
                case Key.Down:
                case Key.S:
                    if (!_wallS[_playerCol, _playerRow]) newRow++;
                    break;
                case Key.Left:
                case Key.A:
                    if (!_wallW[_playerCol, _playerRow]) newCol--;
                    break;
                case Key.Right:
                case Key.D:
                    if (!_wallE[_playerCol, _playerRow]) newCol++;
                    break;
                default:
                    return;
            }

            if (newCol != _playerCol || newRow != _playerRow)
            {
                _playerCol = newCol;
                _playerRow = newRow;
                _stepCount++;
                PlacePlayer();
                UpdateHUD();
                e.Handled = true;

                if (_playerCol == _goalCol && _playerRow == _goalRow)
                {
                    Win();
                }
            }
        }

        private void TryMovePlayer(int dCol, int dRow)
        {
            if (_gameOver || _wallN == null) return;

            int newCol = _playerCol;
            int newRow = _playerRow;

            if (dRow < 0 && !_wallN[_playerCol, _playerRow]) newRow--;
            else if (dRow > 0 && !_wallS[_playerCol, _playerRow]) newRow++;
            else if (dCol < 0 && !_wallW[_playerCol, _playerRow]) newCol--;
            else if (dCol > 0 && !_wallE[_playerCol, _playerRow]) newCol++;

            if (newCol != _playerCol || newRow != _playerRow)
            {
                _playerCol = newCol;
                _playerRow = newRow;
                _stepCount++;
                PlacePlayer();
                UpdateHUD();

                if (_playerCol == _goalCol && _playerRow == _goalRow)
                    Win();
            }
        }

        private void DPadUp_Click(object sender, RoutedEventArgs e) => TryMovePlayer(0, -1);
        private void DPadDown_Click(object sender, RoutedEventArgs e) => TryMovePlayer(0, 1);
        private void DPadLeft_Click(object sender, RoutedEventArgs e) => TryMovePlayer(-1, 0);
        private void DPadRight_Click(object sender, RoutedEventArgs e) => TryMovePlayer(1, 0);

        private void Win()
        {
            _gameOver = true;
            StopTimer();
            TxtWinStats.Text = string.Format("用时 {0:D2}:{1:D2}  共 {2} 步",
                _elapsedSeconds / 60, _elapsedSeconds % 60, _stepCount);
            WinOverlay.Visibility = Visibility.Visible;
            TxtStatus.Text = "恭喜通关！点击「再来一局」开始新游戏";
        }
    }
}
