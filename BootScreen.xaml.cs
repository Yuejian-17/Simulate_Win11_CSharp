using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Simulate_Win11
{
    /// <summary>
    /// 开机动画屏幕。
    /// 实现一个水滴飞过并带有十字光芒的启动动画，最终水滴降落后产生波纹扩散效果。
    /// 动画分为两个阶段：
    /// 1. 水滴沿水平方向飞行，同时四臂十字光芒跟随并脉冲闪烁。
    /// 2. 水滴到达目标位置后落下，撞击产生涟漪扩散，同时背景从灰色渐变为彩色。
    /// 动画结束后等待用户按任意键或点击鼠标继续。
    /// </summary>
    public partial class BootScreen : Window
    {
        private const int Strips = 50;
        private const double X1 = 10;
        private const double Y1 = 75;
        private const double Amplitude = 0.8 * Y1;
        private const double Frequency = 3.0 * Math.PI / X1;
        private const double AngularSpeed = 2.0 * Math.PI * 1.5;
        private const double HalfW = X1 / 2.0;
        private const double Dx = X1 / Strips;

        private Rectangle[][] _strips;
        private DateTime _startTime;
        private bool _running;

        private RectangleGeometry _textClip;
        private double _textWidth;
        private double _textLeft;
        private double _textTop;
        private double _textHeight;

        private EllipseGeometry _colorClip;
        private double _dropTargetX;
        private double _dropTargetY;

        public BootScreen()
        {
            InitializeComponent();
            this.Loaded += BootScreen_Loaded;
        }

        private void BootScreen_Loaded(object sender, RoutedEventArgs e)
        {
            double screenW = MainCanvas.ActualWidth;
            double screenH = MainCanvas.ActualHeight;
            double centerY = screenH / 2.0;

            _dropTargetX = screenW / 2.0;
            _dropTargetY = screenH * 0.75;

            Canvas.SetLeft(DropGroup, -150);
            Canvas.SetTop(DropGroup, centerY);

            SetupBackgrounds(screenW, screenH);
            SetupText();
            SetupPhase2Elements(screenW, screenH);
            CreateGlowArms();
            CreateDrop();
            StartAnimation(screenW);
        }

        private void SetupBackgrounds(double screenW, double screenH)
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var imgPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                baseDir, "..", "..", "OtherFile", "开机动画", "background.png"));

            try
            {
                var colorBitmap = new BitmapImage();
                colorBitmap.BeginInit();
                colorBitmap.UriSource = new Uri(imgPath, UriKind.Absolute);
                colorBitmap.CacheOption = BitmapCacheOption.OnLoad;
                colorBitmap.EndInit();
                colorBitmap.Freeze();

                ColorBg.Source = colorBitmap;

                var grayBitmap = new FormatConvertedBitmap(colorBitmap, PixelFormats.Gray8, null, 0);
                grayBitmap.Freeze();

                GrayBg.Source = grayBitmap;
            }
            catch
            {
            }

            GrayBg.Width = screenW;
            GrayBg.Height = screenH;
            ColorBg.Width = screenW;
            ColorBg.Height = screenH;

            _colorClip = new EllipseGeometry(new Point(_dropTargetX, _dropTargetY), 0, 0);
            ColorBg.Clip = _colorClip;
        }

        private void SetupText()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var fontPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                baseDir, "..", "..", "fonts", "Note-Script-Light-2.ttf"));

            try
            {
                var font = new FontFamily(fontPath + "#Note Script Light");
                RevealText.FontFamily = font;
                NewText.FontFamily = font;
            }
            catch
            {
                RevealText.FontFamily = new FontFamily("Segoe UI Light");
                NewText.FontFamily = new FontFamily("Segoe UI Light");
            }

            RevealText.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            RevealText.Arrange(new Rect(0, 0, RevealText.DesiredSize.Width, RevealText.DesiredSize.Height));

            _textWidth = RevealText.DesiredSize.Width;
            _textHeight = RevealText.DesiredSize.Height;

            if (_textWidth <= 0) { _textWidth = 500; _textHeight = 80; }

            _textLeft = (MainCanvas.ActualWidth - _textWidth) / 2.0;
            _textTop = (MainCanvas.ActualHeight - _textHeight) / 2.0;

            Canvas.SetLeft(RevealText, _textLeft);
            Canvas.SetTop(RevealText, _textTop);

            _textClip = new RectangleGeometry(new Rect(0, 0, 0, _textHeight));
            RevealText.Clip = _textClip;

            NewText.Measure(new Size(MainCanvas.ActualWidth * 0.7, double.PositiveInfinity));
            NewText.Arrange(new Rect(0, 0, NewText.DesiredSize.Width, NewText.DesiredSize.Height));

            double newTextW = NewText.DesiredSize.Width > 0 ? NewText.DesiredSize.Width : 400;
            double newTextH = NewText.DesiredSize.Height > 0 ? NewText.DesiredSize.Height : 60;

            Canvas.SetLeft(NewText, (MainCanvas.ActualWidth - newTextW) / 2.0);
            Canvas.SetTop(NewText, _textTop - newTextH - 30);
            NewText.Width = newTextW;
        }

        private void SetupPhase2Elements(double screenW, double screenH)
        {
            PaintDrop.Opacity = 0;
            double dropScale = 1.8;
            var dropTx = new ScaleTransform(dropScale, dropScale);
            PaintDrop.RenderTransform = dropTx;
            Canvas.SetLeft(PaintDrop, screenW / 2.0 - 10 * dropScale);
            Canvas.SetTop(PaintDrop, -50);

            Ripple.Opacity = 0;
            Canvas.SetLeft(Ripple, _dropTargetX - 10);
            Canvas.SetTop(Ripple, _dropTargetY - 10);
        }

        private void CreateDrop()
        {
            var drop = new Path
            {
                Data = Geometry.Parse(
                    "M10,0 C14,6 18,12 18,16 C18,20.4 14.4,24 10,24 C5.6,24 2,20.4 2,16 C2,12 6,6 10,0Z"),
                Fill = new SolidColorBrush(Color.FromRgb(0x00, 0xBF, 0xFF)),
                Stroke = new SolidColorBrush(Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = 0.3,
                RenderTransformOrigin = new Point(0.5, 0.5),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Color.FromArgb(0xCC, 0x00, 0xBF, 0xFF),
                    BlurRadius = 2,
                    ShadowDepth = 0
                }
            };

            var dropTransform = new TransformGroup();
            dropTransform.Children.Add(new ScaleTransform(0.6, 0.6));
            dropTransform.Children.Add(new RotateTransform(-90));
            drop.RenderTransform = dropTransform;

            Canvas.SetLeft(drop, -2);
            Canvas.SetTop(drop, -2.5);
            Panel.SetZIndex(drop, 3);

            DropGroup.Children.Add(drop);
        }

        private void CreateGlowArms()
        {
            var brush = CreateGlowBrush();
            _strips = new Rectangle[4][];

            for (int arm = 0; arm < 4; arm++)
            {
                var armCanvas = new Canvas
                {
                    Width = X1,
                    Height = Y1,
                    RenderTransformOrigin = new Point(0.5, 1.0)
                };

                armCanvas.RenderTransform = new RotateTransform(arm * 90.0);
                Canvas.SetLeft(armCanvas, -HalfW);
                Canvas.SetTop(armCanvas, -Y1);
                Panel.SetZIndex(armCanvas, 2);

                _strips[arm] = new Rectangle[Strips];
                for (int i = 0; i < Strips; i++)
                {
                    var rect = new Rectangle
                    {
                        Fill = brush,
                        StrokeThickness = 0,
                        Width = Dx,
                        Height = 0
                    };
                    Canvas.SetLeft(rect, i * Dx);
                    Canvas.SetTop(rect, Y1);
                    _strips[arm][i] = rect;
                    armCanvas.Children.Add(rect);
                }

                DropGroup.Children.Add(armCanvas);
            }
        }

        private static LinearGradientBrush CreateGlowBrush()
        {
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0.5, 1),
                EndPoint = new Point(0.5, 0),
                MappingMode = BrushMappingMode.RelativeToBoundingBox
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xE6, 0x00, 0xBF, 0xFF), 0.0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF), 0.75));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1.0));
            brush.Freeze();
            return brush;
        }

        public void StartAnimation(double screenW)
        {
            _startTime = DateTime.UtcNow;
            _running = true;

            var sideSpan = 150;

            var sb = new Storyboard();
            var moveAnim = new DoubleAnimation
            {
                From = -sideSpan,
                To = screenW + sideSpan,
                Duration = TimeSpan.FromSeconds(2.0),
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Storyboard.SetTarget(moveAnim, DropGroup);
            Storyboard.SetTargetProperty(moveAnim, new PropertyPath(Canvas.LeftProperty));

            sb.Children.Add(moveAnim);
            sb.Completed += OnPhase1Complete;

            CompositionTarget.Rendering += OnRendering;
            sb.Begin();
        }

        private void OnPhase1Complete(object sender, EventArgs e)
        {
            _running = false;
            CompositionTarget.Rendering -= OnRendering;

            StartPhase2();
        }

        private void StartPhase2()
        {
            var sb = new Storyboard();

            var grayFade = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.5));
            Storyboard.SetTarget(grayFade, GrayBg);
            Storyboard.SetTargetProperty(grayFade, new PropertyPath(OpacityProperty));
            sb.Children.Add(grayFade);

            var dropYAnim = new DoubleAnimation
            {
                From = -50,
                To = _dropTargetY,
                Duration = TimeSpan.FromSeconds(0.6),
                EasingFunction = new BounceEase { Bounces = 3, Bounciness = 3, EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(dropYAnim, PaintDrop);
            Storyboard.SetTargetProperty(dropYAnim, new PropertyPath(Canvas.TopProperty));
            sb.Children.Add(dropYAnim);

            var dropFade = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.15));
            Storyboard.SetTarget(dropFade, PaintDrop);
            Storyboard.SetTargetProperty(dropFade, new PropertyPath(OpacityProperty));
            sb.Children.Add(dropFade);

            sb.Completed += OnPhase2Complete;
            sb.Begin();
        }

        private void OnPhase2Complete(object sender, EventArgs e)
        {
            StartPhase3();
        }

        private void StartPhase3()
        {
            double screenW = MainCanvas.ActualWidth;
            double screenH = MainCanvas.ActualHeight;
            double diagonal = Math.Sqrt(screenW * screenW + screenH * screenH);

            ColorBg.Opacity = 1;

            var clipRX = new DoubleAnimation(0, diagonal, TimeSpan.FromSeconds(1.2))
            {
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
            };
            _colorClip.BeginAnimation(EllipseGeometry.RadiusXProperty, clipRX);

            var clipRY = new DoubleAnimation(0, diagonal, TimeSpan.FromSeconds(1.2))
            {
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
            };
            _colorClip.BeginAnimation(EllipseGeometry.RadiusYProperty, clipRY);

            var sb = new Storyboard();

            var rippleFadeIn = new DoubleAnimation(0, 0.8, TimeSpan.FromSeconds(0.25));
            Storyboard.SetTarget(rippleFadeIn, Ripple);
            Storyboard.SetTargetProperty(rippleFadeIn, new PropertyPath(OpacityProperty));
            sb.Children.Add(rippleFadeIn);

            double targetScale = diagonal / 20.0;
            var rippleScaleX = new DoubleAnimation(1, targetScale, TimeSpan.FromSeconds(1.2))
            {
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(rippleScaleX, Ripple);
            Storyboard.SetTargetProperty(rippleScaleX,
                new PropertyPath("RenderTransform.(ScaleTransform.ScaleX)"));
            sb.Children.Add(rippleScaleX);

            var rippleScaleY = new DoubleAnimation(1, targetScale, TimeSpan.FromSeconds(1.2))
            {
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(rippleScaleY, Ripple);
            Storyboard.SetTargetProperty(rippleScaleY,
                new PropertyPath("RenderTransform.(ScaleTransform.ScaleY)"));
            sb.Children.Add(rippleScaleY);

            var rippleFadeOut = new DoubleAnimation(0.8, 0, TimeSpan.FromSeconds(0.7))
            {
                BeginTime = TimeSpan.FromSeconds(0.5)
            };
            Storyboard.SetTarget(rippleFadeOut, Ripple);
            Storyboard.SetTargetProperty(rippleFadeOut, new PropertyPath(OpacityProperty));
            sb.Children.Add(rippleFadeOut);

            var paintDropFadeOut = new DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.4))
            {
                BeginTime = TimeSpan.FromSeconds(0.15)
            };
            Storyboard.SetTarget(paintDropFadeOut, PaintDrop);
            Storyboard.SetTargetProperty(paintDropFadeOut, new PropertyPath(OpacityProperty));
            sb.Children.Add(paintDropFadeOut);

            var textScaleX = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.9))
            {
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 }
            };
            Storyboard.SetTarget(textScaleX, NewText);
            Storyboard.SetTargetProperty(textScaleX,
                new PropertyPath("RenderTransform.(ScaleTransform.ScaleX)"));
            sb.Children.Add(textScaleX);

            var textFade = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.5));
            Storyboard.SetTarget(textFade, NewText);
            Storyboard.SetTargetProperty(textFade, new PropertyPath(OpacityProperty));
            sb.Children.Add(textFade);

            sb.Completed += OnPhase3Complete;
            sb.Begin();
        }

        private void OnPhase3Complete(object sender, EventArgs e)
        {
            ShowPressAnyKeyHint();
            this.PreviewKeyDown += (s2, e2) => { this.Close(); };
            this.PreviewMouseLeftButtonDown += (s2, e2) => { this.Close(); };
            this.Focusable = true;
            this.Focus();
        }

        private void ShowPressAnyKeyHint()
        {
            var hint = new TextBlock
            {
                Text = "Press any key to continue",
                Foreground = new SolidColorBrush(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF)),
                FontSize = 16,
                FontWeight = FontWeights.Light,
                FontFamily = new FontFamily("Segoe UI"),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            hint.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            hint.Arrange(new Rect(0, 0, hint.DesiredSize.Width, hint.DesiredSize.Height));
            double hintW = hint.DesiredSize.Width > 0 ? hint.DesiredSize.Width : 200;

            Canvas.SetLeft(hint, (MainCanvas.ActualWidth - hintW) / 2.0);
            Canvas.SetTop(hint, _dropTargetY + 80);
            hint.Width = hintW;
            MainCanvas.Children.Add(hint);

            var fadeAnim = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.8));
            hint.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
        }

        private void OnRendering(object sender, EventArgs e)
        {
            if (!_running) return;

            double elapsed = (DateTime.UtcNow - _startTime).TotalSeconds;
            double phase = AngularSpeed * elapsed;

            for (int arm = 0; arm < 4; arm++)
            {
                for (int i = 0; i < Strips; i++)
                {
                    double x = -HalfW + i * Dx + Dx / 2.0;
                    double waveY = -Y1 + Amplitude * Math.Sin(Frequency * x - phase);
                    double h = Math.Abs(waveY);
                    double top = Y1 + waveY;

                    var r = _strips[arm][i];
                    r.Height = h;
                    Canvas.SetTop(r, top);
                }
            }

            double glowPos = Canvas.GetLeft(DropGroup);
            double clipWidth = Math.Max(0, Math.Min(_textWidth, glowPos - _textLeft));
            _textClip.Rect = new Rect(0, 0, clipWidth, _textHeight);
        }
    }
}
