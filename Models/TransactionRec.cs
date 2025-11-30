using System;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 1件分の取引データを表すクラス。
    /// 支出・収入の区別をTransactionTypeで保持する。
    /// </summary>
    public class TransactionRec
    {
        /// <summary>
        /// 取引の種別を表す列挙型。
        /// </summary>
        public enum TransactionType
        {
            Expense,  // 支出
            Income    // 収入
        }

        /// <summary>
        /// 取引ID。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 対応するブックID。
        /// </summary>
        public int BookID { get; set; }

        /// <summary>
        /// 取引日。
        /// </summary>
        public DateTime Date { get; set; }

        /// <summary>
        /// 品目名。
        /// </summary>
        public string ItemName { get; set; }

        /// <summary>
        /// カテゴリID。
        /// </summary>
        public int? CategoryId { get; set; }

        /// <summary>
        /// 支払方法。
        /// 例：「現金」「クレジットカード」など。
        /// </summary>
        public string PaymentMethod { get; set; }

        /// <summary>
        /// 金額。
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// 取引種別（Expense／Income）。
        /// </summary>
        public TransactionType Type { get; set; }

        /// <summary>
        /// 登録日時。
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 更新日時。
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// 編集されたレコードか。
        /// DB保存時の更新判定に使用する。
        /// </summary>
        public bool IsEdited { get; set; } = false;

        /// <summary>
        /// 削除したレコードか。
        /// DB保存時に物理削除するためのフラグ。
        /// </summary>
        public bool IsDeleted { get; set; } = false;

        /// <summary>
        /// 固定金額から自動生成された取引かどうか。
        /// DBには保存せず、画面上の編集可否判定にのみ使用する。
        /// </summary>
        public bool IsFromFixedAmount { get; set; } = false;

        /// <summary>
        /// デフォルトコンストラクタ。
        /// </summary>
        public TransactionRec()
        {
            this.ItemName = string.Empty;
            this.PaymentMethod = string.Empty;
            this.Type = TransactionType.Expense;
            this.Date = DateTime.Today;
        }
    }
}