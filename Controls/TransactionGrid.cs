// TransactionGrid.cs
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
    /// 家計用の取引グリッド
    /// </summary>
    public sealed class TransactionGrid : BaseGridControl
    {
        /// <summary>
        /// 行が編集されたときに発火。編集後のデータを渡す。
        /// </summary>
        public event EventHandler<TransactionRowEventArgs> RowEdited;

        /// <summary>
        /// グリッドの外観・基本設定
        /// </summary>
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

            // 行番号を描画
            Grid.CellPainting += DrawRowHeaderNumber;
        }

        /// <summary>
        /// 列構成を定義
        /// </summary>
        protected override void InitializeColumns()
        {
            Grid.Columns.Clear();

            Grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(Transaction.Date),
                HeaderText = AppText.Column_Date,
                Width = 107
            });

            Grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(Transaction.ItemName),
                HeaderText = AppText.Column_ItemName,
                Width = 272
            });

            var colCategory = new DataGridViewComboBoxColumn
            {
                Name = nameof(Transaction.Category),
                HeaderText = AppText.Column_Category,
                Width = 109,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
            };
            var categories = (AppText.CategoryList ?? string.Empty)
                             .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                             .Select(s => s.Trim())
                             .ToArray();
            if (categories.Length > 0)
                colCategory.Items.AddRange(categories);
            Grid.Columns.Add(colCategory);

            var colPayment = new DataGridViewComboBoxColumn
            {
                Name = nameof(Transaction.PaymentMethod),
                HeaderText = AppText.Column_PaymentMethod,
                Width = 109,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
            };
            colPayment.Items.AddRange(AppText.PaymentMethod_Cash, AppText.PaymentMethod_CreditCard);
            Grid.Columns.Add(colPayment);

            Grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = nameof(Transaction.Amount),
                HeaderText = AppText.Column_Amount,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleRight,
                    Format = "N0"
                },
                Width = 130
            });

            // ヘッダーのスタイル
            var headerFont = new Font("MS Gothic", 9, FontStyle.Bold);
            foreach (DataGridViewColumn col in Grid.Columns)
            {
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.ForeColor = Color.Black;
                col.HeaderCell.Style.BackColor = Color.LightGray;
                col.HeaderCell.Style.Font = headerFont;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            // 金額列を数値入力のみ
            AttachNumericOnly(nameof(Transaction.Amount));
        }

        /// <summary>
        /// イベント登録
        /// </summary>
        protected override void RegisterEvents()
        {
            // 編集終了 → データ通知
            Grid.CellEndEdit += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var data = ReadRow(Grid.Rows[e.RowIndex]);
                RowEdited?.Invoke(this, new TransactionRowEventArgs(data, e.RowIndex));
            };

            // Deleteキーで行削除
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
                        ExecuteBatch(() => Grid.Rows.Remove(Grid.CurrentRow));
                }
            };
        }

        /// <summary>
        /// RowHeader に行番号を描画
        /// </summary>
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
        /// 行追加
        /// </summary>
        public void AddNewRow()
        {
            ExecuteBatch(() =>
            {
                int rowIndex = Grid.Rows.Add(
                    DateTime.Today.ToString("yyyy-MM-dd"),
                    "",
                    "",
                    AppText.PaymentMethod_Cash,
                    0);
                Grid.CurrentCell = Grid.Rows[rowIndex].Cells[nameof(Transaction.ItemName)];
                Grid.BeginEdit(true);
            });
        }

        /// <summary>
        /// データ読み込み
        /// </summary>
        public void LoadData(IEnumerable<Transaction> list)
        {
            ExecuteBatch(() =>
            {
                Grid.Rows.Clear();
                foreach (var t in list)
                {
                    Grid.Rows.Add(
                        t.Date.ToString("yyyy-MM-dd"),
                        t.ItemName,
                        t.Category,
                        t.PaymentMethod,
                        t.Amount);
                }
            });
        }

        /// <summary>
        /// 全行取得
        /// </summary>
        public List<Transaction> GetAllData()
        {
            var result = new List<Transaction>();
            foreach (DataGridViewRow row in Grid.Rows)
            {
                if (row.IsNewRow) continue;
                result.Add(ReadRow(row));
            }
            return result;
        }

        /// <summary>
        /// 1行をモデルに変換
        /// </summary>
        private static Transaction ReadRow(DataGridViewRow row)
        {
            return new Transaction
            {
                Date = DateTime.TryParse(row.Cells[nameof(Transaction.Date)].Value?.ToString(), out var d) ? d : DateTime.Today,
                ItemName = row.Cells[nameof(Transaction.ItemName)].Value?.ToString() ?? "",
                Category = row.Cells[nameof(Transaction.Category)].Value?.ToString() ?? "",
                PaymentMethod = row.Cells[nameof(Transaction.PaymentMethod)].Value?.ToString() ?? AppText.PaymentMethod_Cash,
                Amount = decimal.TryParse(row.Cells[nameof(Transaction.Amount)].Value?.ToString(), out var a) ? a : 0
            };
        }
    }

    /// <summary>
    /// 行編集時に渡すイベント引数
    /// （グリッドで行が編集されたときに使用）
    /// </summary>
    public sealed class TransactionRowEventArgs : EventArgs
    {
        /// <summary>
        /// 編集対象の取引データ
        /// </summary>
        public Transaction Data { get; }

        /// <summary>
        /// 編集された行のインデックス
        /// </summary>
        public int RowIndex { get; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="data">編集対象データ</param>
        /// <param name="rowIndex">行インデックス</param>
        public TransactionRowEventArgs(Transaction data, int rowIndex)
        {
            // データと行位置を保持
            Data = data;
            RowIndex = rowIndex;
        }
    }
}
