using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Simulate_Win11
{
    /// <summary>
    /// 回收站应用程序。
    /// 显示已删除的文件/文件夹列表，支持还原单个项目或清空整个回收站。
    /// 直接操作 VirtualFileSystem 的回收站功能。
    /// </summary>
    public partial class RecycleBinApp : UserControl
    {
        /// <summary>
        /// 回收站中已删除项目的列表（绑定到 UI 列表）。
        /// </summary>
        public ObservableCollection<VFSListItem> DeletedItems { get; } = new ObservableCollection<VFSListItem>();

        /// <summary>
        /// 创建回收站应用实例。
        /// </summary>
        public RecycleBinApp()
        {
            InitializeComponent();

            // 绑定列表数据源
            RecycleBinList.ItemsSource = DeletedItems;

            // 绑定按钮事件
            BtnRestore.Click += BtnRestore_Click;
            BtnEmpty.Click += BtnEmpty_Click;

            // 加载时刷新列表
            this.Loaded += (s, e) => RefreshList();
        }

        /// <summary>
        /// 刷新回收站项目列表。
        /// 从 VirtualFileSystem 获取当前所有已删除项目并更新 UI。
        /// </summary>
        public void RefreshList()
        {
            DeletedItems.Clear();
            var items = App.VirtualFileSystem.GetTrashItems();
            foreach (var item in items)
            {
                var type = item is VFSFolder ? "文件夹" : "文件";
                var originalPath = item.DeletedFromPath ?? (item is VFSFolder fd ? fd.Path : "");
                DeletedItems.Add(new VFSListItem
                {
                    Name = item.Name,
                    Type = type,
                    Path = originalPath,
                    Source = item
                });
            }
            TxtItemCount.Text = string.Format("{0} 个项目", items.Count);
        }

        /// <summary>
        /// 还原选中的项目到其原始位置。
        /// </summary>
        private void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            if (RecycleBinList.SelectedItem is VFSListItem selected)
            {
                var item = selected.Source as VFSItem;
                App.VirtualFileSystem.RestoreFromTrash(item);
                RefreshList();
                TxtStatus.Text = string.Format("已还原: {0}", item?.Name);
            }
            else
            {
                TxtStatus.Text = "请先选择要还原的项目";
            }
        }

        /// <summary>
        /// 清空回收站中的所有项目。
        /// 操作前弹出确认对话框防止误操作。
        /// </summary>
        private void BtnEmpty_Click(object sender, RoutedEventArgs e)
        {
            var items = App.VirtualFileSystem.GetTrashItems();
            if (items.Count == 0)
            {
                TxtStatus.Text = "回收站已为空";
                return;
            }

            var result = MessageBox.Show(
                string.Format("确定要永久删除回收站中的 {0} 个项目吗？", items.Count),
                "清空回收站", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                App.VirtualFileSystem.EmptyTrash();
                RefreshList();
                TxtStatus.Text = "回收站已清空";
            }
        }
    }
}