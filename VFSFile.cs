using System.Runtime.Serialization;

namespace Simulate_Win11
{
    /// <summary>
    /// 虚拟文件系统中的文件类型。
    /// 继承自 VFSItem，额外包含文件内容（Content）属性，
    /// 用于模拟文本文件的读写操作。
    /// </summary>
    public class VFSFile : VFSItem
    {
        /// <summary>
        /// 文件的文本内容。
        /// 所有虚拟文件均为文本格式，内容以字符串形式存储。
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// 创建虚拟文件实例。
        /// </summary>
        /// <param name="name">文件名。</param>
        public VFSFile(string name) : base(name) { }
    }
}