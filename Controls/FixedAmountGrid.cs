using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MoneyTrack.AppResources;
using MoneyTrack.Models;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// 固定金額設定用のグリッド。
    /// 開始年月・終了年月・日付・カテゴリ・名前・金額を入力し、
    /// OK時に FixedAmountRec と対応する取引を生成する。
    /// </summary>
    public sealed class FixedAmountGrid : BaseGridControl
    {
        #region 定数

        private const string ColCategory = "CategoryId";
        private const string ColStartYm = "StartYearMonth";
        private const string ColEndYm = "EndYearMonth";
        private const string ColDay = "DayOfMonth";
        private const string ColItemName = "ItemName";
        private const string ColAmount = "Amount";
        private const string ColPaymentMethod = "PaymentMethod";

        #endregion

        #region フィールド

        private readonly List<FixedAmountRec> _fixedAmounts = new List<FixedAmountRec>();
        public List<FixedAmountRec> OriginalSnapshot = new List<FixedAmountRec>();

        private bool _isInternalUpdate = false;

        private DataGridViewComboBoxColumn _categoryColumn;
        private CategoryGrid _categoryGrid;

        #endregion

        #region カテゴリ関連

        /// <summary>
        /// カテゴリグリッドへの参照を設定し、カテゴリ変更イベントを購読する。
        /// </summary>
        /// <param name="categoryGrid">カテゴリグリッド</param>
        public void AttachCategoryGrid(CategoryGrid categoryGrid)
        {
            _categoryGrid = categoryGrid;

            if (_categoryGrid != null)
            {
                _categoryGrid.CategoriesChanged += CategoryGrid_CategoriesChanged;
            }

            RefreshCategoryDataSource();
        }

        /// <summary>
        /// CategoryGrid からの変更通知を受け取り、DataSource を更新する。
        /// </summary>
        private void CategoryGrid_CategoriesChanged(object sender, EventArgs e)
        {
            RefreshCategoryDataSource();
        }

        #endregion

        #region 初期化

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
        /// 列を初期化する。
        /// </summary>
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            _categoryColumn = new DataGridViewComboBoxColumn();
            _categoryColumn.Name = ColCategory;
            _categoryColumn.HeaderText = "カテゴリ";
            _categoryColumn.Width = 140;
            _categoryColumn.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
            _categoryColumn.DisplayMember = "Name";
            _categoryColumn.ValueMember = "Id";
            _categoryColumn.DataSource = new List<CategoryRec>();

            DataGridViewTextBoxColumn startCol = new DataGridViewTextBoxColumn();
            startCol.Name = ColStartYm;
            startCol.HeaderText = "開始年月";
            startCol.Width = 80;

            DataGridViewTextBoxColumn endCol = new DataGridViewTextBoxColumn();
            endCol.Name = ColEndYm;
            endCol.HeaderText = "終了年月";
            endCol.Width = 80;

            DataGridViewTextBoxColumn dayCol = new DataGridViewTextBoxColumn();
            dayCol.Name = ColDay;
            dayCol.HeaderText = "日";
            dayCol.Width = 40;

            DataGridViewTextBoxColumn nameCol = new DataGridViewTextBoxColumn();
            nameCol.Name = ColItemName;
            nameCol.HeaderText = "名前";
            nameCol.Width = 150;

            DataGridViewComboBoxColumn paymentCol = new DataGridViewComboBoxColumn();
            paymentCol.Name = ColPaymentMethod;
            paymentCol.HeaderText = "支払方法";
            paymentCol.Width = 110;
            paymentCol.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
            paymentCol.Items.AddRange(
                AppText.PaymentMethod_Cash,
                AppText.PaymentMethod_CreditCard
            );

            DataGridViewTextBoxColumn amountCol = new DataGridViewTextBoxColumn();
            amountCol.Name = ColAmount;
            amountCol.HeaderText = "金額";
            amountCol.Width = 110;
            amountCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            amountCol.DefaultCellStyle.Format = "N0";

            Grid.Columns.Add(_categoryColumn);
            Grid.Columns.Add(startCol);
            Grid.Columns.Add(endCol);
            Grid.Columns.Add(dayCol);
            Grid.Columns.Add(nameCol);
            Grid.Columns.Add(paymentCol);
            Grid.Columns.Add(amountCol);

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

            AttachNumericOnly(ColDay);
            AttachNumericOnly(ColAmount);

            RefreshCategoryDataSource();
            AttachAmountFormatting("Amount");
        }

        /// <summary>
        /// イベント登録。
        /// </summary>
        protected override void RegisterEvents()
        {
            Grid.RowPostPaint += Grid_RowPostPaint;
            Grid.CellEndEdit += Grid_CellEndEdit;
            Grid.DataError += Grid_DataError;
        }

        #endregion

        #region イベント

        /// <summary>
        /// DataError 処理。
        /// </summary>
        private void Grid_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            if (e.ColumnIndex >= 0 && Grid.Columns[e.ColumnIndex].Name == ColCategory)
            {
                Grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = null;
                e.ThrowException = false;
            }
        }

        /// <summary>
        /// 行番号描画。
        /// </summary>
        private void Grid_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            string no = (e.RowIndex + 1).ToString();
            StringFormat fmt = new StringFormat();
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;

            Rectangle rect = new Rectangle(
                e.RowBounds.Left,
                e.RowBounds.Top,
                Grid.RowHeadersWidth,
                e.RowBounds.Height);

            e.Graphics.DrawString(no, Grid.Font, Brushes.Black, rect, fmt);
        }

        /// <summary>
        /// セル編集終了時の反映。
        /// </summary>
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
            FixedAmountRec rec = row.Tag as FixedAmountRec;
            if (rec == null)
            {
                return;
            }

            string col = Grid.Columns[e.ColumnIndex].Name;

            if (col == ColCategory)
            {
                int cid;
                if (int.TryParse(Convert.ToString(row.Cells[ColCategory].Value), out cid))
                {
                    rec.CategoryId = cid;
                }
            }
            else if (col == ColStartYm)
            {
                string s = Convert.ToString(row.Cells[ColStartYm].Value);
                if (string.IsNullOrWhiteSpace(s))
                {
                    rec.StartYearMonth = 0;
                    return;
                }

                if (!ValidateYmFormat(s))
                {
                    MessageBox.Show("開始年月は yyyyMM 形式で入力してください。", "入力エラー",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    row.Cells[ColStartYm].Value = string.Empty;
                    rec.StartYearMonth = 0;
                    return;
                }

                rec.StartYearMonth = int.Parse(s);
            }
            else if (col == ColEndYm)
            {
                string s = row.Cells[ColEndYm].Value == null
                    ? string.Empty
                    : row.Cells[ColEndYm].Value.ToString();

                if (string.IsNullOrWhiteSpace(s))
                {
                    rec.EndYearMonth = null;
                    return;
                }

                if (!ValidateYmFormat(s))
                {
                    MessageBox.Show("終了年月は yyyyMM 形式で入力してください。", "入力エラー",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    row.Cells[ColEndYm].Value = string.Empty;
                    rec.EndYearMonth = null;
                    return;
                }

                int endYm = int.Parse(s);
                if (rec.StartYearMonth > 0 && endYm < rec.StartYearMonth)
                {
                    MessageBox.Show("終了年月は開始年月以上を指定してください。", "入力エラー",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    row.Cells[ColEndYm].Value = rec.StartYearMonth.ToString();
                    rec.EndYearMonth = rec.StartYearMonth;
                    return;
                }

                rec.EndYearMonth = endYm;
            }
            else if (col == ColDay)
            {
                int day;
                if (!int.TryParse(Convert.ToString(row.Cells[ColDay].Value), out day))
                {
                    MessageBox.Show("日付は 1～31 の数値で入力してください。", "入力エラー",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    row.Cells[ColDay].Value = string.Empty;
                    rec.DayOfMonth = 0;
                    return;
                }

                if (day < 1 || day > 31)
                {
                    MessageBox.Show("日付は 1～31 の範囲で入力してください。", "入力エラー",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    row.Cells[ColDay].Value = string.Empty;
                    rec.DayOfMonth = 0;
                    return;
                }

                rec.DayOfMonth = day;
            }
            else if (col == ColItemName)
            {
                string name = Convert.ToString(row.Cells[ColItemName].Value);
                if (name == null)
                {
                    name = string.Empty;
                }
                rec.ItemName = name;
            }
            else if (col == ColPaymentMethod)
            {
                string payment = Convert.ToString(row.Cells[ColPaymentMethod].Value);
                if (string.IsNullOrEmpty(payment))
                {
                    payment = AppText.PaymentMethod_Cash;
                    row.Cells[ColPaymentMethod].Value = payment;
                }
                rec.PaymentMethod = payment;
            }
            else if (col == ColAmount)
            {
                decimal amt;
                if (!decimal.TryParse(Convert.ToString(row.Cells[ColAmount].Value), out amt))
                {
                    MessageBox.Show("金額が不正です。", "入力エラー",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    row.Cells[ColAmount].Value = string.Empty;
                    rec.Amount = 0;
                    return;
                }

                rec.Amount = amt;
            }
        }

        #endregion

        #region カテゴリ更新処理

        /// <summary>
        /// カテゴリコンボボックスの DataSource を再構築する。
        /// </summary>
        private void RefreshCategoryDataSource()
        {
            if (_categoryColumn == null)
            {
                return;
            }

            List<CategoryRec> list = new List<CategoryRec>();
            BookRec book = AppData.Instance.CurrentBook;

            if (book == null)
            {
                _categoryColumn.DataSource = list;
                return;
            }

            if (_categoryGrid != null)
            {
                List<CategoryRec> editing = _categoryGrid.GetEditingCategoriesCopy();
                foreach (var c in editing)
                {
                    if (c.BookID == book.BookID)
                    {
                        list.Add(c);
                    }
                }
            }
            else
            {
                foreach (var c in AppData.Instance.Categories.Values)
                {
                    if (c.BookID == book.BookID)
                    {
                        list.Add(c);
                    }
                }
            }

            list.Sort((a, b) => a.Name.CompareTo(b.Name));

            _categoryColumn.DisplayMember = "Name";
            _categoryColumn.ValueMember = "Id";
            _categoryColumn.DataSource = list;

            for (int r = 0; r < Grid.Rows.Count; r++)
            {
                var row = Grid.Rows[r];
                var val = row.Cells[ColCategory].Value;
                if (val == null)
                {
                    continue;
                }

                int cid;
                if (!int.TryParse(val.ToString(), out cid))
                {
                    row.Cells[ColCategory].Value = null;
                    continue;
                }

                bool exists = list.Exists(c => c.Id == cid);
                if (!exists)
                {
                    row.Cells[ColCategory].Value = null;
                }
            }

            Grid.Invalidate();
        }

        #endregion

        #region 形式チェック

        /// <summary>
        /// yyyyMM 形式のチェック。
        /// </summary>
        private static bool ValidateYmFormat(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            if (text.Length != 6)
            {
                return false;
            }

            int ym;
            if (!int.TryParse(text, out ym))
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

        #endregion

        #region AppData 読込・反映

        /// <summary>
        /// AppData からデータを読み込み、グリッドへ反映する。
        /// </summary>
        public void LoadFromAppData()
        {
            _fixedAmounts.Clear();
            Grid.Rows.Clear();

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            RefreshCategoryDataSource();

            List<FixedAmountRec> list = new List<FixedAmountRec>();
            for (int i = 0; i < book.FixedAmounts.Count; i++)
            {
                list.Add(book.FixedAmounts[i].Clone());
            }

            _fixedAmounts.AddRange(list);

            OriginalSnapshot = new List<FixedAmountRec>();
            for (int i = 0; i < _fixedAmounts.Count; i++)
            {
                OriginalSnapshot.Add(_fixedAmounts[i].Clone());
            }

            RefreshGrid();
        }

        /// <summary>
        /// グリッドへデータを再描画する。
        /// </summary>
        private void RefreshGrid()
        {
            _isInternalUpdate = true;
            try
            {
                ExecuteBatch(delegate
                {
                    Grid.Rows.Clear();

                    for (int i = 0; i < _fixedAmounts.Count; i++)
                    {
                        FixedAmountRec r = _fixedAmounts[i];

                        int idx = Grid.Rows.Add();
                        DataGridViewRow row = Grid.Rows[idx];

                        row.Tag = r;

                        row.Cells[ColCategory].Value = r.CategoryId;
                        row.Cells[ColStartYm].Value =
                            r.StartYearMonth > 0 ? r.StartYearMonth.ToString() : string.Empty;
                        row.Cells[ColEndYm].Value =
                            r.EndYearMonth.HasValue ? r.EndYearMonth.Value.ToString() : string.Empty;
                        row.Cells[ColDay].Value = r.DayOfMonth > 0 ? r.DayOfMonth.ToString() : string.Empty;
                        row.Cells[ColItemName].Value = r.ItemName;

                        string payment = r.PaymentMethod;
                        if (string.IsNullOrEmpty(payment))
                        {
                            payment = AppText.PaymentMethod_Cash;
                        }
                        row.Cells[ColPaymentMethod].Value = payment;

                        row.Cells[ColAmount].Value = r.Amount;
                    }
                });
            }
            finally
            {
                _isInternalUpdate = false;
            }
        }

        #endregion

        #region 行追加・削除

        /// <summary>
        /// 行を追加する。
        /// </summary>
        public void AddRow()
        {
            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return;
            }

            List<CategoryRec> cats = _categoryColumn.DataSource as List<CategoryRec>;
            if (cats == null || cats.Count == 0)
            {
                MessageBox.Show("先にカテゴリを作成してください。", "確認",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int defaultCategoryId = cats[0].Id;

            int nowYm = DateTime.Now.Year * 100 + DateTime.Now.Month;

            FixedAmountRec rec = new FixedAmountRec();
            rec.Id = GetNewTempId();
            rec.BookID = book.BookID;
            rec.CategoryId = defaultCategoryId;
            rec.StartYearMonth = nowYm;
            rec.EndYearMonth = nowYm;
            rec.DayOfMonth = 1;
            rec.ItemName = string.Empty;
            rec.Amount = 0;
            rec.PaymentMethod = AppText.PaymentMethod_Cash;
            rec.CreatedAt = DateTime.Now;
            rec.UpdatedAt = DateTime.Now;

            _fixedAmounts.Add(rec);

            _isInternalUpdate = true;
            try
            {
                int idx = Grid.Rows.Add();
                DataGridViewRow row = Grid.Rows[idx];
                row.Tag = rec;
                row.Cells[ColCategory].Value = rec.CategoryId;
                row.Cells[ColStartYm].Value = rec.StartYearMonth.ToString();
                row.Cells[ColEndYm].Value =
                    rec.EndYearMonth.HasValue ? rec.EndYearMonth.Value.ToString() : string.Empty;
                row.Cells[ColDay].Value = rec.DayOfMonth.ToString();
                row.Cells[ColItemName].Value = rec.ItemName;
                row.Cells[ColPaymentMethod].Value = rec.PaymentMethod;
                row.Cells[ColAmount].Value = rec.Amount;

                Grid.CurrentCell = row.Cells[ColItemName];
                Grid.BeginEdit(true);
            }
            finally
            {
                _isInternalUpdate = false;
            }
        }

        /// <summary>
        /// 選択行を削除する。
        /// </summary>
        public void DeleteSelected()
        {
            if (Grid.CurrentRow == null)
            {
                return;
            }

            FixedAmountRec rec = Grid.CurrentRow.Tag as FixedAmountRec;
            if (rec == null)
            {
                return;
            }

            _fixedAmounts.Remove(rec);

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

        #region 差分チェック

        /// <summary>
        /// 初期値と比較し、変更があるか判定する。
        /// </summary>
        public bool HasChanged()
        {
            if (_fixedAmounts.Count != OriginalSnapshot.Count)
            {
                return true;
            }

            for (int i = 0; i < _fixedAmounts.Count; i++)
            {
                if (!IsSame(_fixedAmounts[i], OriginalSnapshot[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 2つの固定金額定義が同一か判定する。
        /// </summary>
        private static bool IsSame(FixedAmountRec a, FixedAmountRec b)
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

            if (a.StartYearMonth != b.StartYearMonth)
            {
                return false;
            }

            if (a.EndYearMonth != b.EndYearMonth)
            {
                return false;
            }

            if (a.DayOfMonth != b.DayOfMonth)
            {
                return false;
            }

            if (a.CategoryId != b.CategoryId)
            {
                return false;
            }

            if (a.ItemName != b.ItemName)
            {
                return false;
            }

            if (a.Amount != b.Amount)
            {
                return false;
            }

            if (a.PaymentMethod != b.PaymentMethod)
            {
                return false;
            }

            return true;
        }

        #endregion

        #region ID 生成

        /// <summary>
        /// 新しい一時IDを取得する。
        /// </summary>
        private int GetNewTempId()
        {
            if (_fixedAmounts.Count == 0)
            {
                return -1;
            }

            int min = _fixedAmounts[0].Id;
            for (int i = 1; i < _fixedAmounts.Count; i++)
            {
                if (_fixedAmounts[i].Id < min)
                {
                    min = _fixedAmounts[i].Id;
                }
            }

            if (min >= 0)
            {
                return -1;
            }

            return min - 1;
        }

        #endregion

        #region 保存処理

        /// <summary>
        /// 入力内容を AppData に反映し、対応する取引を再生成する。
        /// </summary>
        /// <param name="errorMessage">エラーメッセージ</param>
        public bool ApplyToAppDataAndRebuildTransactions(out string errorMessage)
        {
            errorMessage = null;

            BookRec book = AppData.Instance.CurrentBook;
            if (book == null)
            {
                return true;
            }

            if (!ValidateAllRows(out errorMessage))
            {
                return false;
            }

            List<FixedAmountRec> oldDefs = new List<FixedAmountRec>();
            foreach (var x in OriginalSnapshot)
            {
                oldDefs.Add(x.Clone());
            }

            List<FixedAmountRec> newDefs = new List<FixedAmountRec>();
            foreach (var x in _fixedAmounts)
            {
                newDefs.Add(x.Clone());
            }

            book.FixedAmounts.Clear();
            foreach (var r in newDefs)
            {
                book.FixedAmounts.Add(r.Clone());
            }

            book.RebuildFixedAmountTransactions(oldDefs, newDefs);

            return true;
        }

        #endregion

        #region 入力検証

        /// <summary>
        /// 全行を検証する。
        /// </summary>
        /// <param name="errorMessage">エラーメッセージ</param>
        public bool ValidateAllRows(out string errorMessage)
        {
            errorMessage = null;

            foreach (DataGridViewRow row in Grid.Rows)
            {
                int rowNo = row.Index + 1;

                string cat = Convert.ToString(row.Cells[ColCategory].Value);
                string start = Convert.ToString(row.Cells[ColStartYm].Value);
                string end = Convert.ToString(row.Cells[ColEndYm].Value);
                string dayText = Convert.ToString(row.Cells[ColDay].Value);
                string name = Convert.ToString(row.Cells[ColItemName].Value);
                string amount = Convert.ToString(row.Cells[ColAmount].Value);
                string payment = Convert.ToString(row.Cells[ColPaymentMethod].Value);

                if (string.IsNullOrWhiteSpace(cat))
                {
                    errorMessage = string.Format("カテゴリが未選択です。\n固定金額タブ 行: {0}", rowNo);
                    return false;
                }

                int categoryId;
                if (!int.TryParse(cat, out categoryId))
                {
                    errorMessage = string.Format("カテゴリが不正です。\n固定金額タブ 行: {0}", rowNo);
                    return false;
                }

                if (string.IsNullOrWhiteSpace(start) || !ValidateYmFormat(start))
                {
                    errorMessage = string.Format("開始年月が不正です (yyyyMM)。\n固定金額タブ 行: {0}", rowNo);
                    return false;
                }

                int startYm = int.Parse(start);

                int endYm;
                if (string.IsNullOrWhiteSpace(end))
                {
                    endYm = startYm;
                }
                else
                {
                    if (!ValidateYmFormat(end))
                    {
                        errorMessage = string.Format("終了年月が不正です (yyyyMM)。\n固定金額タブ 行: {0}", rowNo);
                        return false;
                    }

                    endYm = int.Parse(end);
                    if (endYm < startYm)
                    {
                        errorMessage = string.Format("終了年月は開始年月以上を指定してください。\n固定金額タブ 行: {0}", rowNo);
                        return false;
                    }
                }

                int day;
                if (!int.TryParse(dayText, out day) || day < 1 || day > 31)
                {
                    errorMessage = string.Format("日付は 1～31 の数値で入力してください。\n固定金額タブ 行: {0}", rowNo);
                    return false;
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    errorMessage = string.Format("名前が未入力です。\n固定金額タブ 行: {0}", rowNo);
                    return false;
                }

                decimal amt;
                if (!decimal.TryParse(amount, out amt))
                {
                    errorMessage = string.Format("金額が不正です。\n固定金額タブ 行: {0}", rowNo);
                    return false;
                }

                CategoryRec catRec;
                if (AppData.Instance.Categories.TryGetValue(categoryId, out catRec))
                {
                    string normalizedPayment = payment;
                    if (string.IsNullOrEmpty(normalizedPayment))
                    {
                        normalizedPayment = AppText.PaymentMethod_Cash;
                    }

                    if (catRec.Type == TransactionRec.TransactionType.Income &&
                        normalizedPayment == AppText.PaymentMethod_CreditCard)
                    {
                        errorMessage = string.Format(
                            "収入カテゴリの固定金額では、支払方法にクレジットカードを指定できません。\n固定金額タブ 行: {0}",
                            rowNo);
                        return false;
                    }
                }

                int ym = startYm;
                while (ym <= endYm)
                {
                    int year = ym / 100;
                    int month = ym % 100;

                    int days = DateTime.DaysInMonth(year, month);
                    if (day > days)
                    {
                        errorMessage = string.Format(
                            "指定された期間内に存在しない日付が含まれています。\n" +
                            "例: {0}年{1}月 には {2}日 が存在しません。\n固定金額タブ 行: {3}",
                            year, month, day, rowNo);
                        return false;
                    }

                    ym = AddMonth(ym, 1);
                }
            }

            return true;
        }

        /// <summary>
        /// yyyyMM 表記の年月に対して加算した年月を返す。
        /// </summary>
        private static int AddMonth(int yearMonth, int add)
        {
            int year = yearMonth / 100;
            int month = yearMonth % 100;

            month += add;
            while (month > 12)
            {
                month -= 12;
                year++;
            }

            while (month < 1)
            {
                month += 12;
                year--;
            }

            return year * 100 + month;
        }

        #endregion
    }
}