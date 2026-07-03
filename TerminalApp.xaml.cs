using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Simulate_Win11
{
    /// <summary>
    /// 终端应用程序。
    /// 模拟 Windows 命令行终端，提供命令输入与执行功能。
    /// 整个界面为单个 RichTextBox，用户只能在当前提示符后输入，
    /// 支持命令历史（上下箭头）、Tab 自动补全、光标锁定在提示符之后。
    /// 支持的命令：dir/ls、cd、mkdir、del、echo、cls/clear、help。
    /// </summary>
    public partial class TerminalApp : UserControl
    {
        /// <summary>当前工作目录路径，默认为根目录 "/"。</summary>
        private string _currentDir = "/";

        /// <summary>当前命令提示符在文本框中的起始字符索引。</summary>
        private int _promptStartIndex;

        /// <summary>命令历史记录列表。</summary>
        private readonly List<string> _history = new List<string>();

        /// <summary>当前浏览历史的索引，-1 表示未浏览。</summary>
        private int _historyIndex = -1;

        /// <summary>在浏览历史前保存的当前输入内容。</summary>
        private string _savedCurrentInput;

        /// <summary>用于防止 SelectionChanged 事件递归触发的标记。</summary>
        private bool _suppressSelectionChanged;

        /// <summary>
        /// 初始化终端界面，显示欢迎信息和第一个提示符。
        /// </summary>
        public TerminalApp()
        {
            InitializeComponent();
            InitTerminal();
            this.Loaded += (s, e) =>
            {
                TerminalBox.Focus();
                TerminalBox.CaretIndex = TerminalBox.Text.Length;
            };
        }

        /// <summary>获取当前命令提示符字符串，格式为 "当前目录 > "。</summary>
        public string CurrentPrompt => _currentDir + " > ";

        /// <summary>
        /// 初始化终端显示文本：欢迎信息和首行提示符。
        /// </summary>
        private void InitTerminal()
        {
            TerminalBox.Text = "Simulated Terminal - 输入 'help' 获取命令列表\n";
            AppendPrompt();
        }

        /// <summary>
        /// 在文本框末尾追加当前提示符，并记录其起始索引。
        /// </summary>
        private void AppendPrompt()
        {
            TerminalBox.AppendText(CurrentPrompt);
            _promptStartIndex = TerminalBox.Text.Length;
        }

        /// <summary>
        /// 获取当前提示符之后用户输入的命令文本。
        /// </summary>
        /// <returns>用户输入的命令字符串。</returns>
        private string GetCurrentInput()
        {
            if (_promptStartIndex >= TerminalBox.Text.Length)
                return string.Empty;
            return TerminalBox.Text.Substring(_promptStartIndex);
        }

        /// <summary>
        /// 设置当前提示符之后的文本，并将光标移到末尾。
        /// </summary>
        /// <param name="text">要替换的命令文本。</param>
        private void SetCurrentInput(string text)
        {
            TerminalBox.Text = TerminalBox.Text.Substring(0, _promptStartIndex) + text;
            TerminalBox.CaretIndex = TerminalBox.Text.Length;
        }

        /// <summary>
        /// 在文本框末尾追加输出文本并换行。
        /// </summary>
        /// <param name="text">要追加的输出文本。</param>
        private void AppendOutput(string text)
        {
            TerminalBox.AppendText(text + "\n");
        }

        /// <summary>
        /// 将文本框滚动到最末尾。
        /// </summary>
        private void ScrollToEnd()
        {
            TerminalBox.ScrollToEnd();
        }

        /// <summary>
        /// 解析并执行用户输入的命令行。
        /// 支持的命令：dir/ls 列出目录、cd 切换目录、mkdir 创建目录、
        /// del 删除文件/目录、echo 输出文本、cls/clear 清屏、help 显示帮助。
        /// </summary>
        /// <param name="line">用户输入的完整命令行。</param>
        private void ExecuteCommand(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;

            // 添加到历史记录
            _history.Add(line);
            _historyIndex = _history.Count;
            _savedCurrentInput = null;

            var args = SplitArgs(line);
            if (args.Length == 0) return;
            var cmd = args[0].ToLowerInvariant();

            try
            {
                switch (cmd)
                {
                    case "dir":
                    case "ls":
                        DoList(_currentDir);
                        break;
                    case "cd":
                        if (args.Length < 2) AppendOutput("用法: cd <路径>");
                        else ChangeDir(args[1]);
                        break;
                    case "mkdir":
                        if (args.Length < 2) AppendOutput("用法: mkdir <名称>");
                        else MakeDir(args[1]);
                        break;
                    case "del":
                        if (args.Length < 2) AppendOutput("用法: del <名称>");
                        else DeleteItem(args[1]);
                        break;
                    case "echo":
                        AppendOutput(string.Join(" ", args.Skip(1)));
                        break;
                    case "cls":
                    case "clear":
                        TerminalBox.Text = string.Empty;
                        AppendPrompt();
                        break;
                    case "help":
                        AppendOutput("支持命令: dir ls cd mkdir del echo cls clear help");
                        break;
                    default:
                        AppendOutput("未知命令: " + cmd);
                        break;
                }
            }
            catch (Exception ex)
            {
                AppendOutput("错误: " + ex.Message);
            }
        }

        /// <summary>
        /// 终端获得焦点时，自动将焦点转移到输入框并定位光标到末尾。
        /// </summary>
        private void TerminalApp_GotFocus(object sender, RoutedEventArgs e)
        {
            TerminalBox.Focus();
            TerminalBox.CaretIndex = TerminalBox.Text.Length;
        }

        /// <summary>
        /// 处理终端输入框的按键事件。
        /// 实现回车执行命令、退格/删除/左箭头锁定在提示符之后、
        /// Home 跳到提示符处、上下箭头浏览历史、Tab 自动补全。
        /// </summary>
        private void TerminalBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // 回车键：提取当前输入、换行、执行命令、追加新提示符
            if (e.Key == Key.Enter)
            {
                e.Handled = true;

                string input = GetCurrentInput();
                TerminalBox.AppendText("\n");

                ExecuteCommand(input);

                AppendPrompt();
                TerminalBox.CaretIndex = TerminalBox.Text.Length;
                ScrollToEnd();
                return;
            }

            // 退格键：不能删除提示符之前的字符
            if (e.Key == Key.Back)
            {
                if (TerminalBox.CaretIndex <= _promptStartIndex)
                {
                    e.Handled = true;
                    return;
                }
                if (TerminalBox.SelectionStart < _promptStartIndex)
                {
                    e.Handled = true;
                    return;
                }
            }

            // Delete 键：不能删除提示符之前的字符
            if (e.Key == Key.Delete)
            {
                if (TerminalBox.SelectionStart < _promptStartIndex)
                {
                    e.Handled = true;
                    return;
                }
            }

            // 左箭头：不能移动到提示符之前
            if (e.Key == Key.Left)
            {
                if (TerminalBox.CaretIndex <= _promptStartIndex)
                {
                    e.Handled = true;
                    return;
                }
            }

            // Home 键：跳到提示符末尾（可编辑区域的起始位置）
            if (e.Key == Key.Home)
            {
                e.Handled = true;
                TerminalBox.CaretIndex = _promptStartIndex;
                return;
            }

            // 上箭头：浏览前一条历史命令
            if (e.Key == Key.Up)
            {
                e.Handled = true;
                if (_history.Count > 0)
                {
                    if (_historyIndex == _history.Count)
                        _savedCurrentInput = GetCurrentInput();

                    _historyIndex = Math.Max(0, _historyIndex - 1);
                    SetCurrentInput(_history[_historyIndex]);
                }
                return;
            }

            // 下箭头：浏览后一条历史命令
            if (e.Key == Key.Down)
            {
                e.Handled = true;
                if (_history.Count > 0 && _historyIndex < _history.Count - 1)
                {
                    _historyIndex++;
                    SetCurrentInput(_history[_historyIndex]);
                }
                else if (_historyIndex == _history.Count - 1)
                {
                    _historyIndex = _history.Count;
                    SetCurrentInput(_savedCurrentInput ?? string.Empty);
                }
                return;
            }

            // Tab 键：自动补全
            if (e.Key == Key.Tab)
            {
                e.Handled = true;
                DoTabCompletion();
                return;
            }
        }

        /// <summary>
        /// 处理选择范围变化事件。
        /// 确保用户不能选择提示符之前的文本（强制将选区限制在可编辑区域）。
        /// </summary>
        private void TerminalBox_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (_suppressSelectionChanged) return;
            if (TerminalBox.SelectionStart < _promptStartIndex)
            {
                _suppressSelectionChanged = true;
                try
                {
                    TerminalBox.Select(
                        _promptStartIndex,
                        Math.Max(0, TerminalBox.SelectionStart + TerminalBox.SelectionLength - _promptStartIndex));
                }
                finally
                {
                    _suppressSelectionChanged = false;
                }
            }
        }

        /// <summary>
        /// 执行 Tab 自动补全。
        /// 根据当前输入的最后一个参数，在当前目录中查找匹配的文件/文件夹名。
        /// 如果只有一个匹配项则直接补全，多个匹配项则列出候选项。
        /// </summary>
        private void DoTabCompletion()
        {
            string input = GetCurrentInput();
            var parts = SplitArgs(input);
            var last = parts.Length > 0 ? parts.Last() : string.Empty;
            if (string.IsNullOrEmpty(last) || last.StartsWith("\"")) return;

            var matches = FindMatches(_currentDir, last);
            if (matches.Length == 1)
            {
                // 唯一匹配：直接替换完成
                parts[parts.Length - 1] = matches[0];
                SetCurrentInput(string.Join(" ", parts));
            }
            else if (matches.Length > 1)
            {
                // 多个匹配：列出候选项
                string result = TerminalBox.Text + "\n" + string.Join("    ", matches) + "\n";
                TerminalBox.Text = result;
                AppendPrompt();
                SetCurrentInput(input);
            }
        }

        /// <summary>
        /// 在当前目录中查找名称以给定片段开头的子项。
        /// </summary>
        /// <param name="basePath">搜索的基准路径。</param>
        /// <param name="fragment">名称前缀片段。</param>
        /// <returns>匹配的名称数组。</returns>
        private string[] FindMatches(string basePath, string fragment)
        {
            try
            {
                var folder = App.VirtualFileSystem.GetItem(basePath) as VFSFolder;
                if (folder == null) return new string[0];
                return folder.Children.Select(c => c.Name)
                    .Where(n => n.StartsWith(fragment, StringComparison.OrdinalIgnoreCase)).ToArray();
            }
            catch { return new string[0]; }
        }

        /// <summary>
        /// 列出当前目录的内容（dir/ls 命令）。
        /// 文件夹显示为 "&lt;DIR&gt;" 前缀，文件直接显示名称。
        /// </summary>
        /// <param name="path">要列出的目录路径。</param>
        private void DoList(string path)
        {
            var item = App.VirtualFileSystem.GetItem(path);
            if (item is VFSFolder folder)
            {
                foreach (var f in folder.Folders) AppendOutput("<DIR> " + f.Name);
                foreach (var file in folder.Files) AppendOutput("      " + file.Name);
            }
            else AppendOutput("路径不是目录");
        }

        /// <summary>
        /// 切换当前工作目录（cd 命令）。
        /// 支持绝对路径和相对路径。
        /// </summary>
        /// <param name="path">目标目录路径。</param>
        private void ChangeDir(string path)
        {
            var resolved = ResolvePath(path);
            var item = App.VirtualFileSystem.GetItem(resolved);
            if (item is VFSFolder)
            {
                _currentDir = resolved;
            }
            else
            {
                AppendOutput("目录不存在: " + resolved);
            }
        }

        /// <summary>
        /// 创建新目录（mkdir 命令）。
        /// </summary>
        /// <param name="name">新目录的名称或路径。</param>
        private void MakeDir(string name)
        {
            var target = ResolvePath(name);
            App.VirtualFileSystem.CreateFolder(target);
            AppendOutput("已创建目录: " + target);
        }

        /// <summary>
        /// 删除文件或目录（del 命令）。
        /// </summary>
        /// <param name="name">要删除的文件/目录名或路径。</param>
        private void DeleteItem(string name)
        {
            var target = ResolvePath(name);
            App.VirtualFileSystem.Delete(target);
            AppendOutput("已删除: " + target);
        }

        /// <summary>
        /// 将相对路径解析为绝对路径。
        /// 如果路径以 "/" 开头则为绝对路径，否则拼接当前目录。
        /// </summary>
        /// <param name="path">待解析的路径。</param>
        /// <returns>解析后的绝对路径。</returns>
        private string ResolvePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return _currentDir;
            path = path.Trim().Trim('"');
            if (path.StartsWith("/")) return path;
            if (_currentDir == "/") return "/" + path;
            return _currentDir.TrimEnd('/') + "/" + path;
        }

        /// <summary>
        /// 将命令行字符串拆分为参数数组。
        /// 支持双引号包裹的参数（允许包含空格）。
        /// </summary>
        /// <param name="input">完整的命令行字符串。</param>
        /// <returns>拆分后的参数数组。</returns>
        private static string[] SplitArgs(string input)
        {
            var matches = Regex.Matches(input, "(?:\\\"([^\\\"]+)\\\")|([^\\s]+)");
            var list = new List<string>();
            foreach (Match m in matches)
            {
                if (m.Groups[1].Success) list.Add(m.Groups[1].Value);
                else list.Add(m.Groups[2].Value);
            }
            return list.ToArray();
        }
    }
}
