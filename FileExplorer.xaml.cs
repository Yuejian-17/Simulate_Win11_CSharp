using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;

namespace Simulate_Win11
{
    /// <summary>
    /// 文件浏览器控件。
    /// 模拟 Windows 文件资源管理器，提供虚拟文件系统的浏览功能。
    /// 左侧为目录树（TreeView），右侧为文件列表（ListView），
    /// 支持导航历史（前进/后退）、向上导航、右键菜单（删除/重命名/新建文件夹）。
    /// </summary>
    public partial class FileExplorer : UserControl
    {
        public VirtualFileSystem Vfs { get; private set; }
        public ObservableCollection<VFSListItem> FileItems { get; } = new ObservableCollection<VFSListItem>();

        private VFSFolder _currentFolder;
        private readonly List<VFSFolder> _history = new List<VFSFolder>();
        private int _historyIndex = -1;

        private ContextMenu _fileContextMenu;
        private VFSItem _contextMenuTarget;

        public FileExplorer()
        {
            InitializeComponent();
            FolderTree.SelectedItemChanged += FolderTree_SelectedItemChanged;
            FileList.MouseDoubleClick += FileList_MouseDoubleClick;
            FileList.PreviewMouseRightButtonDown += FileList_PreviewMouseRightButtonDown;
            BtnBack.Click += (s, e) => NavigateBack();
            BtnForward.Click += (s, e) => NavigateForward();
            BtnUp.Click += (s, e) => NavigateUp();
            SetupFileContextMenu();
        }

        /// <summary>加载虚拟文件系统，初始化目录树并导航到根目录。</summary>
        /// <param name="vfs">虚拟文件系统实例。</param>
        public void Load(VirtualFileSystem vfs)
        {
            Vfs = vfs;
            FolderTree.Items.Clear();
            var rootItem = CreateTreeItem(Vfs.Root);
            FolderTree.Items.Add(rootItem);
            rootItem.IsExpanded = true;
            NavigateTo(Vfs.Root);
        }

        /// <summary>导航到指定路径的文件夹。</summary>
        /// <param name="path">虚拟文件夹路径（如 "/Documents"）。</param>
        public void NavigateToFolder(string path)
        {
            if (Vfs == null) return;
            var item = Vfs.GetItem(path);
            if (item is VFSFolder folder)
                NavigateTo(folder);
        }

        /// <summary>
        /// 导航到指定文件夹。
        /// 更新导航历史、文件列表和地址栏。
        /// </summary>
        /// <param name="folder">目标文件夹。</param>
        private void NavigateTo(VFSFolder folder)
        {
            if (_currentFolder == folder) return;

            if (_historyIndex < _history.Count - 1)
                _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);

            _history.Add(folder);
            _historyIndex = _history.Count - 1;
            _currentFolder = folder;

            SelectFolder(folder);
            UpdateToolbarState();
        }

        /// <summary>后退导航：回到历史记录中的上一个文件夹。</summary>
        private void NavigateBack()
        {
            if (_historyIndex > 0)
            {
                _historyIndex--;
                _currentFolder = _history[_historyIndex];
                SelectFolder(_currentFolder);
                UpdateToolbarState();
            }
        }

        /// <summary>前进导航：回到历史记录中的下一个文件夹。</summary>
        private void NavigateForward()
        {
            if (_historyIndex < _history.Count - 1)
            {
                _historyIndex++;
                _currentFolder = _history[_historyIndex];
                SelectFolder(_currentFolder);
                UpdateToolbarState();
            }
        }

        /// <summary>向上导航：导航到当前文件夹的父目录。</summary>
        private void NavigateUp()
        {
            if (_currentFolder?.Parent != null)
                NavigateTo(_currentFolder.Parent);
        }

        private static string FormatPath(string path)
        {
            return path == "/" ? "/根目录" : path;
        }

        private void UpdateToolbarState()
        {
            BtnBack.IsEnabled = _historyIndex > 0;
            BtnForward.IsEnabled = _historyIndex < _history.Count - 1;
            BtnUp.IsEnabled = _currentFolder?.Parent != null;
            AddressBar.Text = FormatPath(_currentFolder?.Path ?? "/");
        }

        private TreeViewItem CreateTreeItem(VFSFolder folder)
        {
            var tvi = new TreeViewItem { Header = FormatPath(folder.Name), Tag = folder };
            foreach (var child in folder.Folders)
            {
                tvi.Items.Add(CreateTreeItem(child));
            }
            tvi.Selected += (s, e) =>
            {
                if (s is TreeViewItem item && item.Tag is VFSFolder f)
                {
                    NavigateTo(f);
                    e.Handled = true;
                }
            };
            return tvi;
        }

