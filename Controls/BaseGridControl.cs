using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// DataGridView のダブルバッファ（ちらつき抑制）
    /// </summary>
    public sealed class DoubleBufferedDataGridView : DataGridView
    {
        public DoubleBufferedDataGridView()
        {
            // 非公開プロパティ「DoubleBuffered」を有効化
            typeof(DataGridView)
                .GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(this, true, null);

            // リサイズ中の再描画を安定
            ResizeRedraw = true;
        }
    }

    /// <summary>
    /// 再描画の一時停止/再開（大量更新・リサイズ時のちらつき防止）
    /// </summary>
    internal static class RedrawGuard
    {
        // 再描画制御用のメッセージ定数
        private const int WM_SETREDRAW = 0x000B;

        // Win32 API 呼び出し：再描画を有効/無効にする
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        /// <summary>
        /// 再描画を一時停止する
        /// （大量の更新やリサイズ中にちらつきを防ぐ）
        /// </summary>
        /// <param name="c">対象のコントロール</param>
        public static void Suspend(Control c)
        {
            // ハンドルが有効な場合のみ停止
            if (c != null && c.IsHandleCreated)
                SendMessage(c.Handle, WM_SETREDRAW, (IntPtr)0, IntPtr.Zero);
        }

        /// <summary>
        /// 再描画を再開する
        /// </summary>
        /// <param name="c">対象のコントロール</param>
        /// <param name="refresh">再開後に即時再描画するか</param>
        public static void Resume(Control c, bool refresh = true)
        {
            // ハンドルが有効な場合のみ再開
            if (c != null && c.IsHandleCreated)
            {
                SendMessage(c.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);

                // 再開後に必要であれば再描画
                if (refresh) c.Refresh();
            }
        }
    }

    /// <summary>
    /// すべてのグリッドの共通親
    /// </summary>
    public abstract class BaseGridControl : UserControl
    {
        // 派生クラスで使用する実体
        protected readonly DoubleBufferedDataGridView Grid;

        // リサイズ連発を抑える
        private readonly Timer _resizeDebounceTimer;

        protected BaseGridControl()
        {
            // 背景のちらつき抑制
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();

            Grid = new DoubleBufferedDataGridView
            {
                Dock = DockStyle.Fill
            };

            // データセルと行番号（No）を同じフォントに統一
            var gridFont = new Font("Meiryo", 11f, FontStyle.Regular);
            Grid.DefaultCellStyle.Font = gridFont;           // セル
            Grid.RowHeadersDefaultCellStyle.Font = gridFont; // No(行ヘッダー)

            // ※ 列ヘッダーも揃えたい場合は下行を開放
            // Grid.ColumnHeadersDefaultCellStyle.Font = gridFont;

            _resizeDebounceTimer = new Timer { Interval = 120 };
            _resizeDebounceTimer.Tick += ResizeDebounce_Tick;

            // 派生クラスの初期化フック
            InitializeGrid();
            InitializeColumns();
            RegisterEvents();

            Controls.Add(Grid);
            SizeChanged += BaseGridControl_SizeChanged;
        }

        // 派生クラスで実装
        protected abstract void InitializeGrid();    // 外観・基本設定
        protected abstract void InitializeColumns(); // 列構成
        protected abstract void RegisterEvents();    // イベント登録

        /// <summary>
        /// 大量更新をまとめて実行（再描画/レイアウト抑制）
        /// </summary>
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

        /// <summary>
        /// 指定列を数字のみ入力にする
        /// </summary>
        protected void AttachNumericOnly(string columnName)
        {
            Grid.EditingControlShowing += (s, e) =>
            {
                var cell = Grid.CurrentCell;
                if (cell?.OwningColumn == null) return;

                var tb = e.Control as TextBox;
                if (tb == null) return;

                // 多重登録防止
                tb.KeyPress -= NumericOnlyKeyPress;

                if (cell.OwningColumn.Name == columnName)
                    tb.KeyPress += NumericOnlyKeyPress;
            };
        }

        /// <summary>
        /// 数字以外の入力を抑制（数字列用）
        /// </summary>
        private static void NumericOnlyKeyPress(object sender, KeyPressEventArgs e)
        {
            // 制御キーと数字以外は無効化
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        /// <summary>
        /// コントロールサイズ変更時に描画を一時停止
        /// </summary>
        private void BaseGridControl_SizeChanged(object sender, EventArgs e)
        {
            // 再描画停止
            RedrawGuard.Suspend(Grid);
            SuspendLayout();

            // タイマーリセット（デバウンス）
            _resizeDebounceTimer.Stop();
            _resizeDebounceTimer.Start();
        }

        /// <summary>
        /// リサイズ完了後に再描画を再開
        /// </summary>
        private void ResizeDebounce_Tick(object sender, EventArgs e)
        {
            // タイマー停止
            _resizeDebounceTimer.Stop();

            // 再描画再開
            RedrawGuard.Resume(Grid);
            ResumeLayout(true);
        }
    }
}
