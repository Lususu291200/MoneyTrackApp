using MoneyTrack.AppResources;
using MoneyTrack.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MoneyTrackApp.Controls
{
    /// <summary>
    /// 収入管理用のグリッド。
    /// 収入データのみを表示・編集し AppData の TransactionRec を更新する。
    /// 保存はフォーム側 (IncomeForm) で DataManager.SaveAll を呼び出す。
    /// </summary>
    public sealed class IncomeGrid : BaseGridControl
    {
        /// <summary>現在のブックを取得する。</summary>
        private BookRec CurrentBook
        {
            get { return AppData.Instance.CurrentBook; }
        }

        /// <summary>
        /// 外部から内部 DataGridView へアクセスするためのラッパープロパティ。
        /// </summary>
        public DataGridView DataGridView
        {
            get { return this.Grid; }
        }

        // 初期化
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

        // 列定義
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            DataGridViewCalendarColumn dateCol = new DataGridViewCalendarColumn();
            dateCol.Name = nameof(TransactionRec.Date);
            dateCol.HeaderText = "日付";
            dateCol.Width = 110;
            dateCol.DefaultCellStyle = new DataGridViewCellStyle();
            dateCol.DefaultCellStyle.Format = "yyyy-MM-dd";
            dateCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            Grid.Columns.Add(dateCol);

            DataGridViewTextBoxColumn nameCol = new DataGridViewTextBoxColumn();
            nameCol.Name = nameof(TransactionRec.ItemName);
            nameCol.HeaderText = "名前";
            nameCol.Width = 200;
            Grid.Columns.Add(nameCol);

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

            DataGridViewTextBoxColumn amountCol = new DataGridViewTextBoxColumn();
            amountCol.Name = nameof(TransactionRec.Amount);
            amountCol.HeaderText = "金額";
            amountCol.Width = 120;
            amountCol.DefaultCellStyle = new DataGridViewCellStyle();
            amountCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            amountCol.DefaultCellStyle.Format = "N0";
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

            AttachNumericOnly(nameof(TransactionRec.Amount));
            AttachAmountFormatting(nameof(TransactionRec.Amount));
        }

        /// <summary>
        /// 現在のブックに紐づく収入カテゴリ一覧を構築する。
        /// </summary>
        private List<CategoryRec> BuildIncomeCategoryList()
        {
            List<CategoryRec> list = new List<CategoryRec>();
            BookRec book = CurrentBook;
            if (book == null) return list;

            foreach (CategoryRec c in AppData.Instance.Categories.Values)
            {
                if (c.BookID == book.BookID &&
                    c.Type == TransactionRec.TransactionType.Income)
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
            Grid.CellEndEdit += Grid_CellEndEdit;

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
            if (e.RowIndex < 0) return;

            DataGridViewRow row = Grid.Rows[e.RowIndex];
            TransactionRec rec = ReadRow(row);
            if (rec == null) return;

            SaveIncomeToAppData(rec);

            row.Tag = rec;
        }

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

            bool found = false;
            int defaultCategoryId = 0;

            foreach (CategoryRec c in AppData.Instance.Categories.Values)
            {
                if (c.BookID == book.BookID &&
                    c.Type == TransactionRec.TransactionType.Income)
                {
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
            }

            if (!found)
            {
                MessageBox.Show(
                    "収入カテゴリが未作成のため追加できません。\n先にカテゴリを作成してください。",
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

                SaveIncomeToAppData(rec);

                int index = Grid.Rows.Add(
                    rec.Date.ToString("yyyy-MM-dd"),
                    rec.ItemName,
                    rec.CategoryId,
                    rec.Amount);

                DataGridViewRow row = Grid.Rows[index];
                row.Tag = rec;

                Grid.CurrentCell = row.Cells[nameof(TransactionRec.ItemName)];
                Grid.BeginEdit(true);
            });
        }

        /// <summary>
        /// AppData から当月の収入を読み込み表示する。
        /// </summary>
        public void LoadFromAppData()
        {
            BookRec book = CurrentBook;
            if (book == null) return;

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

                List<TransactionRec> list = new List<TransactionRec>();
                for (int i = 0; i < month.Transactions.Count; i++)
                {
                    TransactionRec t = month.Transactions[i];
                    if (!t.IsDeleted &&
                        t.Type == TransactionRec.TransactionType.Income)
                    {
                        list.Add(t);
                    }
                }

                list.Sort(delegate (TransactionRec a, TransactionRec b)
                {
                    return a.Date.CompareTo(b.Date);
                });

                DataGridViewComboBoxColumn catCol =
                    Grid.Columns[nameof(TransactionRec.CategoryId)] as DataGridViewComboBoxColumn;

                List<CategoryRec> catList = catCol.DataSource as List<CategoryRec>;
                HashSet<int> validIds = new HashSet<int>();
                if (catList != null)
                {
                    for (int i = 0; i < catList.Count; i++)
                    {
                        validIds.Add(catList[i].Id);
                    }
                }

                for (int i = 0; i < list.Count; i++)
                {
                    TransactionRec t = list[i];
                    int catId = t.CategoryId.HasValue ? t.CategoryId.Value : 0;

                    if (!validIds.Contains(catId) && validIds.Count > 0)
                    {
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

        /// <summary>
        /// 収入レコードの内容を AppData に反映する。
        /// </summary>
        private void SaveIncomeToAppData(TransactionRec rec)
        {
            BookRec book = CurrentBook;
            if (book == null) return;

            int newYm = rec.Date.Year * 100 + rec.Date.Month;

            int oldYm = 0;
            MonthRec oldMonth = null;
            TransactionRec oldRec = null;

            foreach (MonthRec m in book.GetAllMonths())
            {
                for (int i = 0; i < m.Transactions.Count; i++)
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
                if (oldMonth != null) break;
            }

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

            if (oldYm == newYm)
            {
                TransactionRec t = oldRec;
                t.Date = rec.Date;
                t.ItemName = rec.ItemName;
                t.CategoryId = rec.CategoryId;
                t.Amount = rec.Amount;
                t.Type = TransactionRec.TransactionType.Income;
                t.PaymentMethod = AppText.PaymentMethod_Cash;

                if (t.Id > 0)
                {
                    t.IsEdited = true;
                    t.UpdatedAt = DateTime.Now;
                }

                rec.CreatedAt = t.CreatedAt;
                rec.UpdatedAt = t.UpdatedAt;
                rec.IsEdited = t.IsEdited;
                rec.IsDeleted = t.IsDeleted;
                return;
            }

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
        /// 指定収入レコードを削除フラグにする。
        /// 固定金額由来の収入は削除不可。
        /// </summary>
        public bool DeleteIncomeFromAppData(TransactionRec rec)
        {
            BookRec book = CurrentBook;
            if (book == null) return false;

            if (rec.IsFromFixedAmount)
            {
                MessageBox.Show(
                    "この収入は固定金額から自動生成されているため削除できません。\n" +
                    "設定画面の固定金額タブから変更してください。",
                    "削除不可",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return false;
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

        /// <summary>
        /// 行番号を描画する処理。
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

            e.Graphics.DrawString(
                number,
                Grid.Font,
                SystemBrushes.ControlText,
                bounds,
                format);
        }

        /// <summary>
        /// DataGridViewRow から TransactionRec を生成する。
        /// </summary>
        private static TransactionRec ReadRow(DataGridViewRow row)
        {
            TransactionRec original = row.Tag as TransactionRec;
            if (original == null)
            {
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
            if (!DateTime.TryParse(Convert.ToString(row.Cells[nameof(TransactionRec.Date)].Value), out date))
            {
                date = DateTime.Today;
            }
            rec.Date = date;

            string name = Convert.ToString(row.Cells[nameof(TransactionRec.ItemName)].Value);
            rec.ItemName = name ?? string.Empty;

            object raw = row.Cells[nameof(TransactionRec.CategoryId)].Value;
            int catId;
            if (raw == null || raw == DBNull.Value || !int.TryParse(raw.ToString(), out catId))
            {
                catId = 0;
            }
            rec.CategoryId = catId;

            decimal amount;
            if (!decimal.TryParse(Convert.ToString(row.Cells[nameof(TransactionRec.Amount)].Value), out amount))
            {
                amount = 0;
            }
            rec.Amount = amount;

            rec.Type = TransactionRec.TransactionType.Income;
            rec.PaymentMethod = AppText.PaymentMethod_Cash;

            return rec;
        }
    }
}