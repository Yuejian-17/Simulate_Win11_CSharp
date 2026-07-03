namespace Simulate_Win11
{
    /// <summary>
    /// 应用程序接口。
    /// 所有模拟桌面应用程序（记事本、终端、浏览器等）都需要实现此接口，
    /// 提供统一的标题属性供窗口管理器使用。
    /// </summary>
    public interface IApp
    {
        /// <summary>
        /// 应用程序的标题，显示在窗口标题栏中。
        /// </summary>
        string Title { get; set; }
    }
}