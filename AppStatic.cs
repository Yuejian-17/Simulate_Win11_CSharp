namespace Simulate_Win11
{
    /// <summary>
    /// App 类的静态扩展部分。
    /// 提供对全局虚拟文件系统（VirtualFileSystem）的便捷访问入口，
    /// 使其他模块无需持有 App 实例即可访问文件系统。
    /// </summary>
    public partial class App
    {
        /// <summary>
        /// 全局唯一的虚拟文件系统实例。
        /// 委托给 AppExtensions.VirtualFileSystem，确保所有模块共享同一个文件系统。
        /// </summary>
        public static VirtualFileSystem VirtualFileSystem => AppExtensions.VirtualFileSystem;
    }
}