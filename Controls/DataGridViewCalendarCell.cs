using MoneyTrack.Models;
using System;
using System.Windows.Forms;
using MoneyTrackApp.Controls;

#region DataGridViewCalendarCell
/// <summary>
/// DataGridView 用の日付セル。
/// 編集時に DateTimePicker を使用し、表示形式を yyyy-MM-dd に統一する。
/// </summary>
public class DataGridViewCalendarCell : DataGridViewTextBoxCell
{
    #region Fields

    /// <summary>
    /// 対象月の月初日。
    /// 新規行のデフォルト日付として使用する。
    /// </summary>
    private DateTime currentMonth;

    #endregion

    #region Constructor

    /// <summary>
    /// コンストラクタ。対象月を初期化し表示形式を設定する。
    /// </summary>
    public DataGridViewCalendarCell()
    {
        currentMonth = new DateTime(
            AppState.Instance.CurrentMonth.Year,
            AppState.Instance.CurrentMonth.Month,
            1
        );

        this.Style.Format = "yyyy-MM-dd";
    }

    #endregion

    #region Property Overrides

    /// <summary>
    /// 編集時に使用するコントロールの型を返す。
    /// </summary>
    public override Type EditType => typeof(CalendarEditingControl);

    /// <summary>
    /// 値の型を返す。
    /// </summary>
    public override Type ValueType => typeof(DateTime);

    /// <summary>
    /// 新規行の初期値（対象月の1日）。
    /// </summary>
    public override object DefaultNewRowValue
    {
        get { return new DateTime(currentMonth.Year, currentMonth.Month, 1); }
    }

    #endregion

    #region Clone

    /// <summary>
    /// セルの複製処理。
    /// 対象月情報もコピーする。
    /// </summary>
    public override object Clone()
    {
        var clone = (DataGridViewCalendarCell)base.Clone();
        clone.currentMonth = this.currentMonth;
        return clone;
    }

    #endregion

    #region Editing Control

    /// <summary>
    /// 編集開始時に DateTimePicker の初期値を設定する。
    /// 値が null の場合は対象月の1日を表示する。
    /// </summary>
    public override void InitializeEditingControl(int rowIndex, object initialFormattedValue, DataGridViewCellStyle dataGridViewCellStyle)
    {
        base.InitializeEditingControl(rowIndex, initialFormattedValue, dataGridViewCellStyle);

        var ctl = this.DataGridView.EditingControl as CalendarEditingControl;
        DateTime? value = this.Value as DateTime?;

        currentMonth = new DateTime(
            AppState.Instance.CurrentMonth.Year,
            AppState.Instance.CurrentMonth.Month,
            1
        );

        ctl.Value = value.HasValue ? value.Value : currentMonth;
    }

    #endregion
}
#endregion