using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Simulate_Win11
{
    /// <summary>
    /// 应用窗口控件。
    /// 模拟 Windows 窗口，包含标题栏、最小化/最大化/关闭按钮，
    /// 以及自定义内容区域。支持拖拽移动、调整大小、最小化还原动画。
    /// 实现了 INotifyPropertyChanged 以便于数据绑定。
    /// </summary>
    public partial class AppWindow : UserControl
    {
        /// <summary>窗口标题（依赖属性），变更时自动更新标题栏文本。</summary>
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title), typeof(string), typeof(AppWindow), new PropertyMetadata("App Window", OnTitleChanged));

        /// <summary>获取或设置窗口标题。</summary>
        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>窗口存储的左侧坐标（用于最小化还原）。</summary>
        public double StoredLeft { get; set; }

        /// <summary>窗口存储的顶部坐标（用于最小化还原）。</summary>
        public double StoredTop { get; set; }

        /// <summary>窗口存储的宽度（用于最大化还原）。</summary>
        public double StoredWidth { get; set; }

        /// <summary>窗口存储的高度（用于最大化还原）。</summary>
        public double StoredHeight { get; set; }

        /// <summary>
        /// 触发窗口关闭事件，请求宿主从画布移除此窗口。
        /// </summary>
        public void CloseWindow()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// 存储当前窗口位置和尺寸（在最小化/最大化之前调用）。
        /// </summary>
        public void StorePosition()
        {
            StoredLeft = Canvas.GetLeft(this);
            StoredTop = Canvas.GetTop(this);
            StoredWidth = double.IsNaN(Width) ? ActualWidth : Width;
            StoredHeight = double.IsNaN(Height) ? ActualHeight : Height;
            if (double.IsNaN(StoredLeft)) StoredLeft = 50;
            if (double.IsNaN(StoredTop)) StoredTop = 50;
        }

        /// <summary>
        /// 创建最小化动画。
        /// 窗口缩放至 5%、移向任务栏中心位置、淡出。
        /// </summary>
        /// <param name="canvas">宿主画布，用于计算任务栏位置。</param>
        /// <returns>可播放的 Storyboard 动画。</returns>
        public Storyboard CreateMinimizeAnimation(Canvas canvas)
        {
            StorePosition();
            double targetX = StoredLeft + StoredWidth / 2;
            double targetY = canvas.ActualHeight - 24;

            double translateX = targetX - StoredLeft - StoredWidth / 2;
            double translateY = targetY - StoredTop - StoredHeight;

            var sb = new Storyboard();

            var scaleXAnim = new DoubleAnimation(1, 0.05, TimeSpan.FromMilliseconds(250))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(scaleXAnim, WinScale);
            Storyboard.SetTargetProperty(scaleXAnim, new PropertyPath(ScaleTransform.ScaleXProperty));
            sb.Children.Add(scaleXAnim);

            var scaleYAnim = new DoubleAnimation(1, 0.05, TimeSpan.FromMilliseconds(250))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(scaleYAnim, WinScale);
            Storyboard.SetTargetProperty(scaleYAnim, new PropertyPath(ScaleTransform.ScaleYProperty));
            sb.Children.Add(scaleYAnim);

            var translateXAnim = new DoubleAnimation(0, translateX, TimeSpan.FromMilliseconds(250))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(translateXAnim, WinTranslate);
            Storyboard.SetTargetProperty(translateXAnim, new PropertyPath(TranslateTransform.XProperty));
            sb.Children.Add(translateXAnim);

            var translateYAnim = new DoubleAnimation(0, translateY, TimeSpan.FromMilliseconds(250))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(translateYAnim, WinTranslate);
            Storyboard.SetTargetProperty(translateYAnim, new PropertyPath(TranslateTransform.YProperty));
            sb.Children.Add(translateYAnim);

            var opacityAnim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(opacityAnim, this);
            Storyboard.SetTargetProperty(opacityAnim, new PropertyPath(UIElement.OpacityProperty));
            sb.Children.Add(opacityAnim);

            return sb;
        }

        /// <summary>
        /// 创建还原动画。
        /// 从任务栏位置放大还原到存储的原始位置，从透明淡入。
        /// 调用前需设置窗口的缩放和位移初始值。
        /// </summary>
        /// <param name="canvas">宿主画布。</param>
        /// <returns>可播放的 Storyboard 动画。</returns>
        public Storyboard CreateRestoreAnimation(Canvas canvas)
        {
            double fromX = StoredLeft + StoredWidth / 2;
            double fromY = canvas.ActualHeight - 24;
            double translateX = fromX - StoredLeft - StoredWidth / 2;
            double translateY = fromY - StoredTop - StoredHeight;

            WinScale.ScaleX = 0.05;
            WinScale.ScaleY = 0.05;
            WinTranslate.X = translateX;
            WinTranslate.Y = translateY;
            Opacity = 0;

            var sb = new Storyboard();

            var scaleXAnim = new DoubleAnimation(0.05, 1, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(scaleXAnim, WinScale);
            Storyboard.SetTargetProperty(scaleXAnim, new PropertyPath(ScaleTransform.ScaleXProperty));
            sb.Children.Add(scaleXAnim);

            var scaleYAnim = new DoubleAnimation(0.05, 1, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(scaleYAnim, WinScale);
            Storyboard.SetTargetProperty(scaleYAnim, new PropertyPath(ScaleTransform.ScaleYProperty));
            sb.Children.Add(scaleYAnim);

            var translateXAnim = new DoubleAnimation(translateX, 0, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(translateXAnim, WinTranslate);
            Storyboard.SetTargetProperty(translateXAnim, new PropertyPath(TranslateTransform.XProperty));
            sb.Children.Add(translateXAnim);

            var translateYAnim = new DoubleAnimation(translateY, 0, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(translateYAnim, WinTranslate);
            Storyboard.SetTargetProperty(translateYAnim, new PropertyPath(TranslateTransform.YProperty));
            sb.Children.Add(translateYAnim);

            var opacityAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(250))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(opacityAnim, this);
            Storyboard.SetTargetProperty(opacityAnim, new PropertyPath(UIElement.OpacityProperty));
            sb.Children.Add(opacityAnim);

            Canvas.SetLeft(this, StoredLeft);
            Canvas.SetTop(this, StoredTop);

            return sb;
        }

        public void ResetTransform()
        {
            WinScale.ScaleX = 1;
            WinScale.ScaleY = 1;
            WinTranslate.X = 0;
            WinTranslate.Y = 0;
            Opacity = 1;
        }

        private bool isMaximized = false;

        public AppWindow()
        {
            InitializeComponent();
            TitleBar.MouseLeftButtonDown += TitleBar_MouseLeftButtonDown;
            CloseButton.Click += (s, e) => CloseRequested?.Invoke(this, System.EventArgs.Empty);
            MinButton.Click += (s, e) => MinimizeRequested?.Invoke(this, System.EventArgs.Empty);
            MaxButton.Click += (s, e) => ToggleMaximize();
        }

        // 将内容放入窗口的内容承载区
        public void SetContent(UIElement content)
        {
            if (PART_ContentHost != null)
            {
                PART_ContentHost.Content = content;
            }
        }

        public event System.EventHandler CloseRequested;
        public event System.EventHandler MinimizeRequested;
        public event System.EventHandler MaximizeToggled;

        private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is AppWindow w && w.TitleTextBlock != null)
            {
                w.TitleTextBlock.Text = e.NewValue as string;
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }

            // begin drag: move parent Canvas child
            var parent = VisualTreeHelper.GetParent(this);
            while (parent != null && !(parent is Canvas))
            {
                parent = VisualTreeHelper.GetParent(parent);
            }

            if (parent is Canvas canvas)
            {
                isDragging = true;
                lastPos = e.GetPosition(canvas);
                this.CaptureMouse();
            }
        }

        private bool isDragging = false;
        private Point lastPos;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (isDragging)
            {
                var canvas = VisualTreeHelper.GetParent(this) as Canvas;
                if (canvas == null) return;
                var pos = e.GetPosition(canvas);
                var dx = pos.X - lastPos.X;
                var dy = pos.Y - lastPos.Y;
                lastPos = pos;

                double left = Canvas.GetLeft(this);
                double top = Canvas.GetTop(this);
                if (double.IsNaN(left)) left = 0;
                if (double.IsNaN(top)) top = 0;
                Canvas.SetLeft(this, left + dx);
                Canvas.SetTop(this, top + dy);
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (isDragging)
            {
                isDragging = false;
                this.ReleaseMouseCapture();
            }
        }

        private void ToggleMaximize()
        {
            isMaximized = !isMaximized;
            MaximizeToggled?.Invoke(this, System.EventArgs.Empty);
            if (isMaximized)
            {
                // simple maximize: stretch to parent canvas bounds
                var canvas = VisualTreeHelper.GetParent(this) as Canvas;
                if (canvas != null)
                {
                    Canvas.SetLeft(this, 0);
                    Canvas.SetTop(this, 0);
                    this.Width = canvas.ActualWidth;
                    this.Height = canvas.ActualHeight - 48; // leave taskbar
                }
            }
            else
            {
                this.Width = StoredWidth > 0 ? StoredWidth : 1200;
                this.Height = StoredHeight > 0 ? StoredHeight : 1200;
            }
        }

        private void TitleButton_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is Button btn)
                btn.Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#30FFFFFF"));
        }

        private void TitleButton_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is Button btn)
                btn.Background = Brushes.Transparent;
        }

        private void CloseButton_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is Button btn)
            {
                btn.Background = new SolidColorBrush(Colors.IndianRed);
                btn.Foreground = Brushes.White;
            }
        }

        private void CloseButton_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is Button btn)
            {
                btn.Background = Brushes.Transparent;
                btn.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));
            }
        }
    }
}