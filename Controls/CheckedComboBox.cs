using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

#region CheckedComboBox
/// <summary>
/// 複数選択可能な CheckedListBox を内部に持つコンボボックス。
/// ドロップダウン内のチェック操作で選択状態を管理する。
/// </summary>
public class CheckedComboBox : ComboBox
{
    #region Fields

    /// <summary>
    /// ドロップダウン内で表示される CheckedListBox。
    /// </summary>
    private readonly CheckedListBox listBox;

    /// <summary>
    /// CheckedListBox をホストするための ToolStripDropDown。
    /// </summary>
    private readonly ToolStripDropDown dropDown;

    /// <summary>
    /// 内部処理中フラグ。チェックイベントのループ防止用。
    /// </summary>
    private bool isInternalCheckChange;

    #endregion

    #region Events

    /// <summary>
    /// 選択項目が変更されたときに発生するイベント。
    /// </summary>
    public event EventHandler SelectedItemsChanged;

    #endregion

    #region Constructor

    /// <summary>
    /// コンストラクタ。内部コントロールを初期化する。
    /// </summary>
    public CheckedComboBox()
    {
        listBox = new CheckedListBox
        {
            BorderStyle = BorderStyle.None,
            CheckOnClick = true
        };
        listBox.ItemCheck += ListBox_ItemCheck;

        var host = new ToolStripControlHost(listBox)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false
        };

        dropDown = new ToolStripDropDown
        {
            Padding = Padding.Empty
        };
        dropDown.Items.Add(host);

        DropDownHeight = 1;

        DropDown += delegate
        {
            ShowDropDown();
        };
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 項目リストを設定する。先頭に全選択行を追加する。
    /// </summary>
    /// <param name="items">表示項目</param>
    public void SetItems(IEnumerable<string> items)
    {
        listBox.Items.Clear();
        listBox.Items.Add("すべて選択");

        foreach (string item in items)
        {
            listBox.Items.Add(item);
        }

        UpdateText();
    }

    /// <summary>
    /// 項目を追加する。
    /// </summary>
    /// <param name="item">追加項目</param>
    public void AddItem(string item)
    {
        listBox.Items.Add(item);
    }

    /// <summary>
    /// チェックされている項目を取得する（全選択行を除外）。
    /// </summary>
    public List<string> GetCheckedItems()
    {
        return listBox.CheckedItems
            .Cast<string>()
            .Where(x => x != "すべて選択")
            .ToList();
    }

    /// <summary>
    /// 全項目を取得する（全選択行含む）。
    /// </summary>
    public List<string> GetAllItems()
    {
        return listBox.Items.Cast<string>().ToList();
    }

    /// <summary>
    /// 指定項目がチェックされているかどうかを取得する。
    /// </summary>
    public bool IsItemChecked(string item)
    {
        int index = listBox.Items.IndexOf(item);
        if (index >= 0)
        {
            return listBox.GetItemChecked(index);
        }
        return false;
    }

    /// <summary>
    /// 指定項目のチェック状態を設定する。
    /// </summary>
    public void SetItemChecked(string item, bool isChecked)
    {
        int index = listBox.Items.IndexOf(item);
        if (index >= 0)
        {
            listBox.SetItemChecked(index, isChecked);
        }

        UpdateText();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// ドロップダウンを表示する。
    /// </summary>
    private void ShowDropDown()
    {
        int height = listBox.PreferredHeight;
        ToolStripControlHost host = (ToolStripControlHost)dropDown.Items[0];
        host.Size = new Size(Width, height);

        dropDown.Show(this, new Point(0, Height));
    }

    /// <summary>
    /// テキスト欄にチェック済み項目を表示する。
    /// </summary>
    private void UpdateText()
    {
        List<string> selected = GetCheckedItems();

        if (selected.Count == 0)
        {
            Text = string.Empty;
            return;
        }

        Text = string.Join(", ", selected);
    }

    #endregion

    #region Event Handlers

    /// <summary>
    /// CheckedListBox のチェック変更イベント。
    /// 全選択行の同期や状態更新を行う。
    /// </summary>
    private void ListBox_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (isInternalCheckChange)
        {
            return;
        }

        isInternalCheckChange = true;

        if (e.Index == 0)
        {
            bool checkAll = e.NewValue == CheckState.Checked;

            for (int i = 1; i < listBox.Items.Count; i++)
            {
                listBox.SetItemChecked(i, checkAll);
            }
        }
        else
        {
            bool allChecked = true;

            for (int i = 1; i < listBox.Items.Count; i++)
            {
                if (i == e.Index && e.NewValue == CheckState.Unchecked)
                {
                    allChecked = false;
                    break;
                }

                if (i != e.Index && !listBox.GetItemChecked(i))
                {
                    allChecked = false;
                    break;
                }
            }

            listBox.SetItemChecked(0, allChecked);
        }

        isInternalCheckChange = false;

        BeginInvoke(new Action(delegate
        {
            UpdateText();
            SelectedItemsChanged?.Invoke(this, EventArgs.Empty);
        }));
    }

    /// <summary>
    /// キー入力を無効化する。
    /// </summary>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        e.Handled = true;
        base.OnKeyPress(e);
    }

    /// <summary>
    /// コピーペーストと削除キーを無効化する。
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Control || e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back)
        {
            e.SuppressKeyPress = true;
        }

        base.OnKeyDown(e);
    }

    #endregion
}
#endregion