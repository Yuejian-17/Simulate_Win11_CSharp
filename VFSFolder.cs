using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace Simulate_Win11
{
    /// <summary>
    /// 虚拟文件系统中的文件夹类型。
    /// 继承自 VFSItem，可以包含子文件和子文件夹，
    /// 提供文件夹的创建、查找、删除等操作。
    /// 与 VFSFile 共同构成虚拟文件系统的树状结构。
    /// </summary>
    public class VFSFolder : VFSItem
    {
        /// <summary>
        /// 文件夹中包含的所有子项（文件或文件夹）的列表。
        /// </summary>
        public List<VFSItem> Children { get; set; } = new List<VFSItem>();

        /// <summary>
        /// 创建文件夹实例。
        /// </summary>
        /// <param name="name">文件夹名称。</param>
        public VFSFolder(string name) : base(name) { }

        /// <summary>
        /// 获取所有子文件夹（过滤掉文件类型）。
        /// </summary>
        public IEnumerable<VFSFolder> Folders => Children.OfType<VFSFolder>();

        /// <summary>
        /// 获取所有子文件（过滤掉文件夹类型）。
        /// </summary>
        public IEnumerable<VFSFile> Files => Children.OfType<VFSFile>();

        /// <summary>
        /// 在当前文件夹下创建子文件夹。
        /// </summary>
        /// <param name="name">子文件夹名称。</param>
        /// <returns>新创建的文件夹实例。</returns>
        public VFSFolder CreateFolder(string name)
        {
            var f = new VFSFolder(name) { Parent = this };
            Children.Add(f);
            return f;
        }

        /// <summary>
        /// 在当前文件夹下创建文件。
        /// </summary>
        /// <param name="name">文件名。</param>
        /// <param name="content">文件的初始文本内容，默认为空字符串。</param>
        /// <returns>新创建的文件实例。</returns>
        public VFSFile CreateFile(string name, string content = "")
        {
            var file = new VFSFile(name) { Parent = this, Content = content };
            Children.Add(file);
            return file;
        }

        /// <summary>
        /// 从文件夹中移除指定子项（文件或文件夹）。
        /// </summary>
        /// <param name="item">要移除的项。</param>
        public void Remove(VFSItem item)
        {
            if (Children.Remove(item))
            {
                item.Parent = null;
            }
        }

        /// <summary>
        /// 按名称查找子项（不区分大小写）。
        /// </summary>
        /// <param name="name">要查找的子项名称。</param>
        /// <returns>找到的第一个匹配项，未找到则返回 null。</returns>
        public VFSItem Find(string name)
        {
            return Children.FirstOrDefault(c => c.Name == name);
        }
    }
}