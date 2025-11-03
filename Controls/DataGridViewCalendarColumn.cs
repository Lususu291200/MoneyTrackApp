using MoneyTrack.Models;
using System;
using System.Windows.Forms;

/// <summary>
/// DataGridView に日付選択列を追加するためのクラス。
/// 各セルには DataGridViewCalendarCell を使用。
/// </summary>
public class DataGridViewCalendarColumn : DataGridViewColumn
{
    private DateTime _currentMonth;

    public DataGridViewCalendarColumn()
        : base(new DataGridViewCalendarCell())
    {
        _currentMonth = new DateTime(
            AppState.Instance.CurrentMonth.Year,
            AppState.Instance.CurrentMonth.Month,
            1
        );
    }

    /// <summary>
    /// 複製時に対象月を引き継ぐ
    /// </summary>
    public override object Clone()
    {
        var col = (DataGridViewCalendarColumn)base.Clone();
        col._currentMonth = this._currentMonth;
        col.CellTemplate = new DataGridViewCalendarCell();
        return col;
    }
}
