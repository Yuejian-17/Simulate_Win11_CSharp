using System.Windows;

namespace Simulate_Win11
{
    /// <summary>
    /// 文件打开对话框窗口。
    /// 复用 FileExplorer 控件来浏览虚拟文件系统，
    /// 用户选择一个文件后点击确定，返回所选文件的虚拟路径。
    /// 用于记事本等应用的"打开文件"功能。
    /// </summary>
    public partial class FileOpenDialog : Window
    {
        /// <summary>
        /// 用户选择的文件路径。若取消则为 null。
        /// </summary>
        public string SelectedPath { get; private set; }

        /// <summary>
        /// 创建文件打开对话框。
        /// </summary>
        public FileOpenDialog()
        {
            InitializeComponent();

            // 加载虚拟文件系统到文件浏览控件
            Explorer.Load(AppExtensions.VirtualFileSystem);

            // 取消按钮：关闭对话框，返回 false
            BtnCancel.Click += (s, e) => { this.DialogResult = false; };

            // 确定按钮：获取当前选中的文件，设置路径并返回 true
            BtnOk.Click += (s, e) =>
            {
                var si = Explorer.GetSelectedItem();
                if (si is VFSFile file)
                {
                    SelectedPath = file.Path;
                    this.DialogResult = true;
                }
                else
                {
                    MessageBox.Show("请选择一个文件", "提示");
                }
            };
        }
    }
}