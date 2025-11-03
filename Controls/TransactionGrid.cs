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
    /// 編集内容はAppDataにのみ反映され、DB保存は別のタイミングで行う。
    /// </summary>
    public sealed class TransactionGrid : BaseGridControl
    {
        public event EventHandler<TransactionRowEventArgs> RowEdited;

        /// <summary>
        /// 現在のブック。
        /// </summary>
        private BookRec CurrentBook => AppData.Instance.CurrentBook;

        /// <summary>
        /// 全月表示フラグ。
        /// </summary>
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

            // 日付
            var dateCol = new DataGridViewCalendarColumn()
            {
                Name = nameof(TransactionRec.Date),
                HeaderText = AppText.Column_Date,
                Width = 107,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "yyyy-MM-dd",
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            };
            Grid.Columns.Add(dateCol);

            Grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(TransactionRec.ItemName),
                HeaderText = AppText.Column_ItemName,
                Width = 272
            });

            // カテゴリ
            var colCategory = new DataGridViewComboBoxColumn
            {
                Name = nameof(TransactionRec.CategoryId),
                HeaderText = AppText.Column_Category,
                Width = 120,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
            };

            var categories = AppData.Instance.Categories.Values.ToList();
            foreach (var c in categories)
            {
                colCategory.Items.Add($"{c.Id}:{c.Name}");
            }
            Grid.Columns.Add(colCategory);

            // 支払方法
            var colPayment = new DataGridViewComboBoxColumn
            {
                Name = nameof(TransactionRec.PaymentMethod),
                HeaderText = AppText.Column_PaymentMethod,
                Width = 109,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
            };
            colPayment.Items.AddRange(AppText.PaymentMethod_Cash, AppText.PaymentMethod_CreditCard);
            Grid.Columns.Add(colPayment);

            // 金額
            Grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(TransactionRec.Amount),
                HeaderText = AppText.Column_Amount,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleRight,
                    Format = "N0"
                },
                Width = 130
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

        protected override void RegisterEvents()
        {
            // 編集終了 → AppData更新
            Grid.CellEndEdit += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var rec = ReadRow(Grid.Rows[e.RowIndex]);
                if (rec == null) return;

                SaveTransactionToAppData(rec);
                RowEdited?.Invoke(this, new TransactionRowEventArgs(rec, e.RowIndex));
            };

            // Deleteキーで削除
            Grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete && Grid.CurrentRow != null && !Grid.CurrentRow.IsNewRow)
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
                    e.CellStyle.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
            }
        }

        /// <summary>
        /// 新しい取引行を追加し、AppDataにも追加。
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
                    PaymentMethod = AppText.PaymentMethod_Cash,
                    Amount = 0
                };

                SaveTransactionToAppData(rec);

                int rowIndex = Grid.Rows.Add(
                    rec.Date.ToString("yyyy-MM-dd"),
                    rec.ItemName,
                    string.Empty,
                    rec.PaymentMethod,
                    rec.Amount);

                Grid.Rows[rowIndex].Tag = rec;

                Grid.CurrentCell = Grid.Rows[rowIndex].Cells[nameof(TransactionRec.ItemName)];
                Grid.BeginEdit(true);
            });
        }

        /// <summary>
        /// AppDataから現在の表示条件に応じてデータをロード。
        /// </summary>
        public void LoadFromAppData()
        {
            if (CurrentBook == null) return;

            ExecuteBatch(() =>
            {
                Grid.Rows.Clear();

                IEnumerable<TransactionRec> list;
                if (IsDisplayAllMonth)
                {
                    list = CurrentBook.GetAllMonths().SelectMany(m => m.Transactions);
                }
                else
                {
                    int ym = AppState.Instance.CurrentMonth.Year * 100 + AppState.Instance.CurrentMonth.Month;
                    list = CurrentBook.GetOrLoadMonth(ym).Transactions;
                }

                foreach (var t in list.OrderBy(t => t.Date))
                {
                    var category = AppData.Instance.Categories.ContainsKey(t.CategoryId)
                        ? AppData.Instance.Categories[t.CategoryId].Name
                        : string.Empty;

                    int idx = Grid.Rows.Add(
                        t.Date.ToString("yyyy-MM-dd"),
                        t.ItemName,
                        category,
                        t.PaymentMethod,
                        t.Amount);

                    Grid.Rows[idx].Tag = t;
                }
            });
        }

        /// <summary>
        /// AppDataにのみ反映（DB保存は行わない）。
        /// </summary>
        private void SaveTransactionToAppData(TransactionRec rec)
        {
            if (CurrentBook == null) return;

            int ym = rec.Date.Year * 100 + rec.Date.Month;
            var monthRec = CurrentBook.GetOrLoadMonth(ym);

            // 既存データをIDで探す
            var existing = monthRec.Transactions.FirstOrDefault(x => x.Id == rec.Id);

            if (existing == null)
            {
                // 新規の場合（ID未設定なら仮ID発行）
                if (rec.Id == 0)
                {
                    rec.Id = CurrentBook.GenerateNewTemporaryTransactionID();
                }
                monthRec.Transactions.Add(rec);
            }
            else
            {
                // 既存レコードを直接更新（参照渡し）
                existing.Date = rec.Date;
                existing.ItemName = rec.ItemName;
                existing.CategoryId = rec.CategoryId;
                existing.PaymentMethod = rec.PaymentMethod;
                existing.Amount = rec.Amount;
                if (existing.Id < 0)
                {
                    existing.IsEdited = true;
                }
            }
        }

        /// <summary>
        /// AppDataから削除（DBは変更しない）。
        /// </summary>
        private void DeleteTransactionFromAppData(TransactionRec rec)
        {
            if (CurrentBook == null) return;

            int ym = rec.Date.Year * 100 + rec.Date.Month;
            var monthRec = CurrentBook.GetOrLoadMonth(ym);
            monthRec.Transactions.RemoveAll(t => t.Id == rec.Id);
        }

        /// <summary>
        /// グリッド行から既存TransactionRecを更新。
        /// </summary>
        private static TransactionRec ReadRow(DataGridViewRow row)
        {
            var rec = row.Tag as TransactionRec;
            if (rec == null) return null;

            rec.Date = DateTime.TryParse(row.Cells[nameof(TransactionRec.Date)].Value?.ToString(), out var d) ? d : DateTime.Today;
            rec.ItemName = row.Cells[nameof(TransactionRec.ItemName)].Value?.ToString() ?? "";
            rec.PaymentMethod = row.Cells[nameof(TransactionRec.PaymentMethod)].Value?.ToString() ?? AppText.PaymentMethod_Cash;
            rec.Amount = decimal.TryParse(row.Cells[nameof(TransactionRec.Amount)].Value?.ToString(), out var a) ? a : 0;

            return rec;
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
