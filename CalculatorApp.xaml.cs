using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Simulate_Win11
{
    /// <summary>
    /// 计算器应用程序。
    /// 提供基本的四则运算功能，支持数字输入、运算符、等号计算、清除、正负号切换和百分比运算。
    /// 采用 MVVM 模式，通过 CalculatorViewModel 驱动 UI。
    /// </summary>
    public partial class CalculatorApp : UserControl
    {
        /// <summary>
        /// 创建计算器应用实例，绑定 CalculatorViewModel 作为数据上下文。
        /// </summary>
        public CalculatorApp()
        {
            InitializeComponent();
            this.DataContext = new CalculatorViewModel();
        }
    }

    /// <summary>
    /// 计算器的视图模型。
    /// 实现 INotifyPropertyChanged 以支持数据绑定，
    /// 使用 DataTable.Compute 来安全地计算数学表达式。
    /// </summary>
    public class CalculatorViewModel : INotifyPropertyChanged
    {
        /// <summary>当前显示的数值（绑定到屏幕显示）。</summary>
        private string _display = "0";

        /// <summary>正在构建的数学表达式（如 "12+34"）。</summary>
        private string _expr = string.Empty;

        /// <summary>标记是否刚执行过 "=" 运算，用于决定下次输入是否重置。</summary>
        private bool _justEvaluated = false;

        /// <summary>
        /// 当前显示的文本，变更时通知 UI 更新。
        /// </summary>
        public string Display
        {
            get => _display;
            set { _display = value; OnPropertyChanged(nameof(Display)); }
        }

        // 命令绑定：将按钮点击路由到对应的处理方法
        public ICommand DigitCommand => new RelayCommand(p => OnDigit((p ?? string.Empty).ToString()));
        public ICommand OperatorCommand => new RelayCommand(p => OnOperator((p ?? string.Empty).ToString()));
        public ICommand EqualsCommand => new RelayCommand(p => OnEquals());
        public ICommand ClearCommand => new RelayCommand(p => OnClear());
        public ICommand PlusMinusCommand => new RelayCommand(p => OnPlusMinus());
        public ICommand PercentCommand => new RelayCommand(p => OnPercent());

        /// <summary>
        /// 处理数字和小数点输入。
        /// 如果刚计算完，先清空显示再输入。
        /// </summary>
        private void OnDigit(string d)
        {
            if (_justEvaluated)
            {
                _expr = string.Empty;
                Display = "0";
                _justEvaluated = false;
            }

            if (d == ".")
            {
                if (!Display.Contains(".")) Display += ".";
                return;
            }

            if (Display == "0") Display = d;
            else Display += d;
        }

        /// <summary>
        /// 处理运算符输入（+、-、*、/）。
        /// 将当前显示值和运算符追加到表达式中。
        /// </summary>
        private void OnOperator(string op)
        {
            if (_expr.Length == 0 && Display.Length > 0)
            {
                _expr = Display;
            }
            else if (!_justEvaluated)
            {
                _expr += Display;
            }

            _expr += op;
            Display = "0";
            _justEvaluated = false;
        }

        /// <summary>
        /// 执行等号运算。
        /// 使用 DataTable.Compute 安全计算数学表达式，支持基本四则运算。
        /// </summary>
        private void OnEquals()
        {
            try
            {
                var toEval = _expr;
                if (!_justEvaluated)
                {
                    toEval += Display;
                }

                // 使用 DataTable.Compute 计算表达式
                var dt = new DataTable();
                var resultObj = dt.Compute(toEval, null);
                var result = Convert.ToString(resultObj);
                Display = result;
                _expr = string.Empty;
                _justEvaluated = true;
            }
            catch
            {
                Display = "错误";
                _expr = string.Empty;
                _justEvaluated = true;
            }
        }

        /// <summary>
        /// 清除所有输入和表达式（相当于 C/AC 键）。
        /// </summary>
        private void OnClear()
        {
            Display = "0";
            _expr = string.Empty;
            _justEvaluated = false;
        }

        /// <summary>
        /// 切换当前数值的正负号（+/-）。
        /// </summary>
        private void OnPlusMinus()
        {
            if (Display.StartsWith("-")) Display = Display.Substring(1);
            else if (Display != "0") Display = "-" + Display;
        }

        /// <summary>
        /// 将当前数值转换为百分比（除以 100）。
        /// </summary>
        private void OnPercent()
        {
            if (double.TryParse(Display, out var v))
            {
                v = v / 100.0;
                Display = v.ToString();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>
    /// 通用 RelayCommand 实现。
    /// 将 WPF 命令绑定到普通方法，支持 CanExecute 条件判断。
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        /// <summary>
        /// 创建命令实例。
        /// </summary>
        /// <param name="execute">执行操作的回调。</param>
        /// <param name="canExecute">判断是否可执行的回调，默认为始终可执行。</param>
        public RelayCommand(Action<object> execute, Func<object, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object parameter) => _execute(parameter);

        /// <summary>
        /// CanExecuteChanged 事件。通过 CommandManager.RequerySuggested 自动触发重新查询。
        /// </summary>
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}