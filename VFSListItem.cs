namespace Simulate_Win11
{
    /// <summary>
    /// 虚拟文件系统列表项的视图模型。
    /// 用于在文件管理器（FileExplorer）中展示文件/文件夹条目，
    /// 包含名称、类型、路径等用于 UI 绑定的信息。
    /// </summary>
    public class VFSListItem
    {
        /// <summary>
        /// 文件/文件夹的显示名称。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 项目的类型描述（如 "File" 或 "Folder"）。
        /// </summary>
        public string Type { get; set; }

        /// <summary>
        /// 项目的完整虚拟路径。
        /// </summary>
        public string Path { get; set; }

        /// <summary>
        /// 指向原始 VFSItem 的引用，用于后续操作（如打开、删除）。
        /// </summary>
        public VFSItem Source { get; set; }
    }
}