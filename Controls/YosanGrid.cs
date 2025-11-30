using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MoneyTrack.Models;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// 予算設定用のグリッド。
    /// 繰返設定・年月チェック・入力検証を行い、
    /// ApplyToAppData 実行時に AppData.CurrentBook の
    /// ・RecurringBudgets（繰返予算定義）
    /// ・各 MonthRec.Budgets（単月予算）
    /// へ反映する。
    /// </summary>
    public sealed class YosanGrid : BaseGridControl
    {
        /// <summary>列名：繰り返しフラグ</summary>
        private const string ColRecurring = "IsRecurring";

        /// <summary>列名：カテゴリID</summary>
        private const string ColCategory = "CategoryId";

        /// <summary>列名：開始年月</summary>
        private const string ColStartYm = "StartYearMonth";

        /// <summary>列名：終了年月</summary>
        private const string ColEndYm = "EndYearMonth";

        /// <summary>列名：上限金額</summary>
        private const string ColLimit = "LimitAmount";

        /// <summary>
        /// 編集用予算データ（画面専用）
        /// ・繰返行：RecurringBudgets の定義
        /// ・単月行：各月の BudgetRec から変換した「期間定義」
        /// </summary>
        private readonly List<RecurringBudgetRec> _budgets = new List<RecurringBudgetRec>();

        /// <summary>変更検出用のスナップショット</summary>
        public List<RecurringBudgetRec> OriginalBudgetsSnapshot = new List<RecurringBudgetRec>();

        /// <summary>内部更新フラグ（イベント再入防止）</summary>
        private bool _isInternalUpdate = false;

        /// <summary>カテゴリ設定グリッド（カテゴリ一覧の元データ）</summary>
        private CategoryGrid _categoryGrid;

        /// <summary>カテゴリ列（DataSource 差し替え用）</summary>
        private DataGridViewComboBoxColumn _categoryColumn;

        /// <summary>
        /// グリッド基本設定。
        /// </summary>
        protected override void InitializeGrid()
        {
            Grid.AllowUserToAddRows = false;
            Grid.MultiSelect = false;
            Grid.SelectionMode = DataGridViewSelectionMode.CellSelect;

            Grid.RowHeadersVisible = true;
            Grid.RowHeadersWidth = 30;

            Grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        }

        /// <summary>
        /// 列構成を初期化する。
        /// </summary>
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            DataGridViewCheckBoxColumn recurringCol = new DataGridViewCheckBoxColumn();
            recurringCol.Name = ColRecurring;
            recurringCol.HeaderText = "繰返";
            recurringCol.Width = 40;

            _categoryColumn = new DataGridViewComboBoxColumn();
            _categoryColumn.Name = ColCategory;
            _categoryColumn.HeaderText = "カテゴリ";
            _categoryColumn.Width = 150;
            _categoryColumn.DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton;
            _categoryColumn.DisplayMember = "Name";
            _categoryColumn.ValueMember = "Id";
            _categoryColumn.DataSource = new List<CategoryRec>();

            DataGridViewTextBoxColumn startCol = new DataGridViewTextBoxColumn();
            startCol.Name = ColStartYm;
            startCol.HeaderText = "開始";
            startCol.Width = 80;

            DataGridViewTextBoxColumn endCol = new DataGridViewTextBoxColumn();
            endCol.Name = ColEndYm;
            endCol.HeaderText = "終了";
            endCol.Width = 80;

            DataGridViewTextBoxColumn limitCol = new DataGridViewTextBoxColumn();
            limitCol.Name = ColLimit;
            limitCol.HeaderText = "上限金額";
            limitCol.Width = 130;
            limitCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            limitCol.DefaultCellStyle.Format = "N0";

            Grid.Columns.Add(recurringCol);
            Grid.Columns.Add(_categoryColumn);
            Grid.Columns.Add(startCol);
            Grid.Columns.Add(endCol);
            Grid.Columns.Add(limitCol);

            Font headerFont = new Font("MS Gothic", 9, FontStyle.Bold);
            for (int i = 0; i < Grid.Columns.Count; i++)
            {
                DataGridViewColumn col = Grid.Columns[i];
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.ForeColor = Color.Black;
                col.HeaderCell.Style.BackColor = Color.LightGray;
                col.HeaderCell.Style.Font = headerFont;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            AttachNumericOnly(ColLimit);

            // 初期表示用にカテゴリ DataSource を構築
            RefreshCategoryComboDataSource();

            AttachAmountFormatting("LimitAmount");
        }

        /// <summary>
        /// イベントの登録を行う。
        /// </summary>
        protected override void RegisterEvents()
        {
            Grid.RowPostPaint += Grid_RowPostPaint;
            Grid.CellEndEdit += Grid_CellEndEdit;
            Grid.CellValueChanged += Grid_CellValueChanged;
            Grid.CurrentCellDirtyStateChanged += Grid_CurrentCellDirtyStateChanged;
            Grid.DataError += Grid_DataError;
        }

        /// <summary>
        /// ComboBox などで値不整合時の例外を握りつぶす。
        /// </summary>
        private void Grid_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            // 不正なカテゴリIDなどの場合、例外を出さずにセルをクリアする
            if (e.ColumnIndex >= 0 && Grid.Columns[e.ColumnIndex].Name == ColCategory)
            {
                Grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = null;
                e.ThrowException = false;
            }
        }

        /// <summary>
        /// 行番号（No）を描画する。
        /// </summary>
        private void Grid_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            string no = (e.RowIndex + 1).ToString();
            StringFormat fmt = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            Rectangle rect = new Rectangle(
                e.RowBounds.Left,
                e.RowBounds.Top,
                Grid.RowHeadersWidth,
                e.RowBounds.Height);

            e.Graphics.DrawString(no, Grid.Font, Brushes.Black, rect, fmt);
        }

        /// <summary>
        /// チェックボックス編集完了時のコミット。
        /// </summary>
        private void Grid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (_isInternalUpdate) return;

            if (Grid.IsCurrentCellDirty)
            {
                Grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        /// <summary>
        /// カテゴリグリッドへの参照を設定し、カテゴリ変更イベントを購読する。
        /// </summary>
        public void AttachCategoryGrid(CategoryGrid categoryGrid)
        {
            _categoryGrid = categoryGrid;
            if (_categoryGrid != null)
            {
                _categoryGrid.CategoriesChanged += CategoryGrid_CategoriesChanged;
            }

            RefreshCategoryComboDataSource();
        }

        /// <summary>
        /// CategoryGrid からのカテゴリ変更イベント。
        /// コンボボックスの DataSource を再構築する。
        /// </summary>
        private void CategoryGrid_CategoriesChanged(object sender, EventArgs e)
        {
            RefreshCategoryComboDataSource();
        }

        /// <summary>
        /// カテゴリコンボボックスの DataSource を再構築する。
        /// CategoryGrid の編集中カテゴリを元に、支出カテゴリのみを使用する。
        /// </summary>
        private void RefreshCategoryComboDataSource()
        {
            if (_categoryColumn == null)
            {
                return;
            }

            List<CategoryRec> expCats = GetCurrentExpenseCategories();

            _categoryColumn.DisplayMember = "Name";
            _categoryColumn.ValueMember = "Id";
            _categoryColumn.DataSource = expCats;

            // 存在しないカテゴリIDが設定されているセルはクリアする
            for (int i = 0; i < Grid.Rows.Count; i++)
            {
                DataGridViewRow row = Grid.Rows[i];
                object val = row.Cells[ColCategory].Value;
                if (val == null) continue;

                if (!int.TryParse(Convert.ToString(val), out int cid))
                {
                    row.Cells[ColCategory].Value = null;
                    continue;
                }

                bool found = false;
                for (int j = 0; j < expCats.Count; j++)
                {
                    if (expCats[j].Id == cid)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    row.Cells[ColCategory].Value = null;
                }
            }

            Grid.Invalidate();
        }

        /// <summary>
        /// 現在有効な「支出カテゴリ」一覧を取得する。
        /// CategoryGrid の編集中データを優先し、未設定の場合は AppData を使用する。
        /// </summary>
        private List<CategoryRec> GetCurrentExpenseCategories()
        {
            List<CategoryRec> result = new List<CategoryRec>();

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null) return result;
            int bookId = book.BookID;

            List<CategoryRec> source = new List<CategoryRec>();

            if (_categoryGrid != null)
            {
                source = _categoryGrid.GetEditingCategoriesCopy();
            }
            else
            {
                foreach (CategoryRec c in AppData.Instance.Categories.Values)
                {
                    source.Add(c);
                }
            }

            for (int i = 0; i < source.Count; i++)
            {
                CategoryRec c = source[i];
                if (c.BookID == bookId &&
                    c.Type == TransactionRec.TransactionType.Expense)
                {
                    result.Add(c);
                }
            }

            result.Sort((a, b) =>
                string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

            return result;
        }

        /// <summary>
        /// AppData から繰り返し予算と単月予算を読み込み、
        /// 編集用リストとグリッドに展開する。
        /// </summary>
        public void LoadFromAppData()
        {
            _budgets.Clear();
            Grid.Rows.Clear();

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null) return;

            List<RecurringBudgetRec> list = new List<RecurringBudgetRec>();

            // 1. 繰返予算定義（BookRec.RecurringBudgets）を編集用にコピー
            for (int i = 0; i < book.RecurringBudgets.Count; i++)
            {
                RecurringBudgetRec src = book.RecurringBudgets[i];
                RecurringBudgetRec copy = src.Clone();

                // 繰返定義：StartYearMonth はそのまま表示、EndYearMonth は null（無期限）
                copy.EndYearMonth = null;

                list.Add(copy);
            }

            // 2. 単月予算（各 MonthRec.Budgets の IsRecurring == false）を編集用定義に変換
            foreach (MonthRec m in book.GetAllMonths())
            {
                for (int i = 0; i < m.Budgets.Count; i++)
                {
                    BudgetRec b = m.Budgets[i];
                    if (b.IsRecurring) continue; // 繰返から自動生成された行は除外

                    RecurringBudgetRec def = new RecurringBudgetRec
                    {
                        Id = b.Id,
                        BookID = b.BookID,
                        CategoryId = b.CategoryId,
                        StartYearMonth = b.YearMonth,
                        EndYearMonth = b.YearMonth,
                        LimitAmount = b.LimitAmount,
                        CreatedAt = b.CreatedAt,
                        UpdatedAt = b.UpdatedAt
                    };

                    list.Add(def);
                }
            }

            _budgets.AddRange(list);

            // スナップショット作成
            OriginalBudgetsSnapshot = new List<RecurringBudgetRec>();
            for (int i = 0; i < _budgets.Count; i++)
            {
                OriginalBudgetsSnapshot.Add(_budgets[i].Clone());
            }

            RefreshGrid();
        }

        /// <summary>
        /// 編集用リストの内容をグリッドへ反映する。
        /// </summary>
        private void RefreshGrid()
        {
            _isInternalUpdate = true;
            try
            {
                ExecuteBatch(delegate
                {
                    Grid.Rows.Clear();

                    for (int i = 0; i < _budgets.Count; i++)
                    {
                        RecurringBudgetRec r = _budgets[i];

                        int idx = Grid.Rows.Add();
                        DataGridViewRow row = Grid.Rows[idx];

                        row.Tag = r;

                        bool isRecurring = (r.EndYearMonth == null);

                        row.Cells[ColRecurring].Value = isRecurring;
                        row.Cells[ColCategory].Value = r.CategoryId;

                        if (isRecurring)
                        {
                            // 繰返：開始のみ表示、終了は空欄
                            row.Cells[ColStartYm].Value =
                                (r.StartYearMonth > 0 ? r.StartYearMonth.ToString() : string.Empty);
                            row.Cells[ColEndYm].Value = string.Empty;
                        }
                        else
                        {
                            row.Cells[ColStartYm].Value =
                                (r.StartYearMonth > 0 ? r.StartYearMonth.ToString() : string.Empty);
                            row.Cells[ColEndYm].Value =
                                (r.EndYearMonth.HasValue ? r.EndYearMonth.Value.ToString() : string.Empty);
                        }

                        row.Cells[ColLimit].Value = r.LimitAmount;

                        ApplyRecurringDisable(row, isRecurring);
                    }
                });
            }
            finally
            {
                _isInternalUpdate = false;
            }
        }

        /// <summary>
        /// セル値変更時の処理。
        /// </summary>
        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_isInternalUpdate) return;
            if (e.RowIndex < 0) return;

            DataGridViewRow row = Grid.Rows[e.RowIndex];
            RecurringBudgetRec rec = row.Tag as RecurringBudgetRec;
            if (rec == null) return;

            string col = Grid.Columns[e.ColumnIndex].Name;

            if (col == ColRecurring)
            {
                bool isRecurring = false;
                object val = row.Cells[ColRecurring].Value;
                if (val != null)
                {
                    // DataGridViewCheckBox の値を安全に bool 化
                    isRecurring = Convert.ToBoolean(val);
                }

                if (isRecurring)
                {
                    // 繰返 ON: 終了年月は無期限（null）、セルは空表示
                    rec.EndYearMonth = null;
                    row.Cells[ColEndYm].Value = string.Empty;
                }

                ApplyRecurringDisable(row, isRecurring);
            }
        }

        /// <summary>
        /// セル編集終了時の処理。
        /// </summary>
        private void Grid_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (_isInternalUpdate) return;
            if (e.RowIndex < 0) return;

            DataGridViewRow row = Grid.Rows[e.RowIndex];
            RecurringBudgetRec rec = row.Tag as RecurringBudgetRec;
            if (rec == null) return;

            string col = Grid.Columns[e.ColumnIndex].Name;

            if (col == ColStartYm)
            {
                string s = Convert.ToString(row.Cells[ColStartYm].Value);
                if (string.IsNullOrWhiteSpace(s))
                {
                    rec.StartYearMonth = 0;
                    return;
                }

                if (!ValidateYmCell(row.Cells[ColStartYm])) return;

                if (int.TryParse(s, out int ym))
                {
                    rec.StartYearMonth = ym;
                }

                // 非繰返 かつ 終了年月が空の場合は開始年月と同じにする
                bool isRecurring = false;
                object val = row.Cells[ColRecurring].Value;
                if (val != null)
                {
                    isRecurring = Convert.ToBoolean(val);
                }

                string endText = Convert.ToString(row.Cells[ColEndYm].Value);
                if (!isRecurring && string.IsNullOrWhiteSpace(endText))
                {
                    rec.EndYearMonth = rec.StartYearMonth;
                    row.Cells[ColEndYm].Value = rec.StartYearMonth.ToString();
                }
            }
            else if (col == ColEndYm)
            {
                string v = row.Cells[ColEndYm].Value == null
                    ? string.Empty
                    : row.Cells[ColEndYm].Value.ToString();

                bool isRecurring = false;
                object val = row.Cells[ColRecurring].Value;
                if (val != null)
                {
                    isRecurring = Convert.ToBoolean(val);
                }

                // 繰返行は終了編集不可のはずだが、念のためガード
                if (isRecurring)
                {
                    row.Cells[ColEndYm].Value = string.Empty;
                    rec.EndYearMonth = null;
                    return;
                }

                if (string.IsNullOrWhiteSpace(v))
                {
                    // 空欄の場合は開始年月と同じにする（1か月分）
                    if (rec.StartYearMonth > 0)
                    {
                        rec.EndYearMonth = rec.StartYearMonth;
                        row.Cells[ColEndYm].Value = rec.StartYearMonth.ToString();
                    }
                    else
                    {
                        rec.EndYearMonth = null;
                        row.Cells[ColEndYm].Value = string.Empty;
                    }
                }
                else
                {
                    if (!ValidateYmCell(row.Cells[ColEndYm])) return;

                    if (int.TryParse(v, out int ym))
                    {
                        // 終了 < 開始 の場合は開始に合わせる
                        if (rec.StartYearMonth > 0 && ym < rec.StartYearMonth)
                        {
                            MessageBox.Show(
                                "終了年月は開始年月以上を指定してください。",
                                "入力エラー",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);

                            rec.EndYearMonth = rec.StartYearMonth;
                            row.Cells[ColEndYm].Value = rec.StartYearMonth.ToString();
                        }
                        else
                        {
                            rec.EndYearMonth = ym;
                        }
                    }
                }
            }
            else if (col == ColLimit)
            {
                if (decimal.TryParse(Convert.ToString(row.Cells[ColLimit].Value), out decimal amt))
                {
                    rec.LimitAmount = amt;
                }
            }
            else if (col == ColCategory)
            {
                if (int.TryParse(Convert.ToString(row.Cells[ColCategory].Value), out int cid))
                {
                    rec.CategoryId = cid;
                }
            }
        }

        /// <summary>
        /// yyyyMM 形式のセル値を検証する。
        /// </summary>
        private bool ValidateYmCell(DataGridViewCell cell)
        {
            string s = Convert.ToString(cell.Value);
            if (!ValidateYmFormat(s))
            {
                MessageBox.Show("年月は yyyyMM 形式で入力してください。", "入力エラー",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cell.Value = string.Empty;
                return false;
            }
            return true;
        }

        /// <summary>
        /// yyyyMM の形式をチェックする。
        /// </summary>
        public static bool ValidateYmFormat(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            if (text.Length != 6) return false;

            if (!int.TryParse(text, out int ym)) return false;

            int year = ym / 100;
            int month = ym % 100;

            if (year < 2000) return false;
            if (month < 1 || month > 12) return false;

            return true;
        }

        /// <summary>
        /// 繰返フラグに応じて年月セルの編集可否・背景色を切り替える。
        /// ・繰返：開始 = 編集可、終了 = 編集不可
        /// ・単月：両方編集可
        /// </summary>
        private void ApplyRecurringDisable(DataGridViewRow row, bool isRecurring)
        {
            // 開始は常に編集可
            row.Cells[ColStartYm].ReadOnly = false;
            row.Cells[ColStartYm].Style.BackColor = Color.White;

            // 終了は繰返 ON のときだけ編集不可
            row.Cells[ColEndYm].ReadOnly = isRecurring;
            row.Cells[ColEndYm].Style.BackColor = isRecurring ? Color.LightGray : Color.White;
        }

        /// <summary>
        /// 新しい予算行を追加する。
        /// </summary>
        public void AddBudgetRow()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null) return;

            List<CategoryRec> expCats = GetCurrentExpenseCategories();

            if (expCats.Count == 0)
            {
                MessageBox.Show("先に支出カテゴリを追加してください。", "情報",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int nowYM = DateTime.Now.Year * 100 + DateTime.Now.Month;

            RecurringBudgetRec rec = new RecurringBudgetRec
            {
                Id = GetNewTempId(),
                BookID = book.BookID,
                CategoryId = expCats[0].Id,
                StartYearMonth = nowYM,
                EndYearMonth = nowYM,
                LimitAmount = 0
            };

            _budgets.Add(rec);

            _isInternalUpdate = true;
            try
            {
                int rowIndex = Grid.Rows.Add();
                DataGridViewRow row = Grid.Rows[rowIndex];

                row.Tag = rec;
                row.Cells[ColRecurring].Value = false;
                row.Cells[ColCategory].Value = rec.CategoryId;
                row.Cells[ColStartYm].Value = rec.StartYearMonth.ToString();
                row.Cells[ColEndYm].Value = rec.EndYearMonth.ToString();
                row.Cells[ColLimit].Value = rec.LimitAmount;

                Grid.CurrentCell = row.Cells[ColCategory];
                Grid.BeginEdit(true);
            }
            finally
            {
                _isInternalUpdate = false;
            }
        }

        /// <summary>
        /// 選択中の行を削除する。
        /// </summary>
        public void DeleteSelected()
        {
            if (Grid.CurrentRow == null) return;

            RecurringBudgetRec rec = Grid.CurrentRow.Tag as RecurringBudgetRec;
            if (rec == null) return;

            _budgets.Remove(rec);

            _isInternalUpdate = true;
            try
            {
                Grid.Rows.Remove(Grid.CurrentRow);
            }
            finally
            {
                _isInternalUpdate = false;
            }
        }

        /// <summary>
        /// 編集結果を AppData.CurrentBook へ反映する。
        /// ・繰返行 → BookRec.RecurringBudgets
        /// ・単月行 → 各 MonthRec.Budgets（非 IsRecurring）に展開
        /// </summary>
        public void ApplyToAppData()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null) return;

            // グリッド上の行を、繰返定義 / 単月定義 に分類
            List<RecurringBudgetRec> recurringDefs = new List<RecurringBudgetRec>();
            List<RecurringBudgetRec> nonRecurringDefs = new List<RecurringBudgetRec>();

            for (int i = 0; i < Grid.Rows.Count; i++)
            {
                DataGridViewRow row = Grid.Rows[i];
                RecurringBudgetRec rec = row.Tag as RecurringBudgetRec;
                if (rec == null) continue;

                bool isRecurring = false;
                object val = row.Cells[ColRecurring].Value;
                if (val != null)
                {
                    isRecurring = Convert.ToBoolean(val);
                }

                if (isRecurring)
                {
                    // 繰返定義：開始年月必須、終了は無期限(null)
                    if (rec.StartYearMonth <= 0)
                    {
                        continue;
                    }

                    RecurringBudgetRec def = rec.Clone();
                    def.EndYearMonth = null;
                    recurringDefs.Add(def);
                }
                else
                {
                    // 単月予算定義：StartYearMonth > 0 が前提
                    if (rec.StartYearMonth <= 0)
                    {
                        continue;
                    }

                    RecurringBudgetRec def = rec.Clone();
                    if (!def.EndYearMonth.HasValue || def.EndYearMonth.Value < def.StartYearMonth)
                    {
                        def.EndYearMonth = def.StartYearMonth;
                    }
                    nonRecurringDefs.Add(def);
                }
            }

            // 1. 繰返予算定義を BookRec に反映
            book.RecurringBudgets.Clear();
            for (int i = 0; i < recurringDefs.Count; i++)
            {
                book.RecurringBudgets.Add(recurringDefs[i]);
            }

            // 2. 既存の単月予算（IsRecurring == false）を一旦クリア
            book.ClearAllNonRecurringBudgets();

            // 3. 画面上の単月定義から、各月の BudgetRec を生成
            book.ApplyNonRecurringBudgetDefinitions(nonRecurringDefs);

            // 4. 繰返予算を各月に再適用（単月予算があるカテゴリは優先）
            book.ApplyRecurringBudgetsToAllMonths();
        }

        /// <summary>
        /// 画面表示用リストが初期スナップショットから変更されているかどうかを判定する。
        /// </summary>
        public bool HasChanged()
        {
            if (_budgets.Count != OriginalBudgetsSnapshot.Count)
            {
                return true;
            }

            for (int i = 0; i < _budgets.Count; i++)
            {
                if (!IsSame(_budgets[i], OriginalBudgetsSnapshot[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 2つの RecurringBudgetRec が同じ内容かどうかを比較する。
        /// </summary>
        private bool IsSame(RecurringBudgetRec a, RecurringBudgetRec b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;

            if (a.Id != b.Id) return false;
            if (a.BookID != b.BookID) return false;
            if (a.CategoryId != b.CategoryId) return false;
            if (a.StartYearMonth != b.StartYearMonth) return false;
            if (a.EndYearMonth != b.EndYearMonth) return false;
            if (a.LimitAmount != b.LimitAmount) return false;

            return true;
        }

        /// <summary>
        /// グリッド上の全行を検証する。
        /// 必須チェック・年月形式チェック・金額チェック・期間重複チェックを行う。
        /// </summary>
        public bool ValidateAllRows(out string errorMessage)
        {
            // まず行ごとの単体チェック
            List<BudgetRange> ranges = new List<BudgetRange>();

            for (int i = 0; i < Grid.Rows.Count; i++)
            {
                DataGridViewRow row = Grid.Rows[i];
                int rowNo = row.Index + 1;

                string cat = Convert.ToString(row.Cells[ColCategory].Value);
                string start = Convert.ToString(row.Cells[ColStartYm].Value);
                string end = Convert.ToString(row.Cells[ColEndYm].Value);
                string limit = Convert.ToString(row.Cells[ColLimit].Value);

                bool isRecurring = false;
                object recurringVal = row.Cells[ColRecurring].Value;
                if (recurringVal != null)
                {
                    isRecurring = Convert.ToBoolean(recurringVal);
                }

                if (string.IsNullOrWhiteSpace(cat))
                {
                    errorMessage = string.Format("カテゴリが未選択です。\n予算タブ 行: {0}", rowNo);
                    return false;
                }

                if (!int.TryParse(cat, out int categoryId))
                {
                    errorMessage = string.Format("カテゴリが不正です。\n予算タブ 行: {0}", rowNo);
                    return false;
                }

                // 開始年月は繰返／単月どちらも必須
                if (string.IsNullOrWhiteSpace(start) || !ValidateYmFormat(start))
                {
                    errorMessage = string.Format("開始年月が不正です (yyyyMM)。\n予算タブ 行: {0}", rowNo);
                    return false;
                }

                int startYm = int.Parse(start);

                int endYm;
                if (isRecurring)
                {
                    // 繰返：終了は入力不可・常に無期限扱いとし、内部チェック用に大きな値を使う
                    endYm = 999912;
                    if (!string.IsNullOrWhiteSpace(end))
                    {
                        errorMessage = string.Format("繰返行の終了年月は空欄にしてください。\n予算タブ 行: {0}", rowNo);
                        return false;
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(end))
                    {
                        // 空欄なら 1ヶ月分（開始＝終了）
                        endYm = startYm;
                    }
                    else
                    {
                        if (!ValidateYmFormat(end))
                        {
                            errorMessage = string.Format("終了年月が不正です (yyyyMM)。\n予算タブ 行: {0}", rowNo);
                            return false;
                        }

                        endYm = int.Parse(end);
                        if (endYm < startYm)
                        {
                            errorMessage = string.Format("終了年月は開始年月以上を指定してください。\n予算タブ 行: {0}", rowNo);
                            return false;
                        }
                    }
                }

                if (!decimal.TryParse(limit, out decimal tmp))
                {
                    errorMessage = string.Format("上限金額が不正です。\n予算タブ 行: {0}", rowNo);
                    return false;
                }

                ranges.Add(new BudgetRange
                {
                    RowNo = rowNo,
                    CategoryId = categoryId,
                    StartYm = startYm,
                    EndYm = endYm
                });
            }

            // 期間重複チェック（同じカテゴリで月がかぶらないこと）
            for (int i = 0; i < ranges.Count; i++)
            {
                for (int j = i + 1; j < ranges.Count; j++)
                {
                    if (ranges[i].CategoryId != ranges[j].CategoryId) continue;

                    // 重複条件： !(end1 < start2 || end2 < start1)
                    if (!(ranges[i].EndYm < ranges[j].StartYm || ranges[j].EndYm < ranges[i].StartYm))
                    {
                        errorMessage = string.Format(
                            "同じカテゴリで期間が重複している行があります。\n" +
                            "予算タブ 行: {0} と {1}",
                            ranges[i].RowNo, ranges[j].RowNo);
                        return false;
                    }
                }
            }

            errorMessage = null;
            return true;
        }

        private sealed class BudgetRange
        {
            public int RowNo { get; set; }
            public int CategoryId { get; set; }
            public int StartYm { get; set; }
            public int EndYm { get; set; }
        }

        /// <summary>
        /// 一時的な負の ID を採番する。
        /// </summary>
        private int GetNewTempId()
        {
            if (_budgets.Count == 0) return -1;

            int min = _budgets[0].Id;
            for (int i = 1; i < _budgets.Count; i++)
            {
                if (_budgets[i].Id < min)
                {
                    min = _budgets[i].Id;
                }
            }

            if (min >= 0) return -1;
            return min - 1;
        }

        /// <summary>
        /// 編集中の繰返予算・単月予算定義で使用されているカテゴリIDかどうかを判定する。
        /// CategoryGrid 側からのチェックに利用される。
        /// </summary>
        public bool IsCategoryUsedInRecurring(int categoryId)
        {
            for (int i = 0; i < _budgets.Count; i++)
            {
                if (_budgets[i].CategoryId == categoryId)
                {
                    return true;
                }
            }
            return false;
        }
    }
}