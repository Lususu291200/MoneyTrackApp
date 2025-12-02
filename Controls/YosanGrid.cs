using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MoneyTrack.Models;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// 予算設定グリッドクラス。
    /// 繰返予算と単月予算の編集を行い、ApplyToAppData 実行時に Book の予算情報へ反映する。
    /// </summary>
    public sealed class YosanGrid : BaseGridControl
    {
        #region 定数・フィールド

        /// <summary>
        /// 繰返フラグ列の列名。
        /// </summary>
        private const string ColRecurring = "IsRecurring";

        /// <summary>
        /// カテゴリID列の列名。
        /// </summary>
        private const string ColCategory = "CategoryId";

        /// <summary>
        /// 開始年月列の列名。
        /// </summary>
        private const string ColStartYm = "StartYearMonth";

        /// <summary>
        /// 終了年月列の列名。
        /// </summary>
        private const string ColEndYm = "EndYearMonth";

        /// <summary>
        /// 上限金額列の列名。
        /// </summary>
        private const string ColLimit = "LimitAmount";

        /// <summary>
        /// 編集用の予算定義リスト。
        /// 繰返行と単月行の両方を保持する。
        /// </summary>
        private readonly List<RecurringBudgetRec> _budgets = new List<RecurringBudgetRec>();

        /// <summary>
        /// 初期状態のスナップショット。
        /// HasChanged 判定に使用する。
        /// </summary>
        public List<RecurringBudgetRec> OriginalBudgetsSnapshot = new List<RecurringBudgetRec>();

        /// <summary>
        /// 内部更新中フラグ。
        /// イベントハンドラの多重処理を防止する。
        /// </summary>
        private bool _isInternalUpdate = false;

        /// <summary>
        /// カテゴリ設定グリッドへの参照。
        /// 編集中カテゴリ一覧の取得に使用する。
        /// </summary>
        private CategoryGrid _categoryGrid;

        /// <summary>
        /// カテゴリ列オブジェクト。
        /// DataSource の差し替えに使用する。
        /// </summary>
        private DataGridViewComboBoxColumn _categoryColumn;

        #endregion

        #region グリッド初期化

        /// <summary>
        /// グリッドの基本設定を行う。
        /// </summary>
        /// <returns>なし。</returns>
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
        /// グリッド列の構成を初期化する。
        /// </summary>
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            DataGridViewCheckBoxColumn recurringCol = new DataGridViewCheckBoxColumn
            {
                Name = ColRecurring,
                HeaderText = "繰返",
                Width = 40
            };

            _categoryColumn = new DataGridViewComboBoxColumn
            {
                Name = ColCategory,
                HeaderText = "カテゴリ",
                Width = 150,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing,
                DisplayMember = "Name",
                ValueMember = "Id",
                DataSource = new List<CategoryRec>()
            };

            DataGridViewTextBoxColumn startCol = new DataGridViewTextBoxColumn
            {
                Name = ColStartYm,
                HeaderText = "開始",
                Width = 80
            };

            DataGridViewTextBoxColumn endCol = new DataGridViewTextBoxColumn
            {
                Name = ColEndYm,
                HeaderText = "終了",
                Width = 80
            };

            DataGridViewTextBoxColumn limitCol = new DataGridViewTextBoxColumn
            {
                Name = ColLimit,
                HeaderText = "上限金額",
                Width = 130
            };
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

            // 上限金額列は数値のみ入力可とする。
            AttachNumericOnly(ColLimit);

            // 初期表示用にカテゴリコンボボックスの DataSource を構築する。
            RefreshCategoryComboDataSource();

            // 金額表示用のフォーマットを適用する。
            AttachAmountFormatting(ColLimit);
        }

        /// <summary>
        /// グリッドの各種イベントを登録する。
        /// </summary>
        protected override void RegisterEvents()
        {
            Grid.RowPostPaint += Grid_RowPostPaint;
            Grid.CellEndEdit += Grid_CellEndEdit;
            Grid.CellValueChanged += Grid_CellValueChanged;
            Grid.CurrentCellDirtyStateChanged += Grid_CurrentCellDirtyStateChanged;
            Grid.DataError += Grid_DataError;
        }

        #endregion

        #region 描画・基本イベント

        /// <summary>
        /// DataError 発生時にカテゴリ不整合を補正する。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">データエラーイベント引数。</param>
        private void Grid_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            if (e.ColumnIndex >= 0 && Grid.Columns[e.ColumnIndex].Name == ColCategory)
            {
                Grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = null;
                e.ThrowException = false;
            }
        }

        /// <summary>
        /// 行ヘッダーに行番号を描画する。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">行描画イベント引数。</param>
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
        /// チェックボックスセルの編集確定を制御する。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">イベント引数。</param>
        private void Grid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (_isInternalUpdate)
            {
                return;
            }

            if (Grid.IsCurrentCellDirty)
            {
                Grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        #endregion

        #region カテゴリ関連

        /// <summary>
        /// カテゴリグリッドを接続し、カテゴリ変更通知を受け取れるようにする。
        /// </summary>
        /// <param name="categoryGrid">接続するカテゴリグリッド。</param>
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
        /// カテゴリグリッドのカテゴリ変更通知を受け取り、DataSource を更新する。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">イベント引数。</param>
        private void CategoryGrid_CategoriesChanged(object sender, EventArgs e)
        {
            RefreshCategoryComboDataSource();
        }

        /// <summary>
        /// 支出カテゴリ一覧をカテゴリ列の DataSource に設定し、不整合なセル値を補正する。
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

            // グリッド内の既存値と DataSource の整合性をチェックする。
            for (int i = 0; i < Grid.Rows.Count; i++)
            {
                DataGridViewRow row = Grid.Rows[i];
                object val = row.Cells[ColCategory].Value;
                if (val == null)
                {
                    continue;
                }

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
        /// 現在有効な支出カテゴリ一覧を取得する。
        /// CategoryGrid の編集内容があればそれを優先し、なければ AppData のカテゴリを使用する。
        /// </summary>
        /// <returns>有効な支出カテゴリのリスト。</returns>
        private List<CategoryRec> GetCurrentExpenseCategories()
        {
            List<CategoryRec> result = new List<CategoryRec>();

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return result;
            }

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

        #endregion

        #region データ読み込み・表示

        /// <summary>
        /// AppData から繰返予算および単月予算を読み込み、編集用リストとグリッドへ展開する。
        /// </summary>
        public void LoadFromAppData()
        {
            _budgets.Clear();
            Grid.Rows.Clear();

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            List<RecurringBudgetRec> list = new List<RecurringBudgetRec>();

            // Book に保持されている繰返予算定義を編集用にコピーする。
            for (int i = 0; i < book.RecurringBudgets.Count; i++)
            {
                RecurringBudgetRec src = book.RecurringBudgets[i];
                RecurringBudgetRec copy = src.Clone();

                // 繰返定義は EndYearMonth を null（無期限）として扱う。
                copy.EndYearMonth = null;

                list.Add(copy);
            }

            // 各月に登録されている単月予算（IsRecurring が false のもの）を編集用に変換する。
            foreach (MonthRec m in book.GetAllMonths())
            {
                for (int i = 0; i < m.Budgets.Count; i++)
                {
                    BudgetRec b = m.Budgets[i];
                    if (b.IsRecurring)
                    {
                        continue;
                    }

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

            // 初期状態のスナップショットを作成する。
            OriginalBudgetsSnapshot = new List<RecurringBudgetRec>();
            for (int i = 0; i < _budgets.Count; i++)
            {
                OriginalBudgetsSnapshot.Add(_budgets[i].Clone());
            }

            RefreshGrid();
        }

        /// <summary>
        /// 編集用リストの内容をグリッドに再描画する。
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

                        row.Cells[ColStartYm].Value =
                            (r.StartYearMonth > 0 ? r.StartYearMonth.ToString() : string.Empty);

                        if (isRecurring)
                        {
                            row.Cells[ColEndYm].Value = string.Empty;
                        }
                        else
                        {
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

        #endregion

        #region 編集イベント

        /// <summary>
        /// セル値変更時の処理を行う。
        /// 現状は繰返フラグ変更時の挙動のみを扱う。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">セルイベント引数。</param>
        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_isInternalUpdate)
            {
                return;
            }

            if (e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow row = Grid.Rows[e.RowIndex];
            RecurringBudgetRec rec = row.Tag as RecurringBudgetRec;
            if (rec == null)
            {
                return;
            }

            string col = Grid.Columns[e.ColumnIndex].Name;

            if (col == ColRecurring)
            {
                bool isRecurring = false;

                object val = row.Cells[ColRecurring].Value;
                if (val != null)
                {
                    isRecurring = Convert.ToBoolean(val);
                }

                if (isRecurring)
                {
                    // 繰返行になった場合は EndYearMonth を無期限扱い（null）とし、セルは空表示にする。
                    rec.EndYearMonth = null;
                    row.Cells[ColEndYm].Value = string.Empty;
                }

                ApplyRecurringDisable(row, isRecurring);
            }
        }

        /// <summary>
        /// セル編集終了時に、内部モデル（RecurringBudgetRec）へ値を反映する。
        /// </summary>
        /// <param name="sender">イベント送信元。</param>
        /// <param name="e">セルイベント引数。</param>
        private void Grid_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (_isInternalUpdate)
            {
                return;
            }

            if (e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow row = Grid.Rows[e.RowIndex];
            RecurringBudgetRec rec = row.Tag as RecurringBudgetRec;
            if (rec == null)
            {
                return;
            }

            string col = Grid.Columns[e.ColumnIndex].Name;

            if (col == ColStartYm)
            {
                string s = Convert.ToString(row.Cells[ColStartYm].Value);
                if (string.IsNullOrWhiteSpace(s))
                {
                    // 開始年月が空になった場合は 0 として扱う。
                    rec.StartYearMonth = 0;
                    return;
                }

                if (!ValidateYmCell(row.Cells[ColStartYm]))
                {
                    return;
                }

                if (int.TryParse(s, out int ym))
                {
                    rec.StartYearMonth = ym;
                }

                // 非繰返行で終了年月が空の場合は、開始年月と同一月として扱う。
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

                // 繰返行の場合は終了編集不可のはずだが、念のためガードする。
                if (isRecurring)
                {
                    row.Cells[ColEndYm].Value = string.Empty;
                    rec.EndYearMonth = null;
                    return;
                }

                if (string.IsNullOrWhiteSpace(v))
                {
                    // 空欄の場合は 1 か月分（開始＝終了）として扱う。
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
                    if (!ValidateYmCell(row.Cells[ColEndYm]))
                    {
                        return;
                    }

                    if (int.TryParse(v, out int ym))
                    {
                        // 終了年月が開始年月より小さい場合はエラーとし、開始年月に合わせる。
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

        #endregion

        #region 年月検証・表示制御

        /// <summary>
        /// 年月セルの値が yyyyMM 形式かどうかを検証する。
        /// </summary>
        /// <param name="cell">検証対象のセル。</param>
        /// <returns>形式が正しければ true、誤っていれば false。</returns>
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
        /// 文字列が yyyyMM 形式の年月かどうかを判定する。
        /// </summary>
        /// <param name="text">判定対象の文字列。</param>
        /// <returns>yyyyMM 形式かつ妥当な年月であれば true、それ以外は false。</returns>
        public static bool ValidateYmFormat(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            if (text.Length != 6)
            {
                return false;
            }

            if (!int.TryParse(text, out int ym))
            {
                return false;
            }

            int year = ym / 100;
            int month = ym % 100;

            if (year < 2000)
            {
                return false;
            }

            if (month < 1 || month > 12)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// 繰返フラグに応じて開始・終了年月セルの編集可否と背景色を切り替える。
        /// 繰返行は終了年月を編集不可とする。
        /// </summary>
        /// <param name="row">対象の行。</param>
        /// <param name="isRecurring">繰返行かどうか。</param>
        private void ApplyRecurringDisable(DataGridViewRow row, bool isRecurring)
        {
            // 開始年月は常に編集可能。
            row.Cells[ColStartYm].ReadOnly = false;
            row.Cells[ColStartYm].Style.BackColor = Color.White;

            // 繰返行の場合のみ終了年月を編集不可とし、背景色をグレーにする。
            row.Cells[ColEndYm].ReadOnly = isRecurring;
            row.Cells[ColEndYm].Style.BackColor = isRecurring ? Color.LightGray : Color.White;
        }

        #endregion

        #region 行追加・削除

        /// <summary>
        /// 新しい予算行を追加する。
        /// 先頭の支出カテゴリと当月を初期値として使用する。
        /// </summary>
        public void AddBudgetRow()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            List<CategoryRec> expCats = GetCurrentExpenseCategories();

            if (expCats.Count == 0)
            {
                MessageBox.Show("先に支出カテゴリを追加してください。", "情報",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int nowYm = DateTime.Now.Year * 100 + DateTime.Now.Month;

            RecurringBudgetRec rec = new RecurringBudgetRec
            {
                Id = GetNewTempId(),
                BookID = book.BookID,
                CategoryId = expCats[0].Id,
                StartYearMonth = nowYm,
                EndYearMonth = nowYm,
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
        /// 現在選択中の行を削除する。
        /// </summary>
        public void DeleteSelected()
        {
            if (Grid.CurrentRow == null)
            {
                return;
            }

            RecurringBudgetRec rec = Grid.CurrentRow.Tag as RecurringBudgetRec;
            if (rec == null)
            {
                return;
            }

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

        #endregion

        #region AppData 反映

        /// <summary>
        /// 編集結果を AppData.CurrentBook に反映する。
        /// 繰返行は BookRec.RecurringBudgets に、単月行は各 MonthRec.Budgets に展開する。
        /// </summary>
        public void ApplyToAppData()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            // グリッド上の行を繰返定義と単月定義に分類する。
            List<RecurringBudgetRec> recurringDefs = new List<RecurringBudgetRec>();
            List<RecurringBudgetRec> nonRecurringDefs = new List<RecurringBudgetRec>();

            for (int i = 0; i < Grid.Rows.Count; i++)
            {
                DataGridViewRow row = Grid.Rows[i];
                RecurringBudgetRec rec = row.Tag as RecurringBudgetRec;
                if (rec == null)
                {
                    continue;
                }

                bool isRecurring = false;
                object val = row.Cells[ColRecurring].Value;
                if (val != null)
                {
                    isRecurring = Convert.ToBoolean(val);
                }

                if (isRecurring)
                {
                    // 繰返定義は開始年月が必須。終了は無期限（null）とする。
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
                    // 単月予算定義は StartYearMonth が 0 より大きいことが前提。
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

            // BookRec の繰返予算定義を置き換える。
            book.RecurringBudgets.Clear();
            for (int i = 0; i < recurringDefs.Count; i++)
            {
                book.RecurringBudgets.Add(recurringDefs[i]);
            }

            // 既存の単月予算（IsRecurring == false）を全て削除する。
            book.ClearAllNonRecurringBudgets();

            // 画面上の単月定義から各月の BudgetRec を生成する。
            book.ApplyNonRecurringBudgetDefinitions(nonRecurringDefs);

            // 繰返予算を各月に再適用する（単月予算があるカテゴリは優先される）。
            book.ApplyRecurringBudgetsToAllMonths();
        }

        #endregion

        #region 変更検出

        /// <summary>
        /// 編集用リストが初期スナップショットから変更されているかどうかを判定する。
        /// </summary>
        /// <returns>変更があれば true、なければ false。</returns>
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
        /// 2 つの RecurringBudgetRec が同じ内容かどうかを比較する。
        /// </summary>
        /// <param name="a">比較対象 A。</param>
        /// <param name="b">比較対象 B。</param>
        /// <returns>同じ内容であれば true、異なれば false。</returns>
        private bool IsSame(RecurringBudgetRec a, RecurringBudgetRec b)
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

            if (a.CategoryId != b.CategoryId)
            {
                return false;
            }

            if (a.StartYearMonth != b.StartYearMonth)
            {
                return false;
            }

            if (a.EndYearMonth != b.EndYearMonth)
            {
                return false;
            }

            if (a.LimitAmount != b.LimitAmount)
            {
                return false;
            }

            return true;
        }

        #endregion

        #region 全行検証

        /// <summary>
        /// グリッド上の全行について必須項目・年月形式・金額・期間重複を検証する。
        /// </summary>
        /// <param name="errorMessage">エラー内容を格納する出力パラメーター。正常時は null。</param>
        /// <returns>全ての行が正常であれば true、エラーがあれば false。</returns>
        public bool ValidateAllRows(out string errorMessage)
        {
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

                if (string.IsNullOrWhiteSpace(start) || !ValidateYmFormat(start))
                {
                    errorMessage = string.Format("開始年月が不正です (yyyyMM)。\n予算タブ 行: {0}", rowNo);
                    return false;
                }

                int startYm = int.Parse(start);

                int endYm;
                if (isRecurring)
                {
                    // 繰返行は内部チェック用に終了年月を非常に大きな値として扱う。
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
                        // 空欄の場合は開始年月と同じ月とみなす。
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

            // 同一カテゴリ内で期間が重複していないかをチェックする。
            for (int i = 0; i < ranges.Count; i++)
            {
                for (int j = i + 1; j < ranges.Count; j++)
                {
                    if (ranges[i].CategoryId != ranges[j].CategoryId)
                    {
                        continue;
                    }

                    if (!(ranges[i].EndYm < ranges[j].StartYm || ranges[j].EndYm < ranges[i].StartYm))
                    {
                        errorMessage = string.Format(
                            "同じカテゴリで期間が重複している行があります。\n予算タブ 行: {0} と {1}",
                            ranges[i].RowNo,
                            ranges[j].RowNo);
                        return false;
                    }
                }
            }

            errorMessage = null;
            return true;
        }

        /// <summary>
        /// 期間重複チェックに使用する行情報。
        /// </summary>
        private sealed class BudgetRange
        {
            /// <summary>
            /// 行番号。
            /// </summary>
            public int RowNo { get; set; }

            /// <summary>
            /// カテゴリID。
            /// </summary>
            public int CategoryId { get; set; }

            /// <summary>
            /// 期間開始年月。
            /// </summary>
            public int StartYm { get; set; }

            /// <summary>
            /// 期間終了年月。
            /// </summary>
            public int EndYm { get; set; }
        }

        #endregion

        #region 補助メソッド

        /// <summary>
        /// 一時的な負の ID を採番する。
        /// 既存 ID の最小値からさらに小さい値を返す。
        /// </summary>
        /// <returns>新しく採番された一時的な負の ID。</returns>
        private int GetNewTempId()
        {
            if (_budgets.Count == 0)
            {
                return -1;
            }

            int min = _budgets[0].Id;
            for (int i = 1; i < _budgets.Count; i++)
            {
                if (_budgets[i].Id < min)
                {
                    min = _budgets[i].Id;
                }
            }

            if (min >= 0)
            {
                return -1;
            }

            return min - 1;
        }

        /// <summary>
        /// 編集中の繰返・単月予算定義の中で、指定カテゴリIDが使用されているかどうかを判定する。
        /// </summary>
        /// <param name="categoryId">チェック対象のカテゴリID。</param>
        /// <returns>使用されていれば true、使用されていなければ false。</returns>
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

        #endregion
    }
}