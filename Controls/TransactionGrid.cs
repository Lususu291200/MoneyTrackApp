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
    /// 編集は AppData 側にのみ反映し、DB 保存は別タイミングで実施する。
    /// </summary>
    public sealed class TransactionGrid : BaseGridControl
    {
        public event EventHandler<TransactionRowEventArgs> RowEdited;

        /// <summary>現在のブック</summary>
        private BookRec CurrentBook => AppData.Instance.CurrentBook;

        /// <summary>全月表示フラグ</summary>
        private bool IsDisplayAllMonth => AppState.Instance.IsDisplayAllMonth;

        // Grid の再読み込みを多重で予約しないためのフラグ
        private bool _isReloadScheduled = false;

        // ============================================================
        //  初期化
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
            Grid.ColumnHeadersHeight = 30;
            Grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            Grid.RowHeadersWidth = 48;

            Grid.CellPainting += DrawRowHeaderNumber;
        }

        // ============================================================
        //  列定義
        // ============================================================
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            // --- 日付 ---
            Grid.Columns.Add(new DataGridViewCalendarColumn
            {
                Name = nameof(TransactionRec.Date),
                HeaderText = AppText.Column_Date,
                Width = 107,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "yyyy-MM-dd",
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            });

            // --- 品目 ---
            Grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(TransactionRec.ItemName),
                HeaderText = AppText.Column_ItemName,
                Width = 272
            });

            // --- カテゴリ（未設定 + Expenseのみ）---
            var categoryList = BuildExpenseCategoryListWithUnset();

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

            // --- 支払方法 ---
            var colPayment = new DataGridViewComboBoxColumn
            {
                Name = nameof(TransactionRec.PaymentMethod),
                HeaderText = AppText.Column_PaymentMethod,
                Width = 109,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
            };
            colPayment.Items.AddRange(AppText.PaymentMethod_Cash, AppText.PaymentMethod_CreditCard);
            Grid.Columns.Add(colPayment);

            // --- 金額 ---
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

            // --- ヘッダー書式 ---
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

        /// <summary>
        /// カテゴリコンボボックス用のリストを作成する。
        /// 先頭に「未設定(Id=0)」、続いて Expense のカテゴリのみを追加。
        /// </summary>
        private static List<CategoryRec> BuildExpenseCategoryListWithUnset()
        {
            var list = new List<CategoryRec>
            {
                new CategoryRec
                {
                    Id = 0,
                    Name = "未設定",
                    Type = TransactionRec.TransactionType.Expense
                }
            };

            var expenseCats = AppData.Instance.Categories.Values
                .Where(c => c.Type == TransactionRec.TransactionType.Expense)
                .OrderBy(c => c.Name);

            list.AddRange(expenseCats);
            return list;
        }

        protected override void RegisterEvents()
        {
            // --- Khi kết thúc edit ---
            Grid.CellEndEdit += (s, e) =>
            {
                if (Grid.IsCurrentCellInEditMode)
                    Grid.EndEdit();
            };

            // --- Khi ComboBox thay đổi giá trị ---
            Grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (Grid.IsCurrentCellDirty)
                    Grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            // --- Khi focus sang cell khác: KAKUTEI ---
            Grid.CellValidating += (s, e) =>
            {
                if (Grid.IsCurrentCellInEditMode)
                    Grid.EndEdit();
            };

            // --- Deleteキー削除 ---
            Grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete &&
                    Grid.CurrentRow != null &&
                    !Grid.CurrentRow.IsNewRow)
                {
                    var result = MessageBox.Show(
                        AppText.Message_DeleteConfirm,
                        AppText.Message_ConfirmTitle,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (result == DialogResult.Yes)
                    {
                        var rec = Grid.CurrentRow.Tag as TransactionRec;
                        if (rec != null)
                        {
                            DeleteTransactionFromAppData(rec);
                            Grid.Rows.Remove(Grid.CurrentRow);
                        }
                    }
                }
            };
        }

        /// <summary>
        /// カテゴリ列の DataSource を最新の AppData.Categories に再設定する。
        /// ・未設定(Id=0) を必ず先頭に追加
        /// ・Expense のカテゴリのみ表示
        /// </summary>
        public void RefreshCategoryColumn()
        {
            var col = Grid.Columns[nameof(TransactionRec.CategoryId)] as DataGridViewComboBoxColumn;
            if (col == null) return;

            col.DataSource = BuildExpenseCategoryListWithUnset();
            col.DisplayMember = nameof(CategoryRec.Name);
            col.ValueMember = nameof(CategoryRec.Id);

            Grid.Refresh();
        }

        // ============================================================
        //  新規行追加
        // ============================================================
        /// <summary>
        /// 新しい取引行を追加する。
        /// カテゴリは常に「未設定 (0)」、Type は Expense で開始する。
        /// </summary>
        public void AddNewRow()
        {
            ExecuteBatch(() =>
            {
                var month = AppState.Instance.CurrentMonth;
                var firstDay = new DateTime(month.Year, month.Month, 1);

                var rec = new TransactionRec
                {
                    BookID = CurrentBook.BookID,
                    Date = firstDay,
                    ItemName = string.Empty,
                    CategoryId = 0,                                  // 未設定
                    PaymentMethod = AppText.PaymentMethod_Cash,
                    Amount = 0,
                    Type = TransactionRec.TransactionType.Expense    // Expense 固定
                };

                SaveTransactionToAppData(rec);

                int idx = Grid.Rows.Add(
                    rec.Date.ToString("yyyy-MM-dd"),
                    rec.ItemName,
                    rec.CategoryId,
                    rec.PaymentMethod,
                    rec.Amount
                );

                Grid.Rows[idx].Tag = rec;
                Grid.CurrentCell = Grid.Rows[idx].Cells[nameof(TransactionRec.ItemName)];
                Grid.BeginEdit(true);
            });
        }

        public void LoadFromAppData()
        {
            if (CurrentBook == null) return;

            // Chỉ EndEdit, không đổi CurrentCell, không DoEvents
            if (Grid.IsCurrentCellInEditMode)
                Grid.EndEdit();

            ExecuteBatch(() =>
            {
                Grid.Rows.Clear();

                IEnumerable<TransactionRec> list;

                if (IsDisplayAllMonth)
                {
                    list = CurrentBook
                        .GetAllMonths()
                        .SelectMany(m => m.Transactions)
                        .Where(t => !t.IsDeleted);
                }
                else
                {
                    int ym = AppState.Instance.CurrentMonth.Year * 100 + AppState.Instance.CurrentMonth.Month;
                    list = CurrentBook
                        .GetOrLoadMonth(ym)
                        .Transactions
                        .Where(t => !t.IsDeleted);
                }

                var categoryCol =
                    (DataGridViewComboBoxColumn)Grid.Columns[nameof(TransactionRec.CategoryId)];

                var validCategoryIds = ((IEnumerable<CategoryRec>)categoryCol.DataSource)
                                        .Select(c => c.Id)
                                        .ToHashSet();

                foreach (var t in list.OrderBy(t => t.Date))
                {
                    int catId = t.CategoryId ?? 0;

                    if (!validCategoryIds.Contains(catId))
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
                        t.Amount
                    );

                    Grid.Rows[idx].Tag = t;
                }
            });
        }

        // ============================================================
        //  AppData 操作
        // ============================================================
        private void SaveTransactionToAppData(TransactionRec rec)
        {
            if (CurrentBook == null) return;

            int newYm = rec.Date.Year * 100 + rec.Date.Month;

            // --- 1. Tìm tháng cũ (month chứa transaction hiện tại) ---
            int oldYm = 0;
            MonthRec oldMonth = null;

            foreach (var m in CurrentBook.GetAllMonths())
            {
                var existing = m.Transactions.FirstOrDefault(t => t.Id == rec.Id);
                if (existing != null)
                {
                    oldYm = m.YearMonth;
                    oldMonth = m;
                    break;
                }
            }

            // --- 2. Nếu transaction hoàn toàn mới (chưa nằm trong tháng nào) ---
            if (oldMonth == null)
            {
                var newMonth = CurrentBook.GetOrLoadMonth(newYm);

                if (rec.Id == 0)
                    rec.Id = CurrentBook.GenerateNewTemporaryTransactionID();

                newMonth.Transactions.Add(rec);
                return;
            }

            // --- 3. Nếu tháng KHÔNG đổi → update bình thường ---
            if (oldYm == newYm)
            {
                var existing = oldMonth.Transactions.First(t => t.Id == rec.Id);

                existing.Date = rec.Date;
                existing.ItemName = rec.ItemName;
                existing.CategoryId = rec.CategoryId;
                existing.PaymentMethod = rec.PaymentMethod;
                existing.Amount = rec.Amount;
                existing.Type = rec.Type;

                if (existing.Id > 0)
                    existing.IsEdited = true;

                return;
            }

            // --- 4. THÁNG ĐÃ THAY ĐỔI → DI CHUYỂN TRANSACTION ---
            var oldRec = oldMonth.Transactions.First(t => t.Id == rec.Id);

            // Xóa khỏi tháng cũ
            oldMonth.Transactions.Remove(oldRec);

            // Thêm vào tháng mới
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

        // ============================================================
        //  差分判定
        // ============================================================
        private bool HasTransactionChanged(TransactionRec oldRec, TransactionRec newRec)
        {
            if (oldRec.BookID != newRec.BookID) return true;
            if (oldRec.Date != newRec.Date) return true;
            if (oldRec.ItemName != newRec.ItemName) return true;
            if (oldRec.CategoryId != newRec.CategoryId) return true;
            if (oldRec.PaymentMethod != newRec.PaymentMethod) return true;
            if (oldRec.Amount != newRec.Amount) return true;
            if (oldRec.Type != newRec.Type) return true;

            return false;
        }

        // ============================================================
        //  グリッド → TransactionRec
        // ============================================================
        private static TransactionRec ReadRow(DataGridViewRow row)
        {
            var original = row.Tag as TransactionRec;
            if (original == null) return null;

            var rec = new TransactionRec
            {
                Id = original.Id,
                BookID = original.BookID,
                CreatedAt = original.CreatedAt,
                UpdatedAt = original.UpdatedAt,
                IsEdited = original.IsEdited,
                IsDeleted = original.IsDeleted
            };

            rec.Date = DateTime.TryParse(
                row.Cells[nameof(TransactionRec.Date)].Value?.ToString(),
                out var d
            ) ? d : DateTime.Today;

            rec.ItemName = row.Cells[nameof(TransactionRec.ItemName)].Value?.ToString() ?? "";

            rec.PaymentMethod = row.Cells[nameof(TransactionRec.PaymentMethod)].Value?.ToString()
                                ?? AppText.PaymentMethod_Cash;

            // --- カテゴリID補正（存在しない値は 0=未設定 に落とす）---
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

            rec.Amount = decimal.TryParse(
                row.Cells[nameof(TransactionRec.Amount)].Value?.ToString(),
                out var a
            ) ? a : 0;

            // このグリッドでは常に Expense を扱う
            rec.Type = TransactionRec.TransactionType.Expense;

            return rec;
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
