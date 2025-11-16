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
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,

                DataSource = AppData.Instance.Categories.Values.ToList(),
                DisplayMember = nameof(CategoryRec.Name),
                ValueMember = nameof(CategoryRec.Id)
            };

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
            Grid.CellEndEdit += (s, e) =>
            {
                if (e.RowIndex < 0) return;

                // 編集後の行データをUIから取得
                var newRec = ReadRow(Grid.Rows[e.RowIndex]);
                if (newRec == null) return;

                // AppData側の元データを取得（初回ロード時はDBと同じ状態）
                var oldRec = CurrentBook.GetTransactionById(newRec.Id);

                // --- 新規行の場合（AppDataにまだ存在しない） ---
                if (oldRec == null)
                {
                    // 新規データとしてAppDataへ登録
                    SaveTransactionToAppData(newRec);
                    RowEdited?.Invoke(this, new TransactionRowEventArgs(newRec, e.RowIndex));
                    return;
                }

                // --- 既存行の場合 ---
                // 既に編集済み（IsEdited = true）なら、DBとの差分が必ず存在するため、比較不要
                if (!oldRec.IsEdited)
                {
                    // まだ未編集の場合のみ、AppDataの値（= DBの値）と比較する
                    if (!HasTransactionChanged(oldRec, newRec))
                    {
                        // 値に変更がないため、何もしない
                        return;
                    }
                }

                // --- 変更がある場合 ---
                // AppData へ保存（DB更新 or キャッシュ更新）
                SaveTransactionToAppData(newRec);

                // UI側へ編集通知イベントを発火
                RowEdited?.Invoke(this, new TransactionRowEventArgs(newRec, e.RowIndex));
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

        /// <summary>
        /// 取引レコードに変更があるかどうかを判定します。
        /// </summary>
        /// <param name="oldRec">AppData側の元データ（= DBの値）</param>
        /// <param name="newRec">UI編集後のデータ</param>
        /// <returns>変更がある場合は true</returns>
        private bool HasTransactionChanged(TransactionRec oldRec, TransactionRec newRec)
        {
            if (oldRec == null || newRec == null)
                return true;

            // IDは比較不要（常に同じIDで来るため）
            if (oldRec.BookID != newRec.BookID) return true;
            if (oldRec.Date != newRec.Date) return true;
            if (oldRec.ItemName != newRec.ItemName) return true;
            if (oldRec.CategoryId != newRec.CategoryId) return true;
            if (oldRec.PaymentMethod != newRec.PaymentMethod) return true;
            if (oldRec.Amount != newRec.Amount) return true;
            if (oldRec.Type != newRec.Type) return true;

            // CreatedAt は作成時刻なので比較不要
            // UpdatedAt は保存処理で必ず更新されるので比較不要

            return false;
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

                var firstCategoryId = AppData.Instance.Categories.Keys.First();

                var rec = new TransactionRec
                {
                    BookID = CurrentBook.BookID,
                    Date = firstDay,
                    ItemName = string.Empty,
                    CategoryId = firstCategoryId,
                    PaymentMethod = AppText.PaymentMethod_Cash,
                    Amount = 0
                };

                SaveTransactionToAppData(rec);

                int rowIndex = Grid.Rows.Add(
                    rec.Date.ToString("yyyy-MM-dd"),
                    rec.ItemName,
                    rec.CategoryId,
                    rec.PaymentMethod,
                    rec.Amount);

                Grid.Rows[rowIndex].Tag = rec;

                Grid.CurrentCell = Grid.Rows[rowIndex].Cells[nameof(TransactionRec.ItemName)];
                Grid.BeginEdit(true);
            });
        }

        public void LoadFromAppData()
        {
            if (CurrentBook == null) return;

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

                foreach (var t in list.OrderBy(t => t.Date))
                {
                    int idx = Grid.Rows.Add(
                        t.Date.ToString("yyyy-MM-dd"),
                        t.ItemName,
                        t.CategoryId,
                        t.PaymentMethod,
                        t.Amount);

                    Grid.Rows[idx].Tag = t;
                    Console.WriteLine("CELL VALUE = " + t.CategoryId);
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
                if (existing.Id > 0)
                {
                    existing.IsEdited = true;
                }
            }
        }

        /// <summary>
        /// AppDataから削除（DBは変更しない）。
        /// </summary>
        /// <summary>
        /// トランザクションをAppData上で削除扱いとする（DBは変更しない）。
        /// 物理削除は行わず、IsDeletedフラグを立てることで後続の保存処理でDB削除を行う。
        /// </summary>
        private void DeleteTransactionFromAppData(TransactionRec rec)
        {
            if (CurrentBook == null) return;

            int ym = rec.Date.Year * 100 + rec.Date.Month;
            var monthRec = CurrentBook.GetOrLoadMonth(ym);

            // 対象レコードを取得
            var existing = monthRec.Transactions.FirstOrDefault(t => t.Id == rec.Id);
            if (existing != null)
            {
                // ソフトデリートフラグを設定（メモリ上のみ）
                existing.IsDeleted = true;

                // 更新日時を記録（必要に応じて）
                existing.UpdatedAt = DateTime.Now;
            }
        }

        /// <summary>
        /// グリッド行のセル値を読み取り、
        /// 編集後の内容を持った TransactionRec のコピーを生成して返します。
        /// 元データ（row.Tag）は書き換えません。
        /// </summary>
        /// <param name="row">読み取り対象の DataGridViewRow</param>
        /// <returns>編集後の値を反映した新しい TransactionRec</returns>
        private static TransactionRec ReadRow(DataGridViewRow row)
        {
            // AppData に保持されている元レコード（参照）を取得
            var original = row.Tag as TransactionRec;
            if (original == null) return null;

            // 元データを壊さないよう、まずはコピーを作成する
            var rec = new TransactionRec
            {
                Id = original.Id,              // 主キーはそのままコピー
                BookID = original.BookID,      // 同一ブックのためBookIDもコピー
                CreatedAt = original.CreatedAt,
                UpdatedAt = original.UpdatedAt,
                IsEdited = original.IsEdited,
                IsDeleted = original.IsDeleted
            };

            // 以下、グリッド上のセル値をコピーへ反映する

            // 日付
            rec.Date = DateTime.TryParse(
                row.Cells[nameof(TransactionRec.Date)].Value?.ToString(),
                out var d
            ) ? d : DateTime.Today;

            // 品目名
            rec.ItemName = row.Cells[nameof(TransactionRec.ItemName)].Value?.ToString() ?? "";

            // 支払方法
            rec.PaymentMethod = row.Cells[nameof(TransactionRec.PaymentMethod)].Value?.ToString()
                                ?? AppText.PaymentMethod_Cash;

            // カテゴリ
            rec.CategoryId = Convert.ToInt32(
                row.Cells[nameof(TransactionRec.CategoryId)].Value ?? 0
            );

            // 金額
            rec.Amount = decimal.TryParse(
                row.Cells[nameof(TransactionRec.Amount)].Value?.ToString(),
                out var a
            ) ? a : 0;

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
