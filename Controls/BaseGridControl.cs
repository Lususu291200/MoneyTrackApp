using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// ダブルバッファ付きの DataGridView（ちらつき抑制）
    /// </summary>
    public sealed class DoubleBufferedDataGridView : DataGridView
    {
        public DoubleBufferedDataGridView()
        {
            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(this, true, null);

            ResizeRedraw = true;
        }
    }

    internal static class RedrawGuard
    {
        private const int WM_SETREDRAW = 0x000B;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public static void Suspend(Control c)
        {
            if (c != null && c.IsHandleCreated)
                SendMessage(c.Handle, WM_SETREDRAW, (IntPtr)0, IntPtr.Zero);
        }

        public static void Resume(Control c, bool refresh = true)
        {
            if (c != null && c.IsHandleCreated)
            {
                SendMessage(c.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
                if (refresh) c.Refresh();
            }
        }
    }

    /// <summary>
    /// 全グリッド共通の基底クラス
    /// </summary>
    public abstract class BaseGridControl : UserControl
    {
        protected readonly DoubleBufferedDataGridView Grid;

        private readonly Timer _resizeDebounceTimer;

        // ======= 金額フォーマット用 =======
        private string _amountColumnName;
        private TextBox _amountEditingTextBox;

        protected BaseGridControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();

            Grid = new DoubleBufferedDataGridView { Dock = DockStyle.Fill };

            var font = new Font("Meiryo", 11f, FontStyle.Regular);
            Grid.DefaultCellStyle.Font = font;
            Grid.RowHeadersDefaultCellStyle.Font = font;

            _resizeDebounceTimer = new Timer { Interval = 120 };
            _resizeDebounceTimer.Tick += ResizeDebounce_Tick;

            InitializeGrid();
            InitializeColumns();
            RegisterEvents();

            Controls.Add(Grid);
            SizeChanged += BaseGridControl_SizeChanged;
        }

        // ---- 派生クラス実装 ----
        protected abstract void InitializeGrid();
        protected abstract void InitializeColumns();
        protected abstract void RegisterEvents();

        // ================================================================
        // 数字入力制限
        // ================================================================
        protected void AttachNumericOnly(string columnName)
        {
            Grid.EditingControlShowing += (s, e) =>
            {
                var cell = Grid.CurrentCell;
                if (cell?.OwningColumn == null) return;

                var tb = e.Control as TextBox;
                if (tb == null) return;

                tb.KeyPress -= NumericOnly_KeyPress;

                if (cell.OwningColumn.Name == columnName)
                    tb.KeyPress += NumericOnly_KeyPress;
            };
        }

        private static void NumericOnly_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        // ================================================================
        // 金額フォーマット (1,234 → 保存時は decimal)
        // ================================================================
        /// <summary>
        /// 金額列のフォーマット（編集中自動3桁区切り）を有効化。
        /// </summary>
        protected void AttachAmountFormatting(string columnName)
        {
            _amountColumnName = columnName;

            Grid.EditingControlShowing -= Grid_EditingControlShowing_Amount;
            Grid.EditingControlShowing += Grid_EditingControlShowing_Amount;
        }

        private void Grid_EditingControlShowing_Amount(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (Grid.CurrentCell == null)
                return;

            // Chỉ xử lý nếu đúng cột cần format
            if (Grid.CurrentCell.OwningColumn.Name != _amountColumnName)
            {
                // Nếu đang edit cột khác → GỠ event cũ khỏi TextBox
                if (_amountEditingTextBox != null)
                {
                    _amountEditingTextBox.TextChanged -= AmountTextBox_TextChanged;
                    _amountEditingTextBox.KeyPress -= AmountTextBox_KeyPress;
                    _amountEditingTextBox = null;
                }
                return;
            }

            TextBox tb = e.Control as TextBox;
            if (tb == null) return;

            // Đảm bảo không double-attach
            tb.TextChanged -= AmountTextBox_TextChanged;
            tb.KeyPress -= AmountTextBox_KeyPress;

            _amountEditingTextBox = tb;
            tb.KeyPress += AmountTextBox_KeyPress;
            tb.TextChanged += AmountTextBox_TextChanged;
        }

        private void AmountTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        private void AmountTextBox_TextChanged(object sender, EventArgs e)
        {
            TextBox tb = sender as TextBox;
            if (tb == null) return;
            if (tb.Text == "") return;

            int pos = tb.SelectionStart;

            string raw = tb.Text.Replace(",", "");
            if (decimal.TryParse(raw, out decimal value))
            {
                tb.Text = string.Format("{0:N0}", value);
                int diff = tb.Text.Length - raw.Length;
                tb.SelectionStart = Math.Max(0, pos + diff);
            }
        }

        // ================================================================
        // まとめて更新 (ちらつき防止)
        // ================================================================
        protected void ExecuteBatch(Action action)
        {
            if (action == null) return;

            SuspendLayout();
            RedrawGuard.Suspend(Grid);

            try { action(); }
            finally
            {
                RedrawGuard.Resume(Grid);
                ResumeLayout(true);
            }
        }

        // ================================================================
        // リサイズ中ちらつき防止
        // ================================================================
        private void BaseGridControl_SizeChanged(object sender, EventArgs e)
        {
            RedrawGuard.Suspend(Grid);
            SuspendLayout();

            _resizeDebounceTimer.Stop();
            _resizeDebounceTimer.Start();
        }

        private void ResizeDebounce_Tick(object sender, EventArgs e)
        {
            _resizeDebounceTimer.Stop();

            RedrawGuard.Resume(Grid);
            ResumeLayout(true);
        }
    }
}