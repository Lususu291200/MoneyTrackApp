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
        #region Fields

        /// <summary>列名: カテゴリ名</summary>
        private const string ColName = "CategoryName";

        /// <summary>列名: カテゴリ種別</summary>
        private const string ColType = "CategoryType";

        /// <summary>編集用カテゴリ一覧</summary>
        private readonly List<CategoryRec> _categories = new List<CategoryRec>();

        /// <summary>変更前スナップショット</summary>
        private List<CategoryRec> _originalSnapshot = new List<CategoryRec>();

        /// <summary>繰返予算グリッド参照</summary>
        private YosanGrid _yosanGrid;

        /// <summary>画面上で変更が行われたかどうか</summary>
        private bool _isDirty = false;

        #endregion

        #region Events

        /// <summary>
        /// カテゴリ一覧が変更されたときに発生するイベント。
        /// </summary>
        public event EventHandler CategoriesChanged;

        #endregion

        #region Overrides

        /// <summary>
        /// グリッドの基本動作と外観を初期化する。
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
        /// グリッドの列構成を初期化する。
        /// </summary>
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            var nameCol = new DataGridViewTextBoxColumn();
            nameCol.Name = ColName;
            nameCol.HeaderText = "カテゴリ名";
            nameCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            var typeCol = new DataGridViewComboBoxColumn();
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

            var headerFont = new Font("MS Gothic", 9, FontStyle.Bold);
            for (int i = 0; i < Grid.Columns.Count; i++)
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
        /// グリッドに対するイベント登録を行う。
        /// </summary>
        protected override void RegisterEvents()
        {
            Grid.CellEndEdit += Grid_CellEndEdit;
            Grid.RowPostPaint += Grid_RowPostPaint;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// AppData から現在のブックのカテゴリ一覧を読み込み、
        /// 編集用リストにコピーしてグリッドへ表示する。
        /// </summary>
        public void LoadFromAppData()
        {
            _categories.Clear();
            Grid.Rows.Clear();

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            int bookID = book.BookID;

            foreach (CategoryRec item in AppData.Instance.Categories.Values)
            {
                if (item.BookID != bookID)
                {
                    continue;
                }

                var rec = new CategoryRec();
                rec.Id = item.Id;
                rec.Name = item.Name;
                rec.Type = item.Type;
                rec.BookID = item.BookID;

                _categories.Add(rec);
            }

            _originalSnapshot = new List<CategoryRec>();
            for (int i = 0; i < _categories.Count; i++)
            {
                CategoryRec c = _categories[i];
                var copy = new CategoryRec();
                copy.Id = c.Id;
                copy.Name = c.Name;
                copy.Type = c.Type;
                copy.BookID = c.BookID;
                _originalSnapshot.Add(copy);
            }

            _isDirty = false;

            RefreshGrid();
            RaiseCategoriesChanged();
        }

        /// <summary>
        /// 新しいカテゴリを追加し、名前列を編集状態にする。
        /// </summary>
        public void AddCategory()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            var rec = new CategoryRec();
            rec.Id = GetNewTempId();
            rec.Name = string.Empty;
            rec.Type = TransactionRec.TransactionType.Expense;
            rec.BookID = book.BookID;

            _categories.Add(rec);
            _isDirty = true;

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
        /// 選択中のカテゴリを削除する。
        /// 使用中のカテゴリは削除できない。
        /// </summary>
        public void DeleteSelected()
        {
            DataGridViewRow row = Grid.CurrentRow;
            if (row == null)
            {
                return;
            }

            CategoryRec rec = row.Tag as CategoryRec;
            if (rec == null)
            {
                return;
            }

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

            _isDirty = true;

            Grid.Invalidate();
            Grid.Refresh();

            RaiseCategoriesChanged();
        }

        /// <summary>
        /// 編集済みカテゴリ情報を AppData.Categories へ反映する。
        /// 対象ブックの既存カテゴリは一度削除してから再登録する。
        /// </summary>
        public void ApplyToAppData()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            int bookID = book.BookID;

            var removeIds = new List<int>();
            foreach (CategoryRec c in AppData.Instance.Categories.Values)
            {
                if (c.BookID == bookID)
                {
                    removeIds.Add(c.Id);
                }
            }

            for (int i = 0; i < removeIds.Count; i++)
            {
                AppData.Instance.Categories.Remove(removeIds[i]);
            }

            for (int i = 0; i < _categories.Count; i++)
            {
                CategoryRec rec = _categories[i];
                AppData.Instance.Categories[rec.Id] = rec;
            }

            _originalSnapshot = new List<CategoryRec>();
            for (int i = 0; i < _categories.Count; i++)
            {
                CategoryRec c = _categories[i];
                var copy = new CategoryRec();
                copy.Id = c.Id;
                copy.Name = c.Name;
                copy.Type = c.Type;
                copy.BookID = c.BookID;
                _originalSnapshot.Add(copy);
            }

            _isDirty = false;
        }

        /// <summary>
        /// グリッド上の入力内容を検証する。
        /// 空欄や未選択のセルがある場合はエラーを返す。
        /// </summary>
        /// <param name="errorMessage">エラーメッセージ</param>
        /// <returns>検証成功かどうか</returns>
        public bool ValidateAllRows(out string errorMessage)
        {
            for (int i = 0; i < Grid.Rows.Count; i++)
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
        /// 初期スナップショットと比較して変更があるかどうかを判定する。
        /// </summary>
        /// <returns>変更がある場合は true</returns>
        public bool HasChanged()
        {
            if (_isDirty)
            {
                return true;
            }

            if (_categories.Count != _originalSnapshot.Count)
            {
                return true;
            }

            for (int i = 0; i < _categories.Count; i++)
            {
                if (!IsSame(_categories[i], _originalSnapshot[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 繰返予算グリッドへの参照を設定する。
        /// カテゴリ使用中チェックで利用する。
        /// </summary>
        /// <param name="yosanGrid">繰返予算グリッド</param>
        public void AttachYosanGrid(YosanGrid yosanGrid)
        {
            _yosanGrid = yosanGrid;
        }

        /// <summary>
        /// 編集中カテゴリのコピー一覧を取得する。
        /// 予算設定側のコンボボックス用データとして利用する。
        /// </summary>
        /// <returns>カテゴリ一覧のコピー</returns>
        public List<CategoryRec> GetEditingCategoriesCopy()
        {
            var list = new List<CategoryRec>();
            for (int i = 0; i < _categories.Count; i++)
            {
                CategoryRec c = _categories[i];
                var copy = new CategoryRec();
                copy.Id = c.Id;
                copy.Name = c.Name;
                copy.Type = c.Type;
                copy.BookID = c.BookID;
                list.Add(copy);
            }

            return list;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 編集用カテゴリ一覧をもとにグリッド表示を更新する。
        /// </summary>
        private void RefreshGrid()
        {
            ExecuteBatch(delegate
            {
                Grid.Rows.Clear();

                var sorted = new List<CategoryRec>(_categories);
                sorted.Sort(delegate (CategoryRec a, CategoryRec b)
                {
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });

                for (int i = 0; i < sorted.Count; i++)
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
        /// 一時的な負の ID を生成する。
        /// 既存の最小 ID より小さい値を返す。
        /// </summary>
        /// <returns>新しい一時 ID</returns>
        private int GetNewTempId()
        {
            if (_categories.Count == 0)
            {
                return -1;
            }

            int min = _categories[0].Id;
            for (int i = 1; i < _categories.Count; i++)
            {
                if (_categories[i].Id < min)
                {
                    min = _categories[i].Id;
                }
            }

            if (min >= 0)
            {
                return -1;
            }

            return min - 1;
        }

        /// <summary>
        /// 2 つのカテゴリが同じ内容かどうかを比較する。
        /// </summary>
        /// <param name="a">比較対象 1</param>
        /// <param name="b">比較対象 2</param>
        /// <returns>同じ場合は true</returns>
        private bool IsSame(CategoryRec a, CategoryRec b)
        {
            if (a == null && b == null)
            {
                return true;
            }

            if (a == null || b == null)
            {
                return false;
            }

            if (a.Id != b.Id)
            {
                return false;
            }

            if (a.BookID != b.BookID)
            {
                return false;
            }

            if (a.Name != b.Name)
            {
                return false;
            }

            if (a.Type != b.Type)
            {
                return false;
            }

            return true;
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
        /// 指定カテゴリが予算または取引で使用されているかどうかを判定する。
        /// </summary>
        /// <param name="categoryId">カテゴリ ID</param>
        /// <returns>使用されている場合は true</returns>
        private bool IsCategoryUsed(int categoryId)
        {
            if (categoryId <= 0)
            {
                return false;
            }

            if (_yosanGrid != null)
            {
                if (_yosanGrid.IsCategoryUsedInRecurring(categoryId))
                {
                    return true;
                }
            }

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return false;
            }

            foreach (MonthRec m in book.GetAllMonths())
            {
                for (int i = 0; i < m.Budgets.Count; i++)
                {
                    BudgetRec b = m.Budgets[i];
                    if (b.CategoryId == categoryId)
                    {
                        return true;
                    }
                }
            }

            foreach (MonthRec m in book.GetAllMonths())
            {
                for (int j = 0; j < m.Transactions.Count; j++)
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

        #endregion

        #region Event Handlers

        /// <summary>
        /// 行ヘッダーに行番号を描画する。
        /// </summary>
        private void Grid_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            string number = (e.RowIndex + 1).ToString();

            var format = new StringFormat();
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;

            var bounds = new Rectangle(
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

            if (col == ColName)
            {
                rec.Name = Convert.ToString(row.Cells[ColName].Value);
                if (rec.Name == null)
                {
                    rec.Name = string.Empty;
                }

                _isDirty = true;
                RaiseCategoriesChanged();
                return;
            }

            if (col == ColType)
            {
                int typeValue;
                if (!int.TryParse(Convert.ToString(row.Cells[ColType].Value), out typeValue))
                {
                    return;
                }

                TransactionRec.TransactionType newType =
                    (TransactionRec.TransactionType)typeValue;

                if (rec.Type == newType)
                {
                    return;
                }

                if (IsCategoryUsed(rec.Id))
                {
                    MessageBox.Show(
                        "このカテゴリは既に取引または予算で使用されています。\n" +
                        "種別を変更することはできません。",
                        "変更不可",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    row.Cells[ColType].Value = (int)rec.Type;
                    return;
                }

                rec.Type = newType;
                _isDirty = true;
                RaiseCategoriesChanged();
            }
        }

        #endregion
    }
}