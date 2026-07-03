using System;
using System.Collections.Generic;

namespace Simulate_Win11
{
    /// <summary>
    /// 文件关联管理器。
    /// 维护文件扩展名与应用程序之间的映射关系。
    /// 当用户在文件管理器中双击文件时，系统通过此管理器查找对应的应用程序来打开文件。
    /// </summary>
    public static class FileAssociationManager
    {
        /// <summary>
        /// 文件扩展名到应用名称的映射表。
        /// 键为扩展名（如 ".txt"），值为应用名称（如 "记事本"），不区分大小写。
        /// </summary>
        private static readonly Dictionary<string, string> _associations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".txt", "记事本" },
        };

        /// <summary>
        /// 根据文件扩展名获取关联的应用程序名称。
        /// </summary>
        /// <param name="extension">文件扩展名（包含点号，如 ".txt"）。</param>
        /// <returns>关联的应用名称，若未注册则返回 null。</returns>
        public static string GetAppForExtension(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return null;
            _associations.TryGetValue(extension, out var appName);
            return appName;
        }

        /// <summary>
        /// 注册文件扩展名与应用程序的关联关系。
        /// </summary>
        /// <param name="extension">文件扩展名（如 ".md"）。</param>
        /// <param name="appName">应用名称（如 "记事本"）。</param>
        public static void Register(string extension, string appName)
        {
            _associations[extension] = appName;
        }
    }
}