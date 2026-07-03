using System.Windows;
using System.Windows.Input;

namespace Simulate_Win11
{
    /// <summary>
    /// 确认对话框窗口。
    /// 提供标题、消息文本和确定/取消按钮的标准确认对话框，
    /// 返回用户的选择结果（确认或取消）。
    /// 用于关机、重启、睡眠等需要用户确认的操作。
    /// </summary>
    public partial class ConfirmationDialog : Window
    {
        /// <summary>
        /// 用户是否点击了确认按钮。
        /// </summary>
        public bool Confirmed { get; private set; }

        /// <summary>
        /// 创建确认对话框。
        /// </summary>
        /// <param name="title">对话框标题。</param>
        /// <param name="message">显示的消息文本。</param>
        /// <param name="primaryButtonText">确认按钮的文本，默认为 "确定"。</param>
        public ConfirmationDialog(string title, string message, string primaryButtonText = "确定")
        {
            InitializeComponent();
            TxtTitle.Text = title;
            TxtMessage.Text = message;
            BtnPrimary.Content = primaryButtonText;
        }

        /// <summary>
        /// 标题栏拖拽事件：支持通过拖拽标题栏移动窗口。
        /// </summary>
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
                DragMove();
        }

        /// <summary>
        /// 确认按钮点击：设置 Confirmed 为 true 并关闭窗口。
        /// </summary>
        private void BtnPrimary_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = true;
            Close();
        }

        /// <summary>
        /// 取消按钮点击：设置 Confirmed 为 false 并关闭窗口。
        /// </summary>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = false;
            Close();
        }
    }
}