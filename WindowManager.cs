using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace Simulate_Win11
{
    /// <summary>
    /// 窗口管理器。
    /// 负责管理桌面上所有应用窗口（AppWindow）的生命周期，
    /// 包括添加、移除、最小化、还原以及 Z 轴层级管理。
    /// 实现了 INotifyPropertyChanged 以支持数据绑定，
    /// 维护一个活动窗口引用用于任务栏高亮。
    /// </summary>
    public class WindowManager : INotifyPropertyChanged
    {
        /// <summary>所有窗口所在的画布容器。</summary>
        private readonly Canvas _canvas;

        /// <summary>当前管理的所有窗口集合（支持数据绑定）。</summary>
        public ObservableCollection<AppWindow> Windows { get; } = new ObservableCollection<AppWindow>();

        /// <summary>当前活动（聚焦）的窗口。</summary>
        private AppWindow _activeWindow;
        public AppWindow ActiveWindow
        {
            get => _activeWindow;
            private set
            {
                if (_activeWindow != value)
                {
                    _activeWindow = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActiveWindow)));
                }
            }
        }

        /// <summary>
        /// 创建窗口管理器。
        /// </summary>
        /// <param name="canvas">桌面上用于承载窗口的画布。</param>
        public WindowManager(Canvas canvas)
        {
            _canvas = canvas;
        }

        /// <summary>
        /// 添加一个新窗口到桌面。
        /// 设置其初始位置，注册事件处理（关闭、最小化、最大化等），
        /// 并将其置于所有窗口的最顶层。
        /// </summary>
        /// <param name="win">要添加的应用窗口。</param>
        /// <param name="left">初始 X 坐标，默认 50。</param>
        /// <param name="top">初始 Y 坐标，默认 50。</param>
        public void AddWindow(AppWindow win, double left = 50, double top = 50)
        {
            if (!Windows.Contains(win))
            {
                Windows.Add(win);
                _canvas.Children.Add(win);
                Canvas.SetLeft(win, left);
                Canvas.SetTop(win, top);
                win.ResetTransform();
                BringToFront(win);

                // 注册窗口事件：点击聚焦、关闭、最小化、最大化
                win.MouseLeftButtonDown += (s, e) => BringToFront(win);
                win.CloseRequested += (s, e) => RemoveWindow(win);
                win.MinimizeRequested += (s, e) => MinimizeWindow(win);
                win.MaximizeToggled += (s, e) => BringToFront(win);
            }
        }

        /// <summary>
        /// 从桌面移除一个窗口。
        /// 如果移除的是当前活动窗口，则自动切换到最后一个窗口。
        /// </summary>
        /// <param name="win">要移除的应用窗口。</param>
        public void RemoveWindow(AppWindow win)
        {
            if (Windows.Contains(win))
            {
                Windows.Remove(win);
                _canvas.Children.Remove(win);
                if (ActiveWindow == win) ActiveWindow = Windows.LastOrDefault();
            }
        }

        /// <summary>
        /// 将指定窗口置于最顶层（Z 轴），并设为活动窗口。
        /// </summary>
        /// <param name="win">要置顶的窗口。</param>
        public void BringToFront(AppWindow win)
        {
            if (!_canvas.Children.Contains(win)) return;
            // 找到当前最大的 ZIndex 值，将窗口置于其上一层
            int maxZ = 0;
            foreach (UIElement child in _canvas.Children)
            {
                int z = Panel.GetZIndex(child);
                if (z > maxZ) maxZ = z;
            }
            Panel.SetZIndex(win, maxZ + 1);
            ActiveWindow = win;
        }

        /// <summary>
        /// 最小化窗口：播放缩小动画并向任务栏方向移动，
        /// 动画结束后从画布中移除窗口。
        /// </summary>
        /// <param name="win">要最小化的窗口。</param>
        public void MinimizeWindow(AppWindow win)
        {
            if (!_canvas.Children.Contains(win)) return;

            var sb = win.CreateMinimizeAnimation(_canvas);
            sb.Completed += (s, e) =>
            {
                if (_canvas.Children.Contains(win))
                {
                    _canvas.Children.Remove(win);
                    if (ActiveWindow == win)
                        ActiveWindow = Windows.Where(w => _canvas.Children.Contains(w)).LastOrDefault();
                }
            };
            sb.Begin();
        }

        /// <summary>
        /// 从任务栏恢复一个之前被最小化的窗口。
        /// 使用存储的位置重建窗口，并播放反转的缩放动画。
        /// </summary>
        /// <param name="win">要恢复的窗口。</param>
        /// <param name="left">默认 X 坐标（当 StoredLeft 无效时使用）。</param>
        /// <param name="top">默认 Y 坐标（当 StoredTop 无效时使用）。</param>
        public void RestoreWindow(AppWindow win, double left = 100, double top = 100)
        {
            if (_canvas.Children.Contains(win)) return;

            // 如果存储的位置无效，使用默认位置
            if (double.IsNaN(win.StoredLeft) || win.StoredLeft == 0)
            {
                win.StoredLeft = left;
                win.StoredTop = top;
            }

            _canvas.Children.Add(win);
            Canvas.SetLeft(win, win.StoredLeft);
            Canvas.SetTop(win, win.StoredTop);

            var sb = win.CreateRestoreAnimation(_canvas);
            sb.Completed += (s, e) =>
            {
                win.ResetTransform();
                BringToFront(win);
            };
            sb.Begin();
        }

        /// <summary>属性变化通知事件，用于绑定活动窗口变化。</summary>
        public event PropertyChangedEventHandler PropertyChanged;
    }
}
