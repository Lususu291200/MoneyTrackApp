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
    /// 家計用の取引グリッド。
    /// 編集内容は AppData 側に即時反映し、DB 保存は別処理で行う。
    /// ShowAll でも 1ヶ月表示でも整合性が崩れないようにする。
    /// </summary>
    public sealed class TransactionGrid : BaseGridControl
    {
        public event EventHandler<TransactionRowEventArgs> RowEdited;

        private BookRec CurrentBook
        {
            get { return AppData.Instance.CurrentBook; }
        }

        private bool IsDisplayAllMonth
        {
            get { return AppState.Instance.IsDisplayAllMonth; }
        }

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
            Grid.ColumnHeadersHeight = 30;
            Grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            Grid.RowHeadersWidth = 48;

            Grid.CellPainting += DrawRowHeaderNumber;

            Grid.MultiSelect = false;
            Grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        }

        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            DataGridViewCalendarColumn dateCol = new DataGridViewCalendarColumn();
            dateCol.Name = nameof(TransactionRec.Date);
            dateCol.HeaderText = AppText.Column_Date;
            dateCol.Width = 107;
            dateCol.DefaultCellStyle = new DataGridViewCellStyle();
            dateCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dateCol.DefaultCellStyle.Format = "yyyy-MM-dd";
            Grid.Columns.Add(dateCol);

            DataGridViewTextBoxColumn itemCol = new DataGridViewTextBoxColumn();
            itemCol.Name = nameof(TransactionRec.ItemName);
            itemCol.HeaderText = AppText.Column_ItemName;
            itemCol.Width = 270;
            Grid.Columns.Add(itemCol);

            List<CategoryRec> categoryList = BuildExpenseCategoryList();
            DataGridViewComboBoxColumn categoryCol = new DataGridViewComboBoxColumn();
            categoryCol.Name = nameof(TransactionRec.CategoryId);
            categoryCol.HeaderText = AppText.Column_Category;
            categoryCol.Width = 120;
            categoryCol.DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton;
            categoryCol.DataSource = categoryList;
            categoryCol.DisplayMember = nameof(CategoryRec.Name);
            categoryCol.ValueMember = nameof(CategoryRec.Id);
            categoryCol.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
            Grid.Columns.Add(categoryCol);

            DataGridViewComboBoxColumn colPayment = new DataGridViewComboBoxColumn();
            colPayment.Name = nameof(TransactionRec.PaymentMethod);
            colPayment.HeaderText = AppText.Column_PaymentMethod;
            colPayment.Width = 109;
            colPayment.DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton;
            colPayment.Items.AddRange(AppText.PaymentMethod_Cash, AppText.PaymentMethod_CreditCard);
            colPayment.DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing;
            Grid.Columns.Add(colPayment);

            DataGridViewTextBoxColumn amountCol = new DataGridViewTextBoxColumn();
            amountCol.Name = nameof(TransactionRec.Amount);
            amountCol.HeaderText = AppText.Column_Amount;
            amountCol.Width = 130;
            amountCol.DefaultCellStyle = new DataGridViewCellStyle();
            amountCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            amountCol.DefaultCellStyle.Format = "N0";
            Grid.Columns.Add(amountCol);

            Font headerFont = new Font("MS Gothic", 9, FontStyle.Bold);
            foreach (DataGridViewColumn col in Grid.Columns)
            {
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.ForeColor = Color.Black;
                col.HeaderCell.Style.BackColor = Color.LightGray;
                col.HeaderCell.Style.Font = headerFont;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            AttachNumericOnly(nameof(TransactionRec.Amount));
            AttachAmountFormatting(nameof(TransactionRec.Amount));
        }

        private static List<CategoryRec> BuildExpenseCategoryList()
        {
            List<CategoryRec> list = new List<CategoryRec>();

            foreach (CategoryRec c in AppData.Instance.Categories.Values)
            {
                if (c.Type == TransactionRec.TransactionType.Expense)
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
            Grid.CurrentCellDirtyStateChanged += delegate
            {
                if (Grid.IsCurrentCellDirty)
                {
                    Grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };

            Grid.CellEndEdit += delegate
            {
                CommitCurrentRow();
            };

            Grid.CellValidating += delegate
            {
                if (Grid.IsCurrentCellInEditMode)
                {
                    Grid.EndEdit();
                }
            };

            Grid.KeyDown += Grid_KeyDown;

            Grid.CellEndEdit += (s, e2) =>
            {
                CommitCurrentRow();
            };

            Grid.CurrentCellDirtyStateChanged += (s, e2) =>
            {
                if (Grid.IsCurrentCellDirty)
                    Grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            Grid.CellValidating += (s, e2) =>
            {
                Grid.EndEdit();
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

        private void Grid_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                DeleteCurrentRowWithConfirm();
            }
        }

        public void RefreshCategoryColumn()
        {
            DataGridViewComboBoxColumn col =
                Grid.Columns[nameof(TransactionRec.CategoryId)] as DataGridViewComboBoxColumn;
            if (col == null)
            {
                return;
            }

            col.DataSource = BuildExpenseCategoryList();
            col.DisplayMember = nameof(CategoryRec.Name);
            col.ValueMember = nameof(CategoryRec.Id);
            Grid.Refresh();
        }

        public void AddNewRow()
        {
            if (CurrentBook == null)
            {
                return;
            }

            bool found = false;
            int defaultCategoryId = 0;

            foreach (CategoryRec c in AppData.Instance.Categories.Values)
            {
                if (c.BookID != CurrentBook.BookID)
                {
                    continue;
                }

                if (c.Type != TransactionRec.TransactionType.Expense)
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
                MessageBox.Show("支出カテゴリが未作成のため追加できません。", "確認",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ExecuteBatch(delegate
            {
                DateTime month = AppState.Instance.CurrentMonth;
                DateTime firstDay = new DateTime(month.Year, month.Month, 1);

                TransactionRec rec = new TransactionRec();
                rec.BookID = CurrentBook.BookID;
                rec.Date = firstDay;
                rec.ItemName = string.Empty;
                rec.CategoryId = defaultCategoryId;
                rec.PaymentMethod = AppText.PaymentMethod_Cash;
                rec.Amount = 0;
                rec.Type = TransactionRec.TransactionType.Expense;

                SaveTransactionToAppData(rec);

                int idx = Grid.Rows.Add(
                    rec.Date.ToString("yyyy-MM-dd"),
                    rec.ItemName,
                    rec.CategoryId,
                    rec.PaymentMethod,
                    rec.Amount);

                Grid.Rows[idx].Tag = rec;
                Grid.CurrentCell = Grid.Rows[idx].Cells[nameof(TransactionRec.ItemName)];
                Grid.BeginEdit(true);
            });
        }

        public void LoadFromAppData()
        {
            if (CurrentBook == null)
            {
                return;
            }

            if (Grid.IsCurrentCellInEditMode)
            {
                Grid.EndEdit();
            }

            ExecuteBatch(delegate
            {
                Grid.Rows.Clear();

                IEnumerable<TransactionRec> list;

                if (IsDisplayAllMonth)
                {
                    list = CurrentBook
                        .GetAllMonths()
                        .SelectMany(m => m.Transactions)
                        .Where(t => !t.IsDeleted &&
                                    t.Type == TransactionRec.TransactionType.Expense);
                }
                else
                {
                    int ym = AppState.Instance.CurrentMonth.Year * 100 + AppState.Instance.CurrentMonth.Month;
                    list = CurrentBook
                        .GetOrLoadMonth(ym)
                        .Transactions
                        .Where(t => !t.IsDeleted &&
                                    t.Type == TransactionRec.TransactionType.Expense);
                }

                DataGridViewComboBoxColumn categoryCol =
                    (DataGridViewComboBoxColumn)Grid.Columns[nameof(TransactionRec.CategoryId)];

                HashSet<int> validIds = new HashSet<int>();
                foreach (CategoryRec c in (IEnumerable<CategoryRec>)categoryCol.DataSource)
                {
                    validIds.Add(c.Id);
                }

                foreach (TransactionRec t in list.OrderBy(x => x.Date))
                {
                    int catId = t.CategoryId.HasValue ? t.CategoryId.Value : 0;

                    if (!validIds.Contains(catId))
                    {
                        t.CategoryId = 0;
                        t.IsEdited = true;
                        t.UpdatedAt = DateTime.Now;
                        catId = 0;
                    }

                    int idx = Grid.Rows.Add(
                        t.Date.ToString("yyyy-MM-dd"),
                        t.ItemName,
                        catId,
                        t.PaymentMethod,
                        t.Amount);

                    DataGridViewRow row = Grid.Rows[idx];
                    row.Tag = t;

                    if (t.IsFromFixedAmount)
                    {
                        row.ReadOnly = true;
                    }
                }
            });
        }

        public void LoadFilteredList(IEnumerable<TransactionRec> list)
        {
            if (Grid.IsCurrentCellInEditMode)
            {
                Grid.EndEdit();
            }

            ExecuteBatch(delegate
            {
                Grid.Rows.Clear();

                DataGridViewComboBoxColumn categoryCol =
                    (DataGridViewComboBoxColumn)Grid.Columns[nameof(TransactionRec.CategoryId)];

                HashSet<int> validIds = new HashSet<int>();
                foreach (CategoryRec c in (IEnumerable<CategoryRec>)categoryCol.DataSource)
                {
                    validIds.Add(c.Id);
                }

                foreach (TransactionRec t in list.OrderBy(x => x.Date))
                {
                    int catId = t.CategoryId.HasValue ? t.CategoryId.Value : 0;
                    if (!validIds.Contains(catId))
                    {
                        catId = 0;
                    }

                    int idx = Grid.Rows.Add(
                        t.Date.ToString("yyyy-MM-dd"),
                        t.ItemName,
                        catId,
                        t.PaymentMethod,
                        t.Amount);

                    DataGridViewRow row = Grid.Rows[idx];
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

        public TransactionRec CommitCurrentRow()
        {
            if (Grid.CurrentRow == null)
            {
                return null;
            }

            if (Grid.IsCurrentCellInEditMode)
            {
                Grid.EndEdit();
            }

            DataGridViewRow row = Grid.CurrentRow;
            TransactionRec rec = row.Tag as TransactionRec;
            if (rec == null)
            {
                return null;
            }

            if (rec.IsFromFixedAmount)
            {
                return rec;
            }

            DateTime newDate;
            if (!DateTime.TryParse(
                    Convert.ToString(row.Cells[nameof(TransactionRec.Date)].Value),
                    out newDate))
            {
                newDate = rec.Date;
            }
            rec.Date = newDate;

            rec.ItemName = Convert.ToString(row.Cells[nameof(TransactionRec.ItemName)].Value) ?? string.Empty;

            string payment = Convert.ToString(row.Cells[nameof(TransactionRec.PaymentMethod)].Value);
            if (string.IsNullOrEmpty(payment))
            {
                payment = AppText.PaymentMethod_Cash;
            }
            rec.PaymentMethod = payment;

            object rawValue = row.Cells[nameof(TransactionRec.CategoryId)].Value;
            int catId;
            if (rawValue == null || rawValue == DBNull.Value || !int.TryParse(rawValue.ToString(), out catId))
            {
                catId = 0;
            }

            DataGridViewComboBoxColumn combo =
                (DataGridViewComboBoxColumn)row.DataGridView.Columns[nameof(TransactionRec.CategoryId)];

            HashSet<int> validIds = new HashSet<int>();
            foreach (CategoryRec c in (IEnumerable<CategoryRec>)combo.DataSource)
            {
                validIds.Add(c.Id);
            }

            if (!validIds.Contains(catId))
            {
                catId = 0;
            }
            rec.CategoryId = catId;

            decimal amount;
            if (!decimal.TryParse(
                    Convert.ToString(row.Cells[nameof(TransactionRec.Amount)].Value),
                    out amount))
            {
                amount = 0;
            }
            rec.Amount = amount;

            rec.Type = TransactionRec.TransactionType.Expense;

            if (rec.Id > 0)
            {
                rec.IsEdited = true;
            }
            rec.UpdatedAt = DateTime.Now;

            // 保存
            SaveTransactionToAppData(rec);

            RowEdited?.Invoke(this, new TransactionRowEventArgs(rec, row.Index));

            return rec;
        }

        private void SaveTransactionToAppData(TransactionRec rec)
        {
            if (CurrentBook == null)
            {
                return;
            }

            int newYm = rec.Date.Year * 100 + rec.Date.Month;

            MonthRec currentMonth = null;
            TransactionRec existing = null;

            foreach (MonthRec m in CurrentBook.GetAllMonths())
            {
                existing = m.Transactions.FirstOrDefault(t => t.Id == rec.Id);
                if (existing != null)
                {
                    currentMonth = m;
                    break;
                }
            }

            if (currentMonth == null)
            {
                MonthRec newMonth = CurrentBook.GetOrLoadMonth(newYm);

                if (rec.Id == 0)
                {
                    rec.Id = CurrentBook.GenerateNewTemporaryTransactionID();
                }

                newMonth.Transactions.Add(rec);
                return;
            }

            int oldYm = currentMonth.YearMonth;

            if (oldYm == newYm)
            {
                existing.Date = rec.Date;
                existing.ItemName = rec.ItemName;
                existing.CategoryId = rec.CategoryId;
                existing.PaymentMethod = rec.PaymentMethod;
                existing.Amount = rec.Amount;
                existing.Type = rec.Type;

                existing.IsEdited = true;
                existing.UpdatedAt = DateTime.Now;
                return;
            }

            currentMonth.Transactions.Remove(existing);

            MonthRec newMonth2 = CurrentBook.GetOrLoadMonth(newYm);
            newMonth2.Transactions.Add(rec);

            rec.IsEdited = true;
            rec.UpdatedAt = DateTime.Now;
        }

        public bool DeleteCurrentRowWithConfirm()
        {
            if (Grid.CurrentRow == null || Grid.CurrentRow.IsNewRow)
            {
                return false;
            }

            TransactionRec rec = Grid.CurrentRow.Tag as TransactionRec;
            if (rec == null)
            {
                return false;
            }

            if (rec.IsFromFixedAmount)
            {
                MessageBox.Show(
                    "この取引は固定金額から自動生成されているため、ここでは削除できません。\n" +
                    "設定画面の「固定金額」タブから変更してください。",
                    "削除不可",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return false;
            }

            DialogResult result = MessageBox.Show(
                AppText.Message_DeleteConfirm,
                AppText.Message_ConfirmTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
            {
                return false;
            }

            DeleteTransactionFromAppData(rec);
            Grid.Rows.Remove(Grid.CurrentRow);
            return true;
        }

        private void DeleteTransactionFromAppData(TransactionRec rec)
        {
            if (CurrentBook == null)
            {
                return;
            }

            int ym = rec.Date.Year * 100 + rec.Date.Month;
            MonthRec month = CurrentBook.GetOrLoadMonth(ym);

            TransactionRec existing = month.Transactions.FirstOrDefault(t => t.Id == rec.Id);
            if (existing != null)
            {
                existing.IsDeleted = true;
                existing.UpdatedAt = DateTime.Now;
            }
        }

        private void DrawRowHeaderNumber(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == -1)
            {
                e.PaintBackground(e.CellBounds, true);
                TextRenderer.DrawText(
                    e.Graphics,
                    (e.RowIndex + 1).ToString(),
                    e.CellStyle.Font,
                    e.CellBounds,
                    Color.Black,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
            }
        }
    }

    public sealed class TransactionRowEventArgs : EventArgs
    {
        public TransactionRec Data { get; private set; }
        public int RowIndex { get; private set; }

        public TransactionRowEventArgs(TransactionRec data, int rowIndex)
        {
            Data = data;
            RowIndex = rowIndex;
        }
    }
}