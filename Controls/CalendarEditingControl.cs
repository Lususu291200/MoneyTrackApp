using MoneyTrack.Models;
using System;
using System.Windows.Forms;

/// <summary>
/// DataGridView のセル編集時に使用する DateTimePicker コントロール。
/// </summary>
public class CalendarEditingControl : DateTimePicker, IDataGridViewEditingControl
{
    private DataGridView _grid;
    private bool _valueChanged;
    private int _rowIndex;

    public CalendarEditingControl()
    {
        this.Format = DateTimePickerFormat.Custom;
        this.CustomFormat = "yyyy-MM-dd";
    }

    public object EditingControlFormattedValue
    {
        get { return this.Value.ToString("yyyy-MM-dd"); }
        set
        {
            string s = value as string;
            if (!string.IsNullOrEmpty(s) && DateTime.TryParse(s, out DateTime dt))
            {
                this.Value = dt;
            }
        }
    }

    public object GetEditingControlFormattedValue(DataGridViewDataErrorContexts context)
    {
        return EditingControlFormattedValue;
    }

    public void ApplyCellStyleToEditingControl(DataGridViewCellStyle style)
    {
        this.Font = style.Font;
    }

    public int EditingControlRowIndex
    {
        get { return _rowIndex; }
        set { _rowIndex = value; }
    }

    public bool RepositionEditingControlOnValueChange => false;

    public DataGridView EditingControlDataGridView
    {
        get { return _grid; }
        set { _grid = value; }
    }

    public bool EditingControlValueChanged
    {
        get { return _valueChanged; }
        set { _valueChanged = value; }
    }

    public Cursor EditingPanelCursor => base.Cursor;

    public void PrepareEditingControlForEdit(bool selectAll)
    {
    }

    protected override void OnValueChanged(EventArgs eventargs)
    {
        _valueChanged = true;
        _grid?.NotifyCurrentCellDirty(true);
        base.OnValueChanged(eventargs);
    }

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
}
