using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

/// <summary>
/// チェックボックス付きコンボボックスコントロール。
/// 通常のComboBoxのように見えるが、ドロップダウン内に複数選択可能なCheckedListBoxを表示する。
/// 「すべて選択」行を持ち、全項目を一括で選択・解除できる。
/// </summary>
public class CheckedComboBox : ComboBox
{
    /// <summary>
    /// 内部で使用するCheckedListBox。
    /// </summary>
    private readonly CheckedListBox _listBox;

    /// <summary>
    /// ドロップダウンとして表示されるToolStripDropDown。
    /// </summary>
    private readonly ToolStripDropDown _dropDown;

    /// <summary>
    /// 内部処理中フラグ（イベントの再帰呼び出しを防止）。
    /// </summary>
    private bool _isInternalCheckChange = false;

    /// <summary>
    /// 選択項目が変更されたときに発生するイベント。
    /// </summary>
    public event EventHandler SelectedItemsChanged;

    /// <summary>
    /// コンストラクタ。内部コントロールを初期化する。
    /// </summary>
    public CheckedComboBox()
    {
        _listBox = new CheckedListBox
        {
            BorderStyle = BorderStyle.None,
            CheckOnClick = true
        };
        _listBox.ItemCheck += ListBox_ItemCheck;

        var host = new ToolStripControlHost(_listBox)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false
        };

        _dropDown = new ToolStripDropDown
        {
            Padding = Padding.Empty
        };
        _dropDown.Items.Add(host);

        DropDownHeight = 1; // ComboBox標準のドロップダウンを非表示にする
        DropDown += (s, e) => ShowDropDown();
    }

    /// <summary>
    /// 表示する項目を設定する。
    /// 先頭行に「すべて選択」を自動的に追加する。
    /// </summary>
    /// <param name="items">表示する項目のリスト。</param>
    public void SetItems(IEnumerable<string> items)
    {
        _listBox.Items.Clear();
        _listBox.Items.Add("すべて選択");
        foreach (var item in items)
            _listBox.Items.Add(item);
        UpdateText();
    }

    /// <summary>
    /// 項目を1件追加する。
    /// </summary>
    /// <param name="item">追加する項目。</param>
    public void AddItem(string item)
    {
        _listBox.Items.Add(item);
    }

    /// <summary>
    /// 現在チェックされている項目を取得する。
    /// 「すべて選択」は除外される。
    /// </summary>
    /// <returns>チェックされている項目のリスト。</returns>
    public List<string> GetCheckedItems()
    {
        return _listBox.CheckedItems
                       .Cast<string>()
                       .Where(x => x != "すべて選択")
                       .ToList();
    }

    /// <summary>
    /// すべての項目を取得する。
    /// 「すべて選択」も含む。
    /// </summary>
    /// <returns>全項目のリスト。</returns>
    public List<string> GetAllItems()
    {
        return _listBox.Items.Cast<string>().ToList();
    }

    /// <summary>
    /// 指定した項目がチェックされているかを確認する。
    /// </summary>
    /// <param name="item">確認対象の項目。</param>
    /// <returns>チェックされていればtrue。</returns>
    public bool IsItemChecked(string item)
    {
        int index = _listBox.Items.IndexOf(item);
        if (index >= 0)
            return _listBox.GetItemChecked(index);
        return false;
    }

    /// <summary>
    /// 指定した項目をチェックまたは解除する。
    /// </summary>
    /// <param name="item">対象項目。</param>
    /// <param name="isChecked">チェック状態。</param>
    public void SetItemChecked(string item, bool isChecked)
    {
        int index = _listBox.Items.IndexOf(item);
        if (index >= 0)
            _listBox.SetItemChecked(index, isChecked);
        UpdateText();
    }

    /// <summary>
    /// ドロップダウンを表示する。
    /// ComboBoxの下にCheckedListBoxを展開する。
    /// </summary>
    private void ShowDropDown()
    {
        int height = _listBox.PreferredHeight;
        ((ToolStripControlHost)_dropDown.Items[0]).Size = new Size(Width, height);
        _dropDown.Show(this, new Point(0, Height));
    }

    /// <summary>
    /// チェック状態変更時のイベント処理。
    /// 「すべて選択」行の場合、他の項目すべてを同期的にチェック/解除する。
    /// </summary>
    private void ListBox_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (_isInternalCheckChange) return;

        _isInternalCheckChange = true;

        // 「すべて選択」行が変更された場合
        if (e.Index == 0)
        {
            bool checkAll = e.NewValue == CheckState.Checked;
            for (int i = 1; i < _listBox.Items.Count; i++)
                _listBox.SetItemChecked(i, checkAll);
        }
        else
        {
            // 全項目チェック状態を確認して「すべて選択」を更新
            bool allChecked = true;
            for (int i = 1; i < _listBox.Items.Count; i++)
            {
                if (i == e.Index && e.NewValue == CheckState.Unchecked)
                {
                    allChecked = false;
                    break;
                }
                else if (i != e.Index && !_listBox.GetItemChecked(i))
                {
                    allChecked = false;
                    break;
                }
            }
            _listBox.SetItemChecked(0, allChecked);
        }

        _isInternalCheckChange = false;

        BeginInvoke(new Action(() =>
        {
            UpdateText();
            SelectedItemsChanged?.Invoke(this, EventArgs.Empty);
        }));
    }

    /// <summary>
    /// テキストボックスへの入力を禁止する。
    /// DropDownスタイルを維持したまま、キーボード入力を無効化する。
    /// </summary>
    /// <param name="e">キーイベント。</param>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        // すべてのキー入力を無視する
        e.Handled = true;
        base.OnKeyPress(e);
    }

    /// <summary>
    /// テキストボックスへコピペ禁止
    /// </summary>
    /// <param name="e"></param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Ctrl+V, Ctrl+X, Delete などを無効化
        if (e.Control || e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back)
            e.SuppressKeyPress = true;
        base.OnKeyDown(e);
    }

    /// <summary>
    /// テキストボックスにチェック済み項目を表示する。
    /// </summary>
    private void UpdateText()
    {
        var selected = GetCheckedItems();
        Text = selected.Count == 0
            ? string.Empty
            : string.Join(", ", selected);
    }
}