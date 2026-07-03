using System;
using System.IO;
using System.Text;
using System.Windows;

namespace Simulate_Win11
{
    /// <summary>
    /// 应用程序扩展/工具类。
    /// 提供虚拟文件系统的全局实例和持久化（JSON 序列化/反序列化）功能，
    /// 以及文件的读取、写入、删除、回收站操作等便捷方法。
    /// </summary>
    public static class AppExtensions
    {
        /// <summary>全局唯一的虚拟文件系统实例。</summary>
        private static VirtualFileSystem _vfs = new VirtualFileSystem();

        /// <summary>
        /// 获取全局虚拟文件系统实例。
        /// </summary>
        public static VirtualFileSystem VirtualFileSystem => _vfs;

        /// <summary>
        /// 获取虚拟文件系统持久化文件（vfs.json）的完整路径。
        /// 文件存储在应用程序运行目录下。
        /// </summary>
        private static string GetVfsFilePath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vfs.json");
        }

        /// <summary>
        /// 从磁盘的 vfs.json 文件加载虚拟文件系统数据。
        /// 如果文件不存在或加载失败，则静默跳过。
        /// </summary>
        public static void LoadVfsFromDisk()
        {
            var path = GetVfsFilePath();
            if (!File.Exists(path)) return;
            try
            {
                var json = File.ReadAllText(path, Encoding.UTF8);
                _vfs.LoadFromJson(json);
            }
            catch { }
        }

        /// <summary>
        /// 将当前虚拟文件系统数据持久化到磁盘的 vfs.json 文件。
        /// </summary>
        public static void SaveVfsToDisk()
        {
            var path = GetVfsFilePath();
            try
            {
                var json = _vfs.SerializeToJson();
                File.WriteAllText(path, json, Encoding.UTF8);
            }
            catch { }
        }

        /// <summary>
        /// 读取指定虚拟路径的文件内容。
        /// </summary>
        /// <param name="path">虚拟文件的完整路径。</param>
        /// <returns>文件的文本内容，若文件不存在则返回 null。</returns>
        public static string ReadFile(string path)
        {
            var item = _vfs.GetItem(path) as VFSFile;
            return item?.Content;
        }

        /// <summary>
        /// 写入或创建虚拟文件。
        /// 如果文件已存在则更新内容，否则创建新文件。
        /// 写入后自动保存到磁盘。
        /// </summary>
        /// <param name="path">虚拟文件的完整路径。</param>
        /// <param name="content">要写入的文本内容。</param>
        public static void WriteFile(string path, string content)
        {
            var item = _vfs.GetItem(path) as VFSFile;
            if (item != null)
            {
                item.Content = content;
            }
            else
            {
                _vfs.CreateFile(path, content);
            }
            SaveVfsToDisk();
        }

        /// <summary>
        /// 将指定路径的文件/文件夹移动到回收站。
        /// 操作后自动保存到磁盘。
        /// </summary>
        /// <param name="path">要删除的文件/文件夹路径。</param>
        public static void DeleteVfsItem(string path)
        {
            _vfs.MoveToTrash(path);
            SaveVfsToDisk();
        }

        /// <summary>
        /// 从回收站还原指定的文件/文件夹到其原始位置。
        /// 操作后自动保存到磁盘。
        /// </summary>
        /// <param name="item">要还原的 VFSItem。</param>
        public static void RestoreVfsItem(VFSItem item)
        {
            _vfs.RestoreFromTrash(item);
            SaveVfsToDisk();
        }

        /// <summary>
        /// 清空回收站中的所有项目。
        /// 操作后自动保存到磁盘。
        /// </summary>
        public static void EmptyVfsRecycleBin()
        {
            _vfs.EmptyTrash();
            SaveVfsToDisk();
        }
    }
}