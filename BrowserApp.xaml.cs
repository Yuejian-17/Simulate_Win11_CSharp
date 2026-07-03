using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;

namespace Simulate_Win11
{
    /// <summary>
    /// 浏览器应用程序。
    /// 基于 Microsoft Edge WebView2 控件实现完整的网页浏览功能。
    /// 支持地址栏导航、前进/后退、刷新，以及网络状态检测。
    /// 当网络断开时显示"网络已断开"提示，网络恢复时自动重新导航。
    /// </summary>
    public partial class BrowserApp : UserControl, IApp
    {
        /// <summary>应用标题，显示在窗口标题栏。</summary>
        public string Title { get; set; } = "Browser";

        /// <summary>
        /// 创建浏览器应用实例。
        /// 初始化 WebView2 控件并订阅网络状态变化。
        /// </summary>
        public BrowserApp()
        {
            InitializeComponent();
            InitializeWebView();
            SubscribeToNetworkChanges();
        }

        /// <summary>
        /// 订阅网络状态变化事件。
        /// 当网络连接或断开时，自动更新界面显示。
        /// 在控件卸载时取消订阅以避免内存泄漏。
        /// </summary>
        private void SubscribeToNetworkChanges()
        {
            NetworkManager.NetworkStateChanged += OnNetworkStateChanged;

            this.Unloaded += (s, e) =>
            {
                NetworkManager.NetworkStateChanged -= OnNetworkStateChanged;
            };
        }

        /// <summary>
        /// 网络状态变化回调。
        /// 连接时：隐藏断开提示，显示 WebView 并导航到 bing.com。
        /// 断开时：显示断开提示，隐藏 WebView。
        /// </summary>
        private void OnNetworkStateChanged(bool isConnected)
        {
            Dispatcher.Invoke(() =>
            {
                if (isConnected)
                {
                    TxtDisconnected.Visibility = Visibility.Collapsed;
                    WebView.Visibility = Visibility.Visible;
                    if (WebView.Source == null)
                        Navigate("https://www.bing.com");
                }
                else
                {
                    TxtDisconnected.Visibility = Visibility.Visible;
                    WebView.Visibility = Visibility.Collapsed;
                }
            });
        }

        /// <summary>
        /// 初始化 WebView2 控件。
        /// 创建 CoreWebView2 环境，设置事件处理（导航完成、URL 变化等），
        /// 最后导航到 bing.com 首页。
        /// </summary>
        private async void InitializeWebView()
        {
            TxtStatus.Text = "正在初始化 WebView2...";

            // 创建 WebView2 环境并确保核心就绪
            var env = await CoreWebView2Environment.CreateAsync();
            await WebView.EnsureCoreWebView2Async(env);

            // WebView2 初始化完成事件
            WebView.CoreWebView2InitializationCompleted += (s, e) =>
            {
                if (e.IsSuccess)
                {
                    TxtStatus.Text = "就绪";
                }
                else
                {
                    TxtStatus.Text = "WebView2 初始化失败: " + e.InitializationException?.Message;
                }
            };

            // 页面 URL 变化时同步到地址栏
            WebView.SourceChanged += (s, e) =>
            {
                Dispatcher.Invoke(() =>
                {
                    AddressBox.Text = WebView.Source?.ToString() ?? string.Empty;
                });
            };

            // 导航完成事件：更新状态栏和前进/后退按钮状态
            WebView.NavigationCompleted += (s, e) =>
            {
                Dispatcher.Invoke(() =>
                {
                    TxtStatus.Text = e.IsSuccess ? "加载完成" : "加载失败";
                    BtnBack.IsEnabled = WebView.CanGoBack;
                    BtnForward.IsEnabled = WebView.CanGoForward;
                });
            };

            // 导航开始事件：显示加载中状态
            WebView.NavigationStarting += (s, e) =>
            {
                Dispatcher.Invoke(() =>
                {
                    TxtStatus.Text = "正在加载...";
                });
            };

            // 默认导航到必应搜索
            Navigate("https://www.bing.com");
        }

        /// <summary>
        /// 导航到指定的 URL。
        /// 自动补全 http/https 协议前缀。
        /// 如果网络已断开，则显示断开提示。
        /// </summary>
        /// <param name="url">目标 URL。</param>
        private void Navigate(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;

            if (!NetworkManager.IsConnected)
            {
                TxtDisconnected.Visibility = Visibility.Visible;
                WebView.Visibility = Visibility.Collapsed;
                return;
            }

            TxtDisconnected.Visibility = Visibility.Collapsed;
            WebView.Visibility = Visibility.Visible;

            // 自动补全协议前缀
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                && !url.Contains("://"))
            {
                url = "https://" + url;
            }

            try
            {
                WebView.Source = new Uri(url);
            }
            catch
            {
                TxtStatus.Text = "导航失败";
            }
        }

        /// <summary>
        /// 地址栏回车事件：导航到输入的 URL。
        /// </summary>
        private void AddressBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                Navigate(AddressBox.Text);
            }
        }

        /// <summary>前往按钮点击：导航到地址栏中的 URL。</summary>
        private void BtnGo_Click(object sender, RoutedEventArgs e)
        {
            Navigate(AddressBox.Text);
        }

        /// <summary>后退按钮：返回上一页。</summary>
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (WebView.CanGoBack)
                WebView.GoBack();
        }

        /// <summary>前进按钮：前进到下一页。</summary>
        private void BtnForward_Click(object sender, RoutedEventArgs e)
        {
            if (WebView.CanGoForward)
                WebView.GoForward();
        }

        /// <summary>刷新按钮：重新加载当前页面。</summary>
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            if (NetworkManager.IsConnected)
                WebView.Reload();
        }
    }
}