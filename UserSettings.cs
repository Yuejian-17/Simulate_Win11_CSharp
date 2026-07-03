using System;

namespace Simulate_Win11
{
    /// <summary>
    /// 用户设置管理类。
    /// 提供用户名和头像的持久化存储与读取功能。
    /// 采用懒加载模式：首次访问时从 DesktopSettingsStore 加载数据，
    /// 修改时自动将数据持久化到 JSON 文件。
    /// 默认用户名为 "Lyra"，默认头像为 "user_00.jpg"。
    /// </summary>
    public static class UserSettings
    {
        /// <summary>缓存的用户名。</summary>
        private static string _userName;

        /// <summary>缓存的头像文件名。</summary>
        private static string _avatarFile;

        /// <summary>标记是否已从磁盘加载过数据，避免重复加载。</summary>
        private static bool _loaded;

        /// <summary>
        /// 确保设置数据已从磁盘加载。
        /// 仅在首次访问时执行加载，后续访问直接使用缓存值。
        /// 如果加载失败（如文件损坏），则使用默认值。
        /// </summary>
        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            try
            {
                var data = DesktopSettingsStore.Load();
                _userName = !string.IsNullOrEmpty(data.UserName) ? data.UserName : "Lyra";
                _avatarFile = !string.IsNullOrEmpty(data.AvatarFile) ? data.AvatarFile : "user_00.jpg";
            }
            catch
            {
                _userName = "Lyra";
                _avatarFile = "user_00.jpg";
            }
        }

        /// <summary>
        /// 获取或设置用户名。
        /// 设置时自动持久化到磁盘。
        /// </summary>
        public static string UserName
        {
            get
            {
                EnsureLoaded();
                return _userName;
            }
            set
            {
                _userName = value ?? "Lyra";
                Persist();
            }
        }

        /// <summary>
        /// 获取或设置头像文件名（相对于 "/OtherFile/开始菜单/" 目录）。
        /// 设置时自动持久化到磁盘。
        /// </summary>
        public static string AvatarFile
        {
            get
            {
                EnsureLoaded();
                return _avatarFile;
            }
            set
            {
                _avatarFile = value ?? "user_00.jpg";
                Persist();
            }
        }

        /// <summary>
        /// 将当前用户名和头像设置持久化到磁盘的 JSON 文件中。
        /// 内部静默处理异常，确保写入失败不会影响程序运行。
        /// </summary>
        private static void Persist()
        {
            try
            {
                var data = DesktopSettingsStore.Load();
                data.UserName = _userName;
                data.AvatarFile = _avatarFile;
                DesktopSettingsStore.Save(data);
            }
            catch { }
        }
    }
}