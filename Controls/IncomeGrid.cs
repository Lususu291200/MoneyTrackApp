using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MoneyTrack.AppResources;
using MoneyTrack.Models;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// 収入管理用のグリッド。
    /// 収入データのみを表示・編集し、AppData の TransactionRec を更新する。
    /// 保存はフォーム側(IncomeForm)で DataManager.SaveAll を呼び出す。
    /// </summary>
    public sealed class IncomeGrid : BaseGridControl
    {
        /// <summary>現在のブック</summary>
        private BookRec CurrentBook
        {
            get { return AppData.Instance.CurrentBook; }
        }

        /// <summary>
        /// 外部から DataGridView にアクセスするためのラッパープロパティ。
        /// </summary>
        public DataGridView DataGridView
        {
            get { return this.Grid; }
        }

        // ============================================================
        // 初期化
        // ============================================================
        protected override void InitializeGrid()
        {
            Grid.Dock = DockStyle.Fill;
            Grid.AllowUserToAddRows = false;
            Grid.RowHeadersVisible = true;
            Grid.BackgroundColor = Color.White;
            Grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            Grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            Grid.AllowUserToResizeColumns = true;

            Grid.EnableHeadersVisualStyles = false;
            Grid.ColumnHeadersHeight = 28;
            Grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            Grid.RowHeadersWidth = 40;

            Grid.RowPostPaint += Grid_RowPostPaint;
        }

        // ============================================================
        // 列定義
        // ============================================================
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            // --- 日付 ---
            DataGridViewCalendarColumn dateCol = new DataGridViewCalendarColumn();
            dateCol.Name = nameof(TransactionRec.Date);
            dateCol.HeaderText = "日付";
            dateCol.Width = 110;
            dateCol.DefaultCellStyle = new DataGridViewCellStyle();
            dateCol.DefaultCellStyle.Format = "yyyy-MM-dd";
            dateCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            Grid.Columns.Add(dateCol);

            // --- 名前 ---
            DataGridViewTextBoxColumn nameCol = new DataGridViewTextBoxColumn();
            nameCol.Name = nameof(TransactionRec.ItemName);
            nameCol.HeaderText = "名前";
            nameCol.Width = 200;
            Grid.Columns.Add(nameCol);

            // --- カテゴリ（収入のみ）---
            DataGridViewComboBoxColumn categoryCol = new DataGridViewComboBoxColumn();
            categoryCol.Name = nameof(TransactionRec.CategoryId);
            categoryCol.HeaderText = "カテゴリ";
            categoryCol.Width = 140;
            categoryCol.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;

            List<CategoryRec> catList = BuildIncomeCategoryList();
            categoryCol.DataSource = catList;
            categoryCol.DisplayMember = "Name";
            categoryCol.ValueMember = "Id";

            Grid.Columns.Add(categoryCol);

            // --- 金額 ---
            DataGridViewTextBoxColumn amountCol = new DataGridViewTextBoxColumn();
            amountCol.Name = nameof(TransactionRec.Amount);
            amountCol.HeaderText = "金額";
            amountCol.Width = 120;
            amountCol.DefaultCellStyle = new DataGridViewCellStyle();
            amountCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            amountCol.DefaultCellStyle.Format = "N0";
            Grid.Columns.Add(amountCol);

            // --- ヘッダ書式 ---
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

            // 金額列は数字のみ許可
            AttachNumericOnly(nameof(TransactionRec.Amount));
            AttachAmountFormatting(nameof(TransactionRec.Amount));
        }

        /// <summary>
        /// 現在のブックに紐づく「収入カテゴリ」一覧を作成する。
        /// </summary>
        private List<CategoryRec> BuildIncomeCategoryList()
        {
            List<CategoryRec> list = new List<CategoryRec>();

            BookRec book = CurrentBook;
            if (book == null)
            {
                return list;
            }

            foreach (CategoryRec c in AppData.Instance.Categories.Values)
            {
                if (c.BookID != book.BookID)
                {
                    continue;
                }

                if (c.Type == TransactionRec.TransactionType.Income)
                {
                    list.Add(c);
                }
            }

            list.Sort(delegate (CategoryRec a, CategoryRec b)
            {
                return a.Id.CompareTo(b.Id);
            });

            return list;
        }

        protected override void RegisterEvents()
        {
            // セル編集終了時に AppData へ反映
            Grid.CellEndEdit += Grid_CellEndEdit;

            // コンボボックス列の変更を確定
            Grid.CurrentCellDirtyStateChanged += delegate
            {
                if (Grid.IsCurrentCellDirty)
                {
                    Grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };

            Grid.CellFormatting += Grid_CellFormatting;
        }

        private void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = Grid.Rows[e.RowIndex];
            if (row.Tag is TransactionRec rec && rec.IsFromFixedAmount)
            {
                e.CellStyle.BackColor = Color.LightYellow;
                e.CellStyle.ForeColor = Color.Black;
            }
        }

        private void Grid_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow row = Grid.Rows[e.RowIndex];
            TransactionRec rec = ReadRow(row);
            if (rec == null)
            {
                return;
            }

            // AppData へ保存
            SaveIncomeToAppData(rec);

            // Tag を更新（最新状態を保持）
            row.Tag = rec;
        }

        // ============================================================
        // 行追加
        // ============================================================
        /// <summary>
        /// 新しい収入行を追加する。
        /// </summary>
        public void AddIncomeRow()
        {
            BookRec book = CurrentBook;
            if (book == null)
            {
                MessageBox.Show("ブックが選択されていません。", "確認",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // デフォルトカテゴリ（当該ブックの収入カテゴリ最小ID）
            bool found = false;
            int defaultCategoryId = 0;

            foreach (CategoryRec c in AppData.Instance.Categories.Values)
            {
                if (c.BookID != book.BookID)
                {
                    continue;
                }

                if (c.Type != TransactionRec.TransactionType.Income)
                {
                    continue;
                }

                if (!found)
                {
                    defaultCategoryId = c.Id;
                    found = true;
                }
                else if (c.Id < defaultCategoryId)
                {
                    defaultCategoryId = c.Id;
                }
            }

            if (!found)
            {
                MessageBox.Show(
                    "収入カテゴリが未作成のため、収入を追加できません。\n先にカテゴリを作成してください。",
                    "確認",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            ExecuteBatch(delegate
            {
                DateTime month = AppState.Instance.CurrentMonth;
                DateTime firstDay = new DateTime(month.Year, month.Month, 1);

                TransactionRec rec = new TransactionRec();
                rec.BookID = book.BookID;
                rec.Date = firstDay;
                rec.ItemName = string.Empty;
                rec.CategoryId = defaultCategoryId;
                rec.Amount = 0;
                rec.Type = TransactionRec.TransactionType.Income;
                rec.PaymentMethod = AppText.PaymentMethod_Cash;

                // AppData に追加（ID 発番など）
                SaveIncomeToAppData(rec);

                int rowIndex = Grid.Rows.Add(
                    rec.Date.ToString("yyyy-MM-dd"),
                    rec.ItemName,
                    rec.CategoryId,
                    rec.Amount);

                DataGridViewRow row = Grid.Rows[rowIndex];
                row.Tag = rec;

                Grid.CurrentCell = row.Cells[nameof(TransactionRec.ItemName)];
                Grid.BeginEdit(true);
            });
        }

        // ============================================================
        // 読み込み
        // ============================================================
        /// <summary>
        /// AppData から当月の収入データを読み込みグリッドに表示する。
        /// </summary>
        public void LoadFromAppData()
        {
            BookRec book = CurrentBook;
            if (book == null)
            {
                return;
            }

            // 編集中セルがあれば確定
            if (Grid.IsCurrentCellInEditMode)
            {
                Grid.EndEdit();
            }

            ExecuteBatch(delegate
            {
                Grid.Rows.Clear();

                DateTime current = AppState.Instance.CurrentMonth;
                int ym = current.Year * 100 + current.Month;

                MonthRec month = book.GetOrLoadMonth(ym);

                // 収入のみ取得
                List<TransactionRec> list = new List<TransactionRec>();
                int i;
                for (i = 0; i < month.Transactions.Count; i++)
                {
                    TransactionRec t = month.Transactions[i];
                    if (t.IsDeleted)
                    {
                        continue;
                    }

                    if (t.Type == TransactionRec.TransactionType.Income)
                    {
                        list.Add(t);
                    }
                }

                list.Sort(delegate (TransactionRec a, TransactionRec b)
                {
                    return a.Date.CompareTo(b.Date);
                });

                // 有効なカテゴリID一覧
                DataGridViewComboBoxColumn catCol =
                    Grid.Columns[nameof(TransactionRec.CategoryId)] as DataGridViewComboBoxColumn;

                List<CategoryRec> catList = catCol.DataSource as List<CategoryRec>;
                System.Collections.Generic.HashSet<int> validIds = new System.Collections.Generic.HashSet<int>();
                if (catList != null)
                {
                    for (i = 0; i < catList.Count; i++)
                    {
                        validIds.Add(catList[i].Id);
                    }
                }

                // 行追加
                for (i = 0; i < list.Count; i++)
                {
                    TransactionRec t = list[i];

                    int catId = t.CategoryId.HasValue ? t.CategoryId.Value : 0;
                    if (!validIds.Contains(catId) && validIds.Count > 0)
                    {
                        // 存在しないカテゴリの場合は先頭カテゴリを設定
                        foreach (int id in validIds)
                        {
                            catId = id;
                            break;
                        }
                        t.CategoryId = catId;
                        t.IsEdited = true;
                    }

                    int rowIndex = Grid.Rows.Add(
                        t.Date.ToString("yyyy-MM-dd"),
                        t.ItemName,
                        catId,
                        t.Amount);

                    Grid.Rows[rowIndex].Tag = t;

                    DataGridViewRow row = Grid.Rows[rowIndex];
                    row.Tag = t;

                    if (t.IsFromFixedAmount)
                    {
                        row.ReadOnly = true;
                        row.DefaultCellStyle.BackColor = Color.LightGray;
                        row.DefaultCellStyle.ForeColor = Color.DarkGray;
                    }
                }
            });
        }

        // ============================================================
        // AppData 操作
        // ============================================================
        /// <summary>
        /// 行の内容を AppData の TransactionRec に反映する。
        /// </summary>
        private void SaveIncomeToAppData(TransactionRec rec)
        {
            BookRec book = CurrentBook;
            if (book == null)
            {
                return;
            }

            int newYm = rec.Date.Year * 100 + rec.Date.Month;

            // 既存の月とレコードを探す
            int oldYm = 0;
            MonthRec oldMonth = null;
            TransactionRec oldRec = null;

            foreach (MonthRec m in book.GetAllMonths())
            {
                int i;
                for (i = 0; i < m.Transactions.Count; i++)
                {
                    TransactionRec t = m.Transactions[i];
                    if (t.Id == rec.Id && rec.Id != 0)
                    {
                        oldYm = m.YearMonth;
                        oldMonth = m;
                        oldRec = t;
                        break;
                    }
                }

                if (oldMonth != null)
                {
                    break;
                }
            }

            // 新規（まだどの月にも属していない）
            if (oldMonth == null)
            {
                MonthRec newMonth = book.GetOrLoadMonth(newYm);

                if (rec.Id == 0)
                {
                    rec.Id = book.GenerateNewTemporaryTransactionID();
                }

                rec.Type = TransactionRec.TransactionType.Income;
                rec.PaymentMethod = AppText.PaymentMethod_Cash;

                newMonth.Transactions.Add(rec);
                return;
            }

            // 月が同じ場合は内容だけ更新
            if (oldYm == newYm)
            {
                TransactionRec target = oldRec;

                target.Date = rec.Date;
                target.ItemName = rec.ItemName;
                target.CategoryId = rec.CategoryId;
                target.Amount = rec.Amount;
                target.Type = TransactionRec.TransactionType.Income;
                target.PaymentMethod = AppText.PaymentMethod_Cash;

                if (target.Id > 0)
                {
                    target.IsEdited = true;
                    target.UpdatedAt = DateTime.Now;
                }

                // 呼び出し側にも最新参照を返しておく
                rec.CreatedAt = target.CreatedAt;
                rec.UpdatedAt = target.UpdatedAt;
                rec.IsEdited = target.IsEdited;
                rec.IsDeleted = target.IsDeleted;

                return;
            }

            // 月が変更された場合 → 月移動
            oldMonth.Transactions.Remove(oldRec);

            MonthRec newMonth2 = book.GetOrLoadMonth(newYm);

            TransactionRec move = oldRec;
            move.Date = rec.Date;
            move.ItemName = rec.ItemName;
            move.CategoryId = rec.CategoryId;
            move.Amount = rec.Amount;
            move.Type = TransactionRec.TransactionType.Income;
            move.PaymentMethod = AppText.PaymentMethod_Cash;
            move.IsEdited = true;
            move.UpdatedAt = DateTime.Now;

            newMonth2.Transactions.Add(move);

            rec.CreatedAt = move.CreatedAt;
            rec.UpdatedAt = move.UpdatedAt;
            rec.IsEdited = move.IsEdited;
            rec.IsDeleted = move.IsDeleted;
        }

        /// <summary>
        /// 指定した収入レコードを削除できるかどうかを判定し、
        /// 削除フラグを設定する。削除できない場合は false を返す。
        /// </summary>
        public bool DeleteIncomeFromAppData(TransactionRec rec)
        {
            BookRec book = CurrentBook;
            if (book == null)
            {
                return false;
            }

            // 固定金額から生成された収入は削除不可
            if (rec.IsFromFixedAmount)
            {
                MessageBox.Show(
                    "この収入は固定金額から自動生成されているため削除できません。\n" +
                    "設定画面の「固定金額」タブから変更してください。",
                    "削除不可",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return false;   // ★★★ここ重要★★★
            }

            int ym = rec.Date.Year * 100 + rec.Date.Month;
            MonthRec month = book.GetOrLoadMonth(ym);

            for (int i = 0; i < month.Transactions.Count; i++)
            {
                TransactionRec t = month.Transactions[i];
                if (t.Id == rec.Id)
                {
                    t.IsDeleted = true;
                    t.UpdatedAt = DateTime.Now;
                    return true;
                }
            }

            return false;
        }

        // ============================================================
        // 行番号描画
        // ============================================================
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

            e.Graphics.DrawString(
                number,
                Grid.Font,
                SystemBrushes.ControlText,
                bounds,
                format);
        }

        // ============================================================
        // グリッド → TransactionRec
        // ============================================================
        private static TransactionRec ReadRow(DataGridViewRow row)
        {
            TransactionRec original = row.Tag as TransactionRec;
            if (original == null)
            {
                // 新規行の場合 Tag がまだ設定されていないこともあるので、
                // 最低限の情報だけ持つレコードを作成する。
                original = new TransactionRec();
            }

            TransactionRec rec = new TransactionRec();
            rec.Id = original.Id;
            rec.BookID = original.BookID;
            rec.CreatedAt = original.CreatedAt;
            rec.UpdatedAt = original.UpdatedAt;
            rec.IsEdited = original.IsEdited;
            rec.IsDeleted = original.IsDeleted;

            DateTime date;
            if (!DateTime.TryParse(
                Convert.ToString(row.Cells[nameof(TransactionRec.Date)].Value),
                out date))
            {
                date = DateTime.Today;
            }
            rec.Date = date;

            string name = Convert.ToString(row.Cells[nameof(TransactionRec.ItemName)].Value);
            if (name == null) name = string.Empty;
            rec.ItemName = name;

            // カテゴリ
            object raw = row.Cells[nameof(TransactionRec.CategoryId)].Value;
            int catId;
            if (raw == null || raw == DBNull.Value || !int.TryParse(raw.ToString(), out catId))
            {
                catId = 0;
            }
            rec.CategoryId = catId;

            // 金額
            decimal amount;
            if (!decimal.TryParse(
                Convert.ToString(row.Cells[nameof(TransactionRec.Amount)].Value),
                out amount))
            {
                amount = 0;
            }
            rec.Amount = amount;

            // 収入固定
            rec.Type = TransactionRec.TransactionType.Income;
            rec.PaymentMethod = AppText.PaymentMethod_Cash;

            return rec;
        }
    }
}