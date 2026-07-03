using System;
using System.Runtime.Serialization;
using System.Linq;

namespace Simulate_Win11
{
    /// <summary>
    /// 虚拟文件系统中的抽象项目基类。
    /// 定义了文件和文件夹共有的属性（名称、父目录、路径、隐藏状态等）。
    /// 是 VFSFile 和 VFSFolder 的父类，提供统一的文件系统树结构支持。
    /// </summary>
    public abstract class VFSItem
    {
        /// <summary>
        /// 文件/文件夹的名称。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 父文件夹引用。根目录项的 Parent 为 null。
        /// </summary>
        public VFSFolder Parent { get; set; }

        /// <summary>
        /// 当此项被删除时，记录其原本所在的路径，用于回收站还原操作。
        /// </summary>
        public string DeletedFromPath { get; set; }

        /// <summary>
        /// 是否为隐藏文件/文件夹。
        /// </summary>
        public bool IsHidden { get; set; }

        /// <summary>
        /// 获取此项的完整路径。
        /// 通过递归拼接父目录路径和当前名称来计算。
        /// </summary>
        public string Path
        {
            get
            {
                if (Parent == null) return Name;
                return System.IO.Path.Combine(Parent.Path, Name);
            }
        }

        /// <summary>
        /// 初始化 VFSItem 实例。
        /// </summary>
        /// <param name="name">文件/文件夹的名称。</param>
        protected VFSItem(string name)
        {
            Name = name;
        }
    }
}