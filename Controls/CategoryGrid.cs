using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MoneyTrack.Models;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// カテゴリ設定用のグリッドコントロール。
    /// AppData.Categories とは独立した編集用リストを保持し、
    /// ApplyToAppData 実行時にアプリデータへ反映する。
    /// </summary>
    public sealed class CategoryGrid : BaseGridControl
    {
        /// <summary>列名：カテゴリ名</summary>
        private const string ColName = "CategoryName";

        /// <summary>列名：カテゴリ種別</summary>
        private const string ColType = "CategoryType";

        /// <summary>編集作業で使用するカテゴリリスト</summary>
        private readonly List<CategoryRec> _categories = new List<CategoryRec>();

        /// <summary>変更検出用のスナップショット</summary>
        private List<CategoryRec> _originalSnapshot = new List<CategoryRec>();

        /// <summary>繰返予算グリッド（カテゴリ使用中チェック用）</summary>
        private YosanGrid _yosanGrid;

        /// <summary>
        /// 画面上で何か変更が行われたかどうかを示すフラグ。
        /// </summary>
        private bool _isDirty = false;

        /// <summary>カテゴリ一覧変更イベント</summary>
        public event EventHandler CategoriesChanged;

        /// <summary>
        /// グリッドの基本動作・外観を初期化する。
        /// </summary>
        protected override void InitializeGrid()
        {
            Grid.AllowUserToAddRows = false;
            Grid.MultiSelect = false;
            Grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            Grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            Grid.RowHeadersVisible = true;
            Grid.RowHeadersWidth = 30;
        }

        /// <summary>
        /// カラム構成を初期化する。
        /// </summary>
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            // カテゴリ名
            DataGridViewTextBoxColumn nameCol = new DataGridViewTextBoxColumn();
            nameCol.Name = ColName;
            nameCol.HeaderText = "カテゴリ名";
            nameCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            // 種別（支出／収入）
            DataGridViewComboBoxColumn typeCol = new DataGridViewComboBoxColumn();
            typeCol.Name = ColType;
            typeCol.HeaderText = "種別";
            typeCol.Width = 120;
            typeCol.DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton;
            typeCol.ValueMember = "Value";
            typeCol.DisplayMember = "Text";
            typeCol.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
            typeCol.DataSource = new[]
            {
                new { Value = (int)TransactionRec.TransactionType.Expense, Text = "支出" },
                new { Value = (int)TransactionRec.TransactionType.Income,  Text = "収入" }
            };

            Grid.Columns.Add(nameCol);
            Grid.Columns.Add(typeCol);

            // ヘッダー書式
            Font headerFont = new Font("MS Gothic", 9, FontStyle.Bold);
            int i;
            for (i = 0; i < Grid.Columns.Count; i++)
            {
                DataGridViewColumn col = Grid.Columns[i];
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.ForeColor = Color.Black;
                col.HeaderCell.Style.BackColor = Color.LightGray;
                col.HeaderCell.Style.Font = headerFont;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
        }

        /// <summary>
        /// グリッドのイベントを登録する。
        /// </summary>
        protected override void RegisterEvents()
        {
            Grid.CellEndEdit += Grid_CellEndEdit;
            Grid.RowPostPaint += Grid_RowPostPaint;
        }

        /// <summary>
        /// 行ヘッダに行番号を描画する。
        /// </summary>
        private void Grid_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            string number = (e.RowIndex + 1).ToString();

            StringFormat format = new StringFormat();
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;

            Rectangle bounds = new Rectangle(
                e.RowBounds.Left,
                e.RowBounds.Top,
                Grid.RowHeadersWidth,
                e.RowBounds.Height);

            e.Graphics.DrawString(number, Grid.Font, SystemBrushes.ControlText, bounds, format);
        }

        /// <summary>
        /// セル編集終了時に内部データへ反映する。
        /// 種別変更時は使用中チェックを行い、使用中であれば元に戻す。
        /// </summary>
        private void Grid_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow row = Grid.Rows[e.RowIndex];
            CategoryRec rec = row.Tag as CategoryRec;
            if (rec == null)
            {
                return;
            }

            string col = Grid.Columns[e.ColumnIndex].Name;

            // カテゴリ名変更
            if (col == ColName)
            {
                rec.Name = Convert.ToString(row.Cells[ColName].Value);
                if (rec.Name == null)
                {
                    rec.Name = string.Empty;
                }

                _isDirty = true;  // 何か変更されたのでダーティフラグを立てる
                RaiseCategoriesChanged();
                return;
            }

            // 種別変更
            if (col == ColType)
            {
                int typeValue;
                if (!int.TryParse(Convert.ToString(row.Cells[ColType].Value), out typeValue))
                {
                    return;
                }

                TransactionRec.TransactionType newType =
                    (TransactionRec.TransactionType)typeValue;

                // 変更なしなら何もしない
                if (rec.Type == newType)
                {
                    return;
                }

                // すでに取引または予算で使用されているカテゴリは種別変更禁止
                if (IsCategoryUsed(rec.Id))
                {
                    MessageBox.Show(
                        "このカテゴリは既に取引または予算で使用されています。\n" +
                        "種別を変更することはできません。",
                        "変更不可",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    // UI を元に戻す
                    row.Cells[ColType].Value = (int)rec.Type;
                    return;
                }

                // 使用されていない場合のみ種別変更を反映
                rec.Type = newType;
                _isDirty = true;  // 変更あり
                RaiseCategoriesChanged();
            }
        }

        /// <summary>
        /// AppData から該当ブックのカテゴリ一覧を読み込み、
        /// 編集用リストへコピーしてグリッドへ表示する。
        /// </summary>
        public void LoadFromAppData()
        {
            _categories.Clear();
            Grid.Rows.Clear();

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null) return;

            int bookID = book.BookID;

            foreach (CategoryRec item in AppData.Instance.Categories.Values)
            {
                if (item.BookID != bookID) continue;

                CategoryRec rec = new CategoryRec();
                rec.Id = item.Id;
                rec.Name = item.Name;
                rec.Type = item.Type;
                rec.BookID = item.BookID;

                _categories.Add(rec);
            }

            // スナップショット作成（現在の _categories をコピー）
            _originalSnapshot = new List<CategoryRec>();
            int i;
            for (i = 0; i < _categories.Count; i++)
            {
                CategoryRec c = _categories[i];
                CategoryRec copy = new CategoryRec();
                copy.Id = c.Id;
                copy.Name = c.Name;
                copy.Type = c.Type;
                copy.BookID = c.BookID;
                _originalSnapshot.Add(copy);
            }

            _isDirty = false; // 読み込み直後は未変更扱い

            RefreshGrid();
            RaiseCategoriesChanged();
        }

        /// <summary>
        /// 編集用カテゴリリストをもとにグリッド表示を更新する。
        /// </summary>
        private void RefreshGrid()
        {
            ExecuteBatch(delegate
            {
                Grid.Rows.Clear();

                // 名前順にソート
                List<CategoryRec> sorted = new List<CategoryRec>(_categories);
                sorted.Sort(delegate (CategoryRec a, CategoryRec b)
                {
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });

                int i;
                for (i = 0; i < sorted.Count; i++)
                {
                    CategoryRec rec = sorted[i];

                    int rowIndex = Grid.Rows.Add();
                    DataGridViewRow row = Grid.Rows[rowIndex];

                    row.Tag = rec;
                    row.Cells[ColName].Value = rec.Name;
                    row.Cells[ColType].Value = (int)rec.Type;
                }

                Grid.Invalidate();
            });
        }

        /// <summary>
        /// 新しいカテゴリ行を追加し、編集可能な状態で表示する。
        /// </summary>
        public void AddCategory()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null) return;

            CategoryRec rec = new CategoryRec();
            rec.Id = GetNewTempId();
            rec.Name = string.Empty;
            rec.Type = TransactionRec.TransactionType.Expense;
            rec.BookID = book.BookID;

            _categories.Add(rec);

            _isDirty = true; // 新規追加なので変更あり

            int rowIndex = Grid.Rows.Add();
            DataGridViewRow row = Grid.Rows[rowIndex];

            row.Tag = rec;
            row.Cells[ColName].Value = rec.Name;
            row.Cells[ColType].Value = (int)rec.Type;

            Grid.CurrentCell = row.Cells[ColName];
            Grid.BeginEdit(true);

            Grid.Invalidate();
            Grid.Refresh();

            RaiseCategoriesChanged();
        }

        /// <summary>
        /// 一時的な負の ID 値を生成する。
        /// </summary>
        private int GetNewTempId()
        {
            if (_categories.Count == 0) return -1;

            int min = _categories[0].Id;
            int i;
            for (i = 1; i < _categories.Count; i++)
            {
                if (_categories[i].Id < min)
                {
                    min = _categories[i].Id;
                }
            }

            if (min >= 0) return -1;
            return min - 1;
        }

        /// <summary>
        /// 選択されているカテゴリ行を削除する。
        /// 使用中のカテゴリは削除できない。
        /// </summary>
        public void DeleteSelected()
        {
            DataGridViewRow row = Grid.CurrentRow;
            if (row == null) return;

            CategoryRec rec = row.Tag as CategoryRec;
            if (rec == null) return;

            // 既に使用中のカテゴリは削除禁止
            if (IsCategoryUsed(rec.Id))
            {
                MessageBox.Show(
                    "このカテゴリは既に取引または予算で使用されています。\n" +
                    "削除することはできません。",
                    "削除不可",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            _categories.Remove(rec);
            Grid.Rows.Remove(row);

            _isDirty = true; // 削除も変更扱い

            Grid.Invalidate();
            Grid.Refresh();

            RaiseCategoriesChanged();
        }

        /// <summary>
        /// 編集済みカテゴリを AppData.Categories へ反映する。
        /// 既存データは該当ブック分だけ一度削除される。
        /// </summary>
        public void ApplyToAppData()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null) return;

            int bookID = book.BookID;

            List<int> removeIds = new List<int>();
            foreach (CategoryRec c in AppData.Instance.Categories.Values)
            {
                if (c.BookID == bookID)
                {
                    removeIds.Add(c.Id);
                }
            }

            int i;
            for (i = 0; i < removeIds.Count; i++)
            {
                AppData.Instance.Categories.Remove(removeIds[i]);
            }

            for (i = 0; i < _categories.Count; i++)
            {
                CategoryRec rec = _categories[i];
                AppData.Instance.Categories[rec.Id] = rec;
            }

            // ★ 保存後、現在の状態を新しいスナップショットとして記録
            _originalSnapshot = new List<CategoryRec>();
            for (i = 0; i < _categories.Count; i++)
            {
                CategoryRec c = _categories[i];
                CategoryRec copy = new CategoryRec();
                copy.Id = c.Id;
                copy.Name = c.Name;
                copy.Type = c.Type;
                copy.BookID = c.BookID;
                _originalSnapshot.Add(copy);
            }

            _isDirty = false; // 保存済みなので未変更状態に戻す
        }

        /// <summary>
        /// グリッド上のカテゴリ入力を検証する。
        /// 空欄・未選択のチェックを行う。
        /// </summary>
        public bool ValidateAllRows(out string errorMessage)
        {
            int i;
            for (i = 0; i < Grid.Rows.Count; i++)
            {
                DataGridViewRow row = Grid.Rows[i];
                int rowNo = row.Index + 1;

                string name = Convert.ToString(row.Cells[ColName].Value);
                string type = Convert.ToString(row.Cells[ColType].Value);

                if (string.IsNullOrWhiteSpace(name))
                {
                    errorMessage = string.Format("カテゴリ名が空です。\nカテゴリタブ 行: {0}", rowNo);
                    return false;
                }

                if (string.IsNullOrWhiteSpace(type))
                {
                    errorMessage = string.Format("カテゴリ種別が未選択です。\nカテゴリタブ 行: {0}", rowNo);
                    return false;
                }
            }

            errorMessage = null;
            return true;
        }

        /// <summary>
        /// 初期スナップショットから変更されているかどうかを判定する。
        /// </summary>
        public bool HasChanged()
        {
            // 画面上で何か変更されたら true
            if (_isDirty)
            {
                return true;
            }

            // 念のためスナップショットとの比較も行う
            if (_categories.Count != _originalSnapshot.Count) return true;

            int i;
            for (i = 0; i < _categories.Count; i++)
            {
                if (!IsSame(_categories[i], _originalSnapshot[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 2つの CategoryRec が同じかどうか比較する。
        /// </summary>
        private bool IsSame(CategoryRec a, CategoryRec b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;

            if (a.Id != b.Id) return false;
            if (a.BookID != b.BookID) return false;
            if (a.Name != b.Name) return false;
            if (a.Type != b.Type) return false;

            return true;
        }

        /// <summary>
        /// YosanGrid への参照を設定する。
        /// カテゴリ使用中チェックに利用する。
        /// </summary>
        public void AttachYosanGrid(YosanGrid yosanGrid)
        {
            _yosanGrid = yosanGrid;
        }

        /// <summary>
        /// 編集中カテゴリのコピーを取得する。
        /// YosanGrid 側でコンボボックスの DataSource として利用する。
        /// </summary>
        public List<CategoryRec> GetEditingCategoriesCopy()
        {
            List<CategoryRec> list = new List<CategoryRec>();
            int i;
            for (i = 0; i < _categories.Count; i++)
            {
                CategoryRec c = _categories[i];
                CategoryRec copy = new CategoryRec();
                copy.Id = c.Id;
                copy.Name = c.Name;
                copy.Type = c.Type;
                copy.BookID = c.BookID;
                list.Add(copy);
            }
            return list;
        }

        /// <summary>
        /// カテゴリ一覧変更イベントを発火する。
        /// </summary>
        private void RaiseCategoriesChanged()
        {
            if (CategoriesChanged != null)
            {
                CategoriesChanged(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 指定カテゴリが既に予算または取引で使用されているかどうかを判定する。
        /// ・繰返予算（画面編集中）
        /// ・通常月予算
        /// ・全取引（支出／収入）
        /// を対象とする。
        /// </summary>
        private bool IsCategoryUsed(int categoryId)
        {
            if (categoryId <= 0)
            {
                return false;
            }

            // 繰返予算（画面編集中）
            if (_yosanGrid != null)
            {
                if (_yosanGrid.IsCategoryUsedInRecurring(categoryId))
                {
                    return true;
                }
            }

            // 現在のブック取得
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return false;
            }

            // 通常月予算
            foreach (MonthRec m in book.GetAllMonths())
            {
                int i;
                for (i = 0; i < m.Budgets.Count; i++)
                {
                    BudgetRec b = m.Budgets[i];
                    if (b.CategoryId == categoryId)
                    {
                        return true;
                    }
                }
            }

            // 取引（支出／収入共通）
            foreach (MonthRec m in book.GetAllMonths())
            {
                int j;
                for (j = 0; j < m.Transactions.Count; j++)
                {
                    TransactionRec t = m.Transactions[j];

                    if (t.IsDeleted)
                    {
                        continue;
                    }

                    if (t.CategoryId.HasValue && t.CategoryId.Value == categoryId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}