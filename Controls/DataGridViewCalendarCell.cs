using MoneyTrack.Models;
using System;
using System.Windows.Forms;

/// <summary>
/// DataGridView の日付セル。
/// DateTimePicker を使い対象月の範囲のみ選択可能にする。
/// </summary>
public class DataGridViewCalendarCell : DataGridViewTextBoxCell
{
    private DateTime _currentMonth;

    public DataGridViewCalendarCell()
    {
        _currentMonth = new DateTime(
            AppState.Instance.CurrentMonth.Year,
            AppState.Instance.CurrentMonth.Month,
            1
        );
        this.Style.Format = "yyyy-MM-dd";
    }

    public override Type EditType => typeof(CalendarEditingControl);
    public override Type ValueType => typeof(DateTime);

    /// <summary>
    /// 新規行の初期値（対象月の1日）
    /// </summary>
    public override object DefaultNewRowValue
    {
        get { return new DateTime(_currentMonth.Year, _currentMonth.Month, 1); }
    }

    public override object Clone()
    {
        var clone = (DataGridViewCalendarCell)base.Clone();
        clone._currentMonth = this._currentMonth;
        return clone;
    }

    /// <summary>
    /// 編集開始時に DateTimePicker の値を設定（範囲制限なし）
    /// </summary>
    public override void InitializeEditingControl(int rowIndex, object initialFormattedValue,
       DataGridViewCellStyle dataGridViewCellStyle)
    {
        base.InitializeEditingControl(rowIndex, initialFormattedValue, dataGridViewCellStyle);

        var ctl = this.DataGridView.EditingControl as CalendarEditingControl;
        DateTime? value = this.Value as DateTime?;

        // 現在の月を取得（デフォルト値用）
        _currentMonth = new DateTime(
            AppState.Instance.CurrentMonth.Year,
            AppState.Instance.CurrentMonth.Month,
            1
        );

        // 値がある場合はその日付を表示、なければ当月1日を表示
        ctl.Value = value.HasValue ? value.Value : _currentMonth;
    }
}
