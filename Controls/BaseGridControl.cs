using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MoneyTrackApp.Controls
{
    #region DoubleBufferedDataGridView
    /// <summary>
    /// ダブルバッファを有効化した DataGridView。
    /// 描画のちらつきを抑制する。
    /// </summary>
    public sealed class DoubleBufferedDataGridView : DataGridView
    {
        /// <summary>
        /// コンストラクタ。DoubleBuffered プロパティを強制的に有効にする。
        /// </summary>
        public DoubleBufferedDataGridView()
        {
            typeof(DataGridView)
                .GetProperty(
                    "DoubleBuffered",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(this, true, null);

            ResizeRedraw = true;
        }
    }
    #endregion

    #region RedrawGuard
    /// <summary>
    /// コントロールの再描画を一時停止・再開するユーティリティ。
    /// サイズ変更時などのちらつきを防止する。
    /// </summary>
    internal static class RedrawGuard
    {
        private const int WM_SETREDRAW = 0x000B;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(
            IntPtr hWnd,
            int msg,
            IntPtr wParam,
            IntPtr lParam);

        /// <summary>
        /// 指定コントロールの再描画を停止する。
        /// </summary>
        /// <param name="c">対象コントロール</param>
        public static void Suspend(Control c)
        {
            if (c != null && c.IsHandleCreated)
                SendMessage(c.Handle, WM_SETREDRAW, (IntPtr)0, IntPtr.Zero);
        }

        /// <summary>
        /// 再描画を再開する。
        /// </summary>
        /// <param name="c">対象コントロール</param>
        /// <param name="refresh">再描画の実行有無</param>
        public static void Resume(Control c, bool refresh = true)
        {
            if (c != null && c.IsHandleCreated)
            {
                SendMessage(c.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
                if (refresh) c.Refresh();
            }
        }
    }
    #endregion

    #region BaseGridControl
    /// <summary>
    /// 全てのグリッドコントロールが継承する基底クラス。
    /// ダブルバッファ設定・共通イベント・金額フォーマットなどを提供する。
    /// </summary>
    public abstract class BaseGridControl : UserControl
    {
        #region Fields
        /// <summary>表示グリッド</summary>
        protected readonly DoubleBufferedDataGridView Grid;

        /// <summary>リサイズ中のちらつき防止用タイマー</summary>
        private readonly Timer _resizeDebounceTimer;

        /// <summary>金額フォーマット対象列名</summary>
        private string _amountColumnName;

        /// <summary>編集中の金額 TextBox</summary>
        private TextBox _amountEditingTextBox;
        #endregion

        #region Constructor
        /// <summary>
        /// 共通初期化処理を行うコンストラクタ。
        /// </summary>
        protected BaseGridControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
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
        #endregion

        #region Abstract Methods
        /// <summary>
        /// グリッド固有の初期化処理を行う。
        /// </summary>
        protected abstract void InitializeGrid();

        /// <summary>
        /// グリッド列定義を初期化する。
        /// </summary>
        protected abstract void InitializeColumns();

        /// <summary>
        /// 派生クラスのイベント登録処理を実装する。
        /// </summary>
        protected abstract void RegisterEvents();
        #endregion

        #region Numeric Input
        /// <summary>
        /// 指定列を数字のみ入力可能に設定する。
        /// </summary>
        /// <param name="columnName">対象列名</param>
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

        /// <summary>
        /// 数字以外の入力を無効化する。
        /// </summary>
        private static void NumericOnly_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }
        #endregion

        #region Amount Formatting
        /// <summary>
        /// 金額列に対し、入力中の自動3桁区切りフォーマットを有効化する。
        /// </summary>
        /// <param name="columnName">対象列名</param>
        protected void AttachAmountFormatting(string columnName)
        {
            _amountColumnName = columnName;

            Grid.EditingControlShowing -= Grid_EditingControlShowing_Amount;
            Grid.EditingControlShowing += Grid_EditingControlShowing_Amount;
        }

        /// <summary>
        /// 金額編集開始時の TextBox フック処理。
        /// </summary>
        private void Grid_EditingControlShowing_Amount(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (Grid.CurrentCell == null) return;

            if (Grid.CurrentCell.OwningColumn.Name != _amountColumnName)
            {
                DetachAmountEvents();
                return;
            }

            if (e.Control is TextBox tb)
            {
                tb.TextChanged -= AmountTextBox_TextChanged;
                tb.KeyPress -= AmountTextBox_KeyPress;

                _amountEditingTextBox = tb;
                tb.KeyPress += AmountTextBox_KeyPress;
                tb.TextChanged += AmountTextBox_TextChanged;
            }
        }

        /// <summary>
        /// 金額テキストボックスのイベントを解除する。
        /// </summary>
        private void DetachAmountEvents()
        {
            if (_amountEditingTextBox != null)
            {
                _amountEditingTextBox.TextChanged -= AmountTextBox_TextChanged;
                _amountEditingTextBox.KeyPress -= AmountTextBox_KeyPress;
                _amountEditingTextBox = null;
            }
        }

        /// <summary>
        /// 金額入力時の数字チェック。
        /// </summary>
        private void AmountTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        /// <summary>
        /// 金額入力中の3桁区切りフォーマット処理。
        /// </summary>
        private void AmountTextBox_TextChanged(object sender, EventArgs e)
        {
            if (!(sender is TextBox tb)) return;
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
        #endregion

        #region Batch Update
        /// <summary>
        /// 描画停止と再開をまとめて行い、ちらつきを抑えて処理を実行する。
        /// </summary>
        /// <param name="action">実行する処理</param>
        protected void ExecuteBatch(Action action)
        {
            if (action == null) return;

            SuspendLayout();
            RedrawGuard.Suspend(Grid);

            try
            {
                action();
            }
            finally
            {
                RedrawGuard.Resume(Grid);
                ResumeLayout(true);
            }
        }
        #endregion

        #region Resize Handling
        /// <summary>
        /// リサイズ開始時に描画を一時停止する。
        /// </summary>
        private void BaseGridControl_SizeChanged(object sender, EventArgs e)
        {
            RedrawGuard.Suspend(Grid);
            SuspendLayout();

            _resizeDebounceTimer.Stop();
            _resizeDebounceTimer.Start();
        }

        /// <summary>
        /// リサイズ完了後に描画を再開する。
        /// </summary>
        private void ResizeDebounce_Tick(object sender, EventArgs e)
        {
            _resizeDebounceTimer.Stop();

            RedrawGuard.Resume(Grid);
            ResumeLayout(true);
        }
        #endregion
    }
    #endregion
}