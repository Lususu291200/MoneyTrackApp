using System;
using System.Windows.Forms;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// DataGridView のセル編集で使用する DateTimePicker コントロール。
    /// 日付入力用の編集コントロールとして機能する。
    /// </summary>
    public class CalendarEditingControl : DateTimePicker, IDataGridViewEditingControl
    {
        #region Fields
        private DataGridView grid;
        private bool valueChanged;
        private int rowIndex;
        #endregion

        #region Constructor
        /// <summary>
        /// コンストラクタ。日付フォーマットの初期設定を行う。
        /// </summary>
        public CalendarEditingControl()
        {
            Format = DateTimePickerFormat.Custom;
            CustomFormat = "yyyy-MM-dd";
        }
        #endregion

        #region IDataGridViewEditingControl Implementation
        /// <summary>
        /// 編集結果として DataGridView に返す文字列。
        /// </summary>
        public object EditingControlFormattedValue
        {
            get { return Value.ToString("yyyy-MM-dd"); }
            set
            {
                var text = value as string;
                if (!string.IsNullOrEmpty(text) && DateTime.TryParse(text, out DateTime result))
                {
                    Value = result;
                }
            }
        }

        /// <summary>
        /// DataGridView が必要とする編集値を返す。
        /// </summary>
        public object GetEditingControlFormattedValue(DataGridViewDataErrorContexts context)
        {
            return EditingControlFormattedValue;
        }

        /// <summary>
        /// セルスタイルを編集コントロールに適用する。
        /// </summary>
        public void ApplyCellStyleToEditingControl(DataGridViewCellStyle style)
        {
            Font = style.Font;
        }

        /// <summary>
        /// 編集対象行のインデックス。
        /// </summary>
        public int EditingControlRowIndex
        {
            get { return rowIndex; }
            set { rowIndex = value; }
        }

        /// <summary>
        /// 値変更による再配置を行うかどうか。
        /// 固定レイアウトのため常に false を返す。
        /// </summary>
        public bool RepositionEditingControlOnValueChange => false;

        /// <summary>
        /// 編集対象の DataGridView。
        /// </summary>
        public DataGridView EditingControlDataGridView
        {
            get { return grid; }
            set { grid = value; }
        }

        /// <summary>
        /// 編集値が変更されたかどうかのフラグ。
        /// </summary>
        public bool EditingControlValueChanged
        {
            get { return valueChanged; }
            set { valueChanged = value; }
        }

        /// <summary>
        /// 編集パネルで使用されるカーソル。
        /// </summary>
        public Cursor EditingPanelCursor => base.Cursor;

        /// <summary>
        /// 編集開始時の準備処理。
        /// 本コントロールでは特に処理を行わない。
        /// </summary>
        public void PrepareEditingControlForEdit(bool selectAll)
        {
        }
        #endregion

        #region Input Handling
        /// <summary>
        /// キー入力を編集コントロールが処理するか判断する。
        /// </summary>
        public bool EditingControlWantsInputKey(Keys key, bool gridWantsInput)
        {
            switch (key)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.Home:
                case Keys.End:
                case Keys.PageUp:
                case Keys.PageDown:
                    return true;
                default:
                    return !gridWantsInput;
            }
        }
        #endregion

        #region Events
        /// <summary>
        /// 値が変更されたときに呼び出され、DataGridView に変更を通知する。
        /// </summary>
        protected override void OnValueChanged(EventArgs eventargs)
        {
            valueChanged = true;
            grid?.NotifyCurrentCellDirty(true);
            base.OnValueChanged(eventargs);
        }
        #endregion
    }
}