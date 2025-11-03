using System;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 1カテゴリ分の予算データを表すクラス。
    /// 各月のカテゴリ別の上限金額や使用金額を保持する。
    /// </summary>
    public class BudgetRec
    {
        /// <summary>
        /// 予算ID。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 対応する月の年月（例: 202511）。
        /// </summary>
        public int YearMonth { get; set; }

        /// <summary>
        /// 対応するカテゴリID。
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// 上限金額（このカテゴリで使える最大金額）。
        /// </summary>
        public decimal LimitAmount { get; set; }

        /// <summary>
        /// 現在の使用金額。
        /// </summary>
        public decimal UsedAmount { get; set; }

        /// <summary>
        /// 上限を超えているかどうか。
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
        }
    }
}