        private void SetupFileContextMenu()
        {
            _fileContextMenu = new ContextMenu
            {
                Style = (Style)Application.Current.FindResource("BaseContextMenuStyle")
            };

            var menuItemStyle = (Style)Application.Current.FindResource("MenuItemStyle");
            var menuItemDangerStyle = (Style)Application.Current.FindResource("MenuItemDangerStyle");

            var openItem = new MenuItem { Header = "打开", Style = menuItemStyle };
            openItem.Click += FileContextMenu_Open_Click;

            var deleteItem = new MenuItem { Header = "删除", Style = menuItemDangerStyle };
            deleteItem.Click += FileContextMenu_Delete_Click;

            _fileContextMenu.Items.Add(openItem);
            _fileContextMenu.Items.Add(new Separator());
            _fileContextMenu.Items.Add(deleteItem);
        }

        private void FileList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            var element = e.OriginalSource as DependencyObject;
            while (element != null && !(element is ListViewItem))
            {
                element = System.Windows.Media.VisualTreeHelper.GetParent(element);
            }

            if (element is ListViewItem lvi)
            {
                lvi.IsSelected = true;
                if (lvi.Content is VFSListItem item)
                {
                    _contextMenuTarget = item.Source as VFSItem;
                    _fileContextMenu.PlacementTarget = FileList;
                    _fileContextMenu.IsOpen = true;
                }
            }
            else
            {
                _contextMenuTarget = null;
            }

            e.Handled = true;
        }

        private void OpenFileWithAssociatedApp(VFSFile file)
        {
            var ext = System.IO.Path.GetExtension(file.Name);
            var appName = FileAssociationManager.GetAppForExtension(ext);
            if (!string.IsNullOrEmpty(appName))
            {
                var mainWindow = Application.Current.MainWindow as MainWindow;
                if (mainWindow != null)
                {
                    mainWindow.LaunchAppByName(appName, file.Path);
                    return;
                }
            }
            var content = file.Content ?? "";
            content = content.Length > 2000 ? content.Substring(0, 2000) + "\n...（内容过长已截断）" : content;
            MessageBox.Show(content, file.Name);
        }

        private void FileContextMenu_Open_Click(object sender, RoutedEventArgs e)
        {
            if (_contextMenuTarget is VFSFolder folder)
            {
                NavigateTo(folder);
            }
            else if (_contextMenuTarget is VFSFile file)
            {
                OpenFileWithAssociatedApp(file);
            }
        }

        private void FileContextMenu_Delete_Click(object sender, RoutedEventArgs e)
        {
            if (_contextMenuTarget == null) return;

            var itemType = _contextMenuTarget is VFSFolder ? "文件夹" : "文件";
            var result = MessageBox.Show(
                string.Format("确定要将 \"{0}\" 移动到回收站吗？", _contextMenuTarget.Name),
                "删除" + itemType, MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                Vfs.MoveToTrash(_contextMenuTarget.Path);
                AppExtensions.SaveVfsToDisk();
                if (_currentFolder != null)
                    NavigateTo(_currentFolder);
                _contextMenuTarget = null;
            }
        }

        private void SelectFolder(VFSFolder folder)
        {
            _currentFolder = folder;
            CurrentPath.Text = FormatPath(folder.Path);
            AddressBar.Text = FormatPath(folder.Path);
            FileItems.Clear();
            foreach (var f in folder.Folders.Where(x => !x.IsHidden))
            {
                FileItems.Add(new VFSListItem { Name = f.Name, Type = "文件夹", Source = f });
            }
            foreach (var file in folder.Files.Where(x => !x.IsHidden))
            {
                FileItems.Add(new VFSListItem { Name = file.Name, Type = "文件", Source = file });
            }
        }

        private void FolderTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (FolderTree.SelectedItem is TreeViewItem tvi && tvi.Tag is VFSFolder f)
            {
                NavigateTo(f);
            }
        }

        private void FileList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (FileList.SelectedItem is VFSListItem item)
            {
                if (item.Source is VFSFolder folder)
                {
                    NavigateTo(folder);
                }
                else if (item.Source is VFSFile file)
                {
                    OpenFileWithAssociatedApp(file);
                }
            }
        }

        private void AddressBar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var path = AddressBar.Text.Trim();
                if (string.IsNullOrEmpty(path)) return;
                var item = Vfs.GetItem(path);
                if (item is VFSFolder folder)
                {
                    NavigateTo(folder);
                }
                else if (item is VFSFile)
                {
                    AddressBar.Text = _currentFolder?.Path ?? "/";
                }
                else
                {
                    AddressBar.Text = _currentFolder?.Path ?? "/";
                }
                e.Handled = true;
            }
        }

        public VFSItem GetSelectedItem()
        {
            if (FileList.SelectedItem is VFSListItem dyn) return dyn.Source as VFSItem;
            if (FolderTree.SelectedItem is TreeViewItem tvi && tvi.Tag is VFSFolder f) return f;
            return null;
        }

        public VFSFolder CurrentFolder => _currentFolder;
    }
}
