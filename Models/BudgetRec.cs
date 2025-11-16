// BudgetRec.cs
using System;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 1カテゴリ分の予算データを表すクラス。
    /// Budgetsテーブルと対応する。
    /// </summary>
    public class BudgetRec
    {
        /// <summary>
        /// 予算ID。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 年月（例: 202511）。
        /// </summary>
        public int YearMonth { get; set; }

        /// <summary>
        /// ブックID。
        /// </summary>
        public int BookID { get; set; }

        /// <summary>
        /// カテゴリID。
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// 上限金額。
        /// </summary>
        public decimal LimitAmount { get; set; }

        /// <summary>
        /// 使用金額。
        /// </summary>
        public decimal UsedAmount { get; set; }

        /// <summary>
        /// 登録日時。
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 更新日時。
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// 上限を超過している場合は true。
        /// </summary>
        public bool IsOverBudget
        {
            get { return this.UsedAmount > this.LimitAmount; }
        }

        /// <summary>
        /// 残額（上限 - 使用）。
        /// </summary>
        public decimal Remaining
        {
            get { return this.LimitAmount - this.UsedAmount; }
        }

        /// <summary>
        /// デフォルトコンストラクタ。
        /// </summary>
        public BudgetRec()
        {
            this.LimitAmount = 0;
            this.UsedAmount = 0;
            this.CreatedAt = DateTime.Now;
            this.UpdatedAt = DateTime.Now;
        }
    }
}
