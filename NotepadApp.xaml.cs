using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Simulate_Win11
{
    /// <summary>
    /// 记事本应用程序。
    /// 实现基本的文本编辑功能，包括新建、打开、保存文件，
    /// 以及状态栏显示行/列/字符数。通过 IApp 接口与主窗口集成。
    /// 支持 Ctrl+S 快捷键保存，并跟踪文件的修改状态。
    /// </summary>
    public partial class NotepadApp : UserControl, IApp
    {
        /// <summary>应用程序标题，显示在窗口标题栏。</summary>
        public string Title { get; set; } = "记事本";

        /// <summary>当前打开文件的虚拟路径。null 表示未命名新文件。</summary>
        private string _currentPath = null;

        /// <summary>标记文件是否已被修改（用于显示 "*" 标识）。</summary>
        private bool _isDirty = false;

        /// <summary>
        /// 初始化记事本界面，绑定菜单事件、编辑器事件和快捷键。
        /// </summary>
        public NotepadApp()
        {
            InitializeComponent();
            // 菜单栏事件绑定
            MenuNew.Click += (s, e) => NewFile();
            MenuOpen.Click += (s, e) => OpenFile();
            MenuSave.Click += (s, e) => SaveFile();
            MenuExit.Click += (s, e) => CloseHostWindow();
            // 编辑器内容变化时标记为脏、更新标题和状态栏
            Editor.TextChanged += (s, e) => { _isDirty = true; UpdateTitle(); UpdateStatusBar(); };
            Editor.SelectionChanged += (s, e) => UpdateStatusBar();
            // Ctrl+S 快捷键保存
            Editor.PreviewKeyDown += Editor_PreviewKeyDown;
            UpdateTitle();
        }

        /// <summary>
        /// 处理编辑器中的按键事件。
        /// 拦截 Ctrl+S 组合键执行保存操作。
        /// </summary>
        private void Editor_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                SaveFile();
                e.Handled = true;
            }
        }

        /// <summary>
        /// 更新窗口标题，格式为 "文件名 *"（* 表示有未保存修改）。
        /// 同时同步到宿主 AppWindow 的标题。
        /// </summary>
        private void UpdateTitle()
        {
            var name = string.IsNullOrEmpty(_currentPath) ? "未命名" : _currentPath;
            var dirty = _isDirty ? " *" : "";
            Title = name + dirty;
            TrySetHostWindowTitle();
        }

        /// <summary>
        /// 更新底部状态栏：显示当前行/列位置和总字符数。
        /// </summary>
        private void UpdateStatusBar()
        {
            int caret = Editor.CaretIndex;
            int line = Editor.GetLineIndexFromCharacterIndex(caret) + 1;
            int col = caret - Editor.GetCharacterIndexFromLineIndex(line - 1) + 1;
            TxtLineCol.Text = string.Format("{0}, {1}", line, col);
            TxtCharCount.Text = Editor.Text.Length + " 字符";
        }

        /// <summary>
        /// 沿逻辑树向上查找 AppWindow 宿主，并同步标题。
        /// </summary>
        private void TrySetHostWindowTitle()
        {
            var parent = this.Parent;
            while (parent != null && !(parent is AppWindow))
                parent = LogicalTreeHelper.GetParent(parent);
            if (parent is AppWindow aw)
                aw.Title = Title;
        }

        /// <summary>
        /// 新建文件。
        /// 如果有未保存的修改，先提示用户保存。
        /// </summary>
        private void NewFile()
        {
            if (_isDirty && !string.IsNullOrEmpty(Editor.Text))
            {
                var result = MessageBox.Show("是否保存当前文件？", "记事本", MessageBoxButton.YesNoCancel);
                if (result == MessageBoxResult.Yes)
                    SaveFile();
                else if (result == MessageBoxResult.Cancel)
                    return;
            }
            Editor.Text = string.Empty;
            _currentPath = null;
            _isDirty = false;
            UpdateTitle();
        }

        /// <summary>
        /// 打开文件。
        /// 弹出文件选择对话框，从虚拟文件系统中读取文件内容。
        /// </summary>
        private void OpenFile()
        {
            try
            {
                var dlg = new FileOpenDialog();
                dlg.Owner = Window.GetWindow(this);
                if (dlg.ShowDialog() == true && !string.IsNullOrEmpty(dlg.SelectedPath))
                {
                    var content = AppExtensions.ReadFile(dlg.SelectedPath);
                    Editor.Text = content ?? string.Empty;
                    _currentPath = dlg.SelectedPath;
                    _isDirty = false;
                    UpdateTitle();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开文件: " + ex.Message, "错误");
            }
        }

        /// <summary>
        /// 保存文件。
        /// 如果还未命名，弹出保存对话框选择路径；
        /// 否则直接写入虚拟文件系统并持久化。
        /// </summary>
        private void SaveFile()
        {
            try
            {
                // 未命名文件需要先选择保存路径
                if (string.IsNullOrEmpty(_currentPath))
                {
                    var dlg = new TextInputDialog("保存文件", "新文档.txt");
                    dlg.Owner = Window.GetWindow(this);
                    if (dlg.ShowDialog() == true && !string.IsNullOrEmpty(dlg.ResultText))
                    {
                        _currentPath = dlg.ResultText;
                    }
                    else return;
                }

                // 确保父目录存在
                var parentFolder = _currentPath.Contains("/")
                    ? _currentPath.Substring(0, _currentPath.LastIndexOf('/'))
                    : "/";
                App.VirtualFileSystem.CreateFolder(parentFolder);

                AppExtensions.WriteFile(_currentPath, Editor.Text);
                AppExtensions.SaveVfsToDisk();
                _isDirty = false;
                UpdateTitle();
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败: " + ex.Message, "错误");
            }
        }

        /// <summary>
        /// 通过文件路径直接打开指定文件。
        /// 用于文件关联和双击打开场景。
        /// </summary>
        /// <param name="filePath">虚拟文件系统中的文件路径。</param>
        public void OpenFilePath(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;
            var content = AppExtensions.ReadFile(filePath);
            Editor.Text = content ?? string.Empty;
            _currentPath = filePath;
            _isDirty = false;
            UpdateTitle();
        }

        /// <summary>
        /// 关闭宿主窗口。
        /// 如果有未保存的修改，提示用户保存。
        /// 沿逻辑树查找 AppWindow 并触发关闭。
        /// </summary>
        private void CloseHostWindow()
        {
            if (_isDirty)
            {
                var result = MessageBox.Show("是否保存当前文件？", "记事本", MessageBoxButton.YesNoCancel);
                if (result == MessageBoxResult.Yes)
                    SaveFile();
                else if (result == MessageBoxResult.Cancel)
                    return;
            }
            var parent = this.Parent;
            while (parent != null && !(parent is AppWindow))
                parent = LogicalTreeHelper.GetParent(parent);
            if (parent is AppWindow aw)
                aw.CloseWindow();
        }
    }
}
