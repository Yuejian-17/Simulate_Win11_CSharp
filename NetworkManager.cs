using System;

namespace Simulate_Win11
{
    /// <summary>
    /// 网络状态管理器。
    /// 模拟 Windows 网络连接状态，提供 IsConnected 属性用于查询当前网络状态，
    /// 并通过 NetworkStateChanged 事件通知所有订阅者网络状态变化。
    /// 浏览器等应用依赖此管理器实时响应网络连接/断开。
    /// </summary>
    public static class NetworkManager
    {
        /// <summary>
        /// 当前网络连接状态（默认为已连接）。
        /// </summary>
        private static bool _isConnected = true;

        /// <summary>
        /// 网络状态变化事件。参数为当前连接状态（true=已连接，false=已断开）。
        /// 浏览器等组件订阅此事件以实时更新界面提示。
        /// </summary>
        public static event Action<bool> NetworkStateChanged;

        /// <summary>
        /// 获取或设置网络连接状态。
        /// 当值发生变化时，自动触发 NetworkStateChanged 事件。
        /// </summary>
        public static bool IsConnected
        {
            get => _isConnected;
            set
            {
                if (_isConnected != value)
                {
                    _isConnected = value;
                    NetworkStateChanged?.Invoke(_isConnected);
                }
            }
        }
    }
}