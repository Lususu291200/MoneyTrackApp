using MoneyTrack.Models;
using System;
using System.Windows.Forms;

#region DataGridViewCalendarColumn
/// <summary>
/// DataGridView に日付選択用の列を追加するためのクラス。
/// 各セルには DataGridViewCalendarCell を使用する。
/// </summary>
public class DataGridViewCalendarColumn : DataGridViewColumn
{
    #region Fields

    /// <summary>
    /// 対象月の月初日。
    /// クローン時にも引き継がれる。
    /// </summary>
    private DateTime currentMonth;

    #endregion

    #region Constructor

    /// <summary>
    /// コンストラクタ。セルテンプレートを設定し対象月を初期化する。
    /// </summary>
    public DataGridViewCalendarColumn()
        : base(new DataGridViewCalendarCell())
    {
        currentMonth = new DateTime(
            AppState.Instance.CurrentMonth.Year,
            AppState.Instance.CurrentMonth.Month,
            1
        );
    }

    #endregion

    #region Clone

    /// <summary>
    /// 列を複製し、対象月とセルテンプレートを引き継ぐ。
    /// </summary>
    public override object Clone()
    {
        var col = (DataGridViewCalendarColumn)base.Clone();
        col.currentMonth = this.currentMonth;
        col.CellTemplate = new DataGridViewCalendarCell();
        return col;
    }

    #endregion
}
#endregion