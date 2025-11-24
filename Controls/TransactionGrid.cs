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

        private BookRec CurrentBook => AppData.Instance.CurrentBook;
        private bool IsDisplayAllMonth => AppState.Instance.IsDisplayAllMonth;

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
        }

        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            Grid.Columns.Add(new DataGridViewCalendarColumn
            {
                Name = nameof(TransactionRec.Date),
                HeaderText = AppText.Column_Date,
                Width = 107,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Format = "yyyy-MM-dd"
                }
            });

            Grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(TransactionRec.ItemName),
                HeaderText = AppText.Column_ItemName,
                Width = 270
            });

            var categoryList = BuildExpenseCategoryList();
            Grid.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = nameof(TransactionRec.CategoryId),
                HeaderText = AppText.Column_Category,
                Width = 120,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
                DataSource = categoryList,
                DisplayMember = nameof(CategoryRec.Name),
                ValueMember = nameof(CategoryRec.Id)
            });

            var colPayment = new DataGridViewComboBoxColumn
            {
                Name = nameof(TransactionRec.PaymentMethod),
                HeaderText = AppText.Column_PaymentMethod,
                Width = 109,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
            };
            colPayment.Items.AddRange(AppText.PaymentMethod_Cash, AppText.PaymentMethod_CreditCard);
            Grid.Columns.Add(colPayment);

            Grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(TransactionRec.Amount),
                HeaderText = AppText.Column_Amount,
                Width = 130,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleRight,
                    Format = "N0"
                }
            });

            var headerFont = new Font("MS Gothic", 9, FontStyle.Bold);
            foreach (DataGridViewColumn col in Grid.Columns)
            {
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.ForeColor = Color.Black;
                col.HeaderCell.Style.BackColor = Color.LightGray;
                col.HeaderCell.Style.Font = headerFont;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            AttachNumericOnly(nameof(TransactionRec.Amount));
        }

        private static List<CategoryRec> BuildExpenseCategoryList()
        {
            var list = new List<CategoryRec>();

            foreach (var c in AppData.Instance.Categories.Values)
            {
                if (c.Type == TransactionRec.TransactionType.Expense)
                {
                    list.Add(c);
                }
            }

            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        protected override void RegisterEvents()
        {
            Grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (Grid.IsCurrentCellDirty)
                {
                    Grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };

            Grid.CellEndEdit += (s, e) =>
            {
                CommitCurrentRow();
            };

            Grid.CellValidating += (s, e) =>
            {
                if (Grid.IsCurrentCellInEditMode)
                {
                    Grid.EndEdit();
                }
            };

            Grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete &&
                    Grid.CurrentRow != null &&
                    !Grid.CurrentRow.IsNewRow)
                {
                    var rec = Grid.CurrentRow.Tag as TransactionRec;
                    if (rec == null) return;

                    var result = MessageBox.Show(
                        AppText.Message_DeleteConfirm,
                        AppText.Message_ConfirmTitle,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (result == DialogResult.Yes)
                    {
                        DeleteTransactionFromAppData(rec);
                        Grid.Rows.Remove(Grid.CurrentRow);
                    }
                }
            };
        }

        public void RefreshCategoryColumn()
        {
            var col = Grid.Columns[nameof(TransactionRec.CategoryId)] as DataGridViewComboBoxColumn;
            if (col == null) return;

            col.DataSource = BuildExpenseCategoryList();
            col.DisplayMember = nameof(CategoryRec.Name);
            col.ValueMember = nameof(CategoryRec.Id);
            Grid.Refresh();
        }

        public void AddNewRow()
        {
            if (CurrentBook == null) return;

            bool found = false;
            int defaultCategoryId = 0;

            foreach (var c in AppData.Instance.Categories.Values)
            {
                if (c.BookID != CurrentBook.BookID) continue;
                if (c.Type != TransactionRec.TransactionType.Expense) continue;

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

            ExecuteBatch(() =>
            {
                DateTime month = AppState.Instance.CurrentMonth;
                DateTime firstDay = new DateTime(month.Year, month.Month, 1);

                var rec = new TransactionRec();
                rec.BookID = CurrentBook.BookID;
                rec.Date = firstDay;
                rec.ItemName = "";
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
            if (CurrentBook == null) return;

            if (Grid.IsCurrentCellInEditMode)
            {
                Grid.EndEdit();
            }

            ExecuteBatch(() =>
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

                var categoryCol =
                    (DataGridViewComboBoxColumn)Grid.Columns[nameof(TransactionRec.CategoryId)];

                var validIds = ((IEnumerable<CategoryRec>)categoryCol.DataSource)
                                .Select(c => c.Id)
                                .ToHashSet();

                foreach (var t in list.OrderBy(t => t.Date))
                {
                    int catId = t.CategoryId ?? 0;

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

                    Grid.Rows[idx].Tag = t;
                }
            });
        }

        /// <summary>
        /// フィルタ済みの取引一覧をグリッドへ表示する。
        /// AppData や MonthRec には反映せず、表示専用の処理。
        /// </summary>
        /// <param name="list">表示対象の取引一覧</param>
        public void LoadFilteredList(IEnumerable<TransactionRec> list)
        {
            if (Grid.IsCurrentCellInEditMode)
            {
                Grid.EndEdit();
            }

            ExecuteBatch(() =>
            {
                Grid.Rows.Clear();

                var categoryCol =
                    (DataGridViewComboBoxColumn)Grid.Columns[nameof(TransactionRec.CategoryId)];

                var validIds = ((IEnumerable<CategoryRec>)categoryCol.DataSource)
                                .Select(c => c.Id)
                                .ToHashSet();

                foreach (var t in list.OrderBy(t => t.Date))
                {
                    int catId = t.CategoryId ?? 0;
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

                    Grid.Rows[idx].Tag = t;
                }
            });
        }

        /// <summary>
        /// 現在編集中の内容を AppData 側へ確実に反映する。
        /// Grid の Tag は常に MonthRec 内の実体 rec を参照する。
        /// </summary>
        public TransactionRec CommitCurrentRow()
        {
            if (Grid.CurrentRow == null) return null;

            if (Grid.IsCurrentCellInEditMode)
            {
                Grid.EndEdit();
            }

            var row = Grid.CurrentRow;
            var rec = row.Tag as TransactionRec;
            if (rec == null) return null;

            DateTime newDate;
            if (!DateTime.TryParse(
                    row.Cells[nameof(TransactionRec.Date)].Value?.ToString(),
                    out newDate))
            {
                newDate = rec.Date;
            }
            rec.Date = newDate;

            rec.ItemName = row.Cells[nameof(TransactionRec.ItemName)].Value?.ToString() ?? "";

            string payment = row.Cells[nameof(TransactionRec.PaymentMethod)].Value?.ToString();
            rec.PaymentMethod = string.IsNullOrEmpty(payment)
                                ? AppText.PaymentMethod_Cash
                                : payment;

            var rawValue = row.Cells[nameof(TransactionRec.CategoryId)].Value;
            int catId;
            if (rawValue == null || rawValue == DBNull.Value || !int.TryParse(rawValue.ToString(), out catId))
            {
                catId = 0;
            }

            var combo = (DataGridViewComboBoxColumn)row.DataGridView
                .Columns[nameof(TransactionRec.CategoryId)];

            var validIds = ((IEnumerable<CategoryRec>)combo.DataSource)
                            .Select(c => c.Id)
                            .ToHashSet();

            if (!validIds.Contains(catId))
            {
                catId = 0;
            }
            rec.CategoryId = catId;

            decimal amount;
            if (!decimal.TryParse(
                    row.Cells[nameof(TransactionRec.Amount)].Value?.ToString(),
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

            SaveTransactionToAppData(rec);
            return rec;
        }

        /// <summary>
        /// AppData(BookRec → MonthRec) に rec の内容を反映する処理。
        /// 月移動、新規、既存の上書きすべてを正しく処理する。
        /// </summary>
        private void SaveTransactionToAppData(TransactionRec rec)
        {
            if (CurrentBook == null) return;

            int newYm = rec.Date.Year * 100 + rec.Date.Month;

            MonthRec currentMonth = null;
            TransactionRec existing = null;

            foreach (var m in CurrentBook.GetAllMonths())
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
                var newMonth = CurrentBook.GetOrLoadMonth(newYm);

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

            var newMonth2 = CurrentBook.GetOrLoadMonth(newYm);
            newMonth2.Transactions.Add(rec);

            rec.IsEdited = true;
            rec.UpdatedAt = DateTime.Now;
        }

        private void DeleteTransactionFromAppData(TransactionRec rec)
        {
            if (CurrentBook == null) return;

            int ym = rec.Date.Year * 100 + rec.Date.Month;
            var month = CurrentBook.GetOrLoadMonth(ym);

            var existing = month.Transactions.FirstOrDefault(t => t.Id == rec.Id);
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
        public TransactionRec Data { get; }
        public int RowIndex { get; }

        public TransactionRowEventArgs(TransactionRec data, int rowIndex)
        {
            Data = data;
            RowIndex = rowIndex;
        }
    }
}