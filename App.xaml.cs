using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace Simulate_Win11
{
    /// <summary>
    /// 应用程序入口类。
    /// 负责启动流程控制：显示开机动画、等待动画结束、然后显示主窗口。
    /// 是 WPF 应用程序的生命周期起点。
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// 应用程序启动事件处理。
        /// 执行流程：
        /// 1. 确保资源文件（图标、壁纸）存在。
        /// 2. 显示全屏开机动画（BootScreen）。
        /// 3. 使用 TaskCompletionSource 异步等待开机动画窗口关闭。
        /// 4. 创建并显示主窗口（MainWindow），设置关闭模式。
        /// </summary>
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 确保应用程序所需的图标和壁纸资源已生成
            ResourceGenerator.EnsureResourcesExist();

            // 显示开机动画窗口
            var bootScreen = new BootScreen();
            bootScreen.Show();

            // 创建异步等待源，等待开机动画窗口关闭
            var tcs = new TaskCompletionSource<bool>();
            bootScreen.Closed += (s, args) => tcs.TrySetResult(true);

            // 异步等待开机动画结束
            await tcs.Task;

            // 创建并显示主窗口
            var mainWindow = new MainWindow();
            this.MainWindow = mainWindow;
            mainWindow.Show();

            // 设置应用关闭模式：主窗口关闭时退出应用
            this.ShutdownMode = ShutdownMode.OnMainWindowClose;
        }
    }
}