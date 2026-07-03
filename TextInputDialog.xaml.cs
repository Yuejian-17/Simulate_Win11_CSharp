using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Simulate_Win11
{
    /// <summary>
    /// 文本输入对话框窗口。
    /// 用于在保存文件时让用户输入文件名并选择目标文件夹。
    /// 包含文件名输入框和虚拟文件系统的目录树浏览器，
    /// 支持回车键快速确认，将选中的文件夹路径与文件名拼接为完整路径返回。
    /// </summary>
    public partial class TextInputDialog : Window
    {
        /// <summary>最终确认的完整文件路径（文件夹路径 + 文件名）。</summary>
        public string ResultText { get; private set; }

        /// <summary>当前在目录树中选中的文件夹路径，默认为根目录 "/"。</summary>
        private string _selectedFolderPath = "/";

        /// <summary>
        /// 创建文本输入对话框。
        /// 自动补全 ".txt" 扩展名，预填默认文件名，并构建目录树。
        /// </summary>
        /// <param name="prompt">提示文本（当前未直接使用，保留扩展）。</param>
        /// <param name="defaultText">默认文件名，默认为 "新文档.txt"。</param>
        public TextInputDialog(string prompt, string defaultText = "")
        {
            InitializeComponent();

            // 确保文件名以 .txt 结尾
            var name = string.IsNullOrEmpty(defaultText) ? "新文档.txt" : defaultText;
            if (!name.EndsWith(".txt", System.StringComparison.OrdinalIgnoreCase))
                name += ".txt";
            TxtFileName.Text = name;
            TxtFileName.Focus();
            TxtFileName.SelectAll();

            // 监听文件名变化以实时更新保存路径预览
            TxtFileName.TextChanged += (s, e) => UpdateSavePath();
            // 回车键快速确认
            TxtFileName.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { Confirm(); e.Handled = true; }
            };

            // 窗口加载后构建目录树并聚焦输入框
            this.Loaded += (s, e) =>
            {
                BuildFolderTree();
                TxtFileName.Focus();
                TxtFileName.SelectAll();
            };

            // 支持点击标题栏拖拽窗口
            this.MouseLeftButtonDown += (s, e) => { if (e.ClickCount == 1) DragMove(); };
        }

        /// <summary>
        /// 从虚拟文件系统中构建目录树视图。
        /// 以根目录为起点，递归展开所有子文件夹。
        /// 默认选中根目录。
        /// </summary>
        private void BuildFolderTree()
        {
            FolderTree.Items.Clear();
            var vfs = AppExtensions.VirtualFileSystem;
            var rootItem = CreateFolderTreeItem(vfs.Root);
            FolderTree.Items.Add(rootItem);
            rootItem.IsExpanded = true;
            rootItem.IsSelected = true;
            _selectedFolderPath = "/";
            UpdateSavePath();
        }

        /// <summary>
        /// 递归创建目录树的单个节点。
        /// 节点被选中时更新当前选中的文件夹路径并刷新预览。
        /// </summary>
        /// <param name="folder">要创建节点的虚拟文件夹。</param>
        /// <returns>构建好的 TreeViewItem 节点。</returns>
        private TreeViewItem CreateFolderTreeItem(VFSFolder folder)
        {
            // 根目录显示为 "/（根目录）"，子目录显示文件夹名称
            var tvi = new TreeViewItem { Header = folder.Name == "/" ? "/（根目录）" : folder.Name, Tag = folder.Path };
            foreach (var child in folder.Children)
            {
                if (child is VFSFolder childFolder)
                {
                    tvi.Items.Add(CreateFolderTreeItem(childFolder));
                }
            }
            tvi.Selected += (s, e) =>
            {
                if (s is TreeViewItem item && item.Tag is string path)
                {
                    _selectedFolderPath = path;
                    UpdateSavePath();
                    e.Handled = true;
                }
            };
            return tvi;
        }

        /// <summary>
        /// 根据当前选中的文件夹和文件名，更新底部的保存路径预览文本。
        /// </summary>
        private void UpdateSavePath()
        {
            var fileName = TxtFileName.Text.Trim();
            if (string.IsNullOrEmpty(fileName)) fileName = "新文档.txt";
            if (!fileName.EndsWith(".txt", System.StringComparison.OrdinalIgnoreCase))
                fileName += ".txt";

            var fullPath = _selectedFolderPath == "/"
                ? "/" + fileName
                : _selectedFolderPath + "/" + fileName;
            TxtSavePath.Text = "保存至: " + fullPath;
        }

        /// <summary>
        /// "确定"按钮点击事件，执行确认操作。
        /// </summary>
        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            Confirm();
        }

        /// <summary>
        /// "取消"按钮点击事件，清空结果并关闭对话框。
        /// </summary>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            ResultText = null;
            DialogResult = false;
        }

        /// <summary>
        /// 确认操作。
        /// 校验文件名非空后，拼接完整路径并通过 DialogResult 返回。
        /// </summary>
        private void Confirm()
        {
            var fileName = TxtFileName.Text.Trim();
            if (string.IsNullOrEmpty(fileName))
            {
                MessageBox.Show("文件名不能为空", "提示");
                return;
            }
            if (!fileName.EndsWith(".txt", System.StringComparison.OrdinalIgnoreCase))
                fileName += ".txt";

            ResultText = _selectedFolderPath == "/"
                ? "/" + fileName
                : _selectedFolderPath + "/" + fileName;
            DialogResult = true;
        }
    }
}
