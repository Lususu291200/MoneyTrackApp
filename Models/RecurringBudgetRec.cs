using System;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 繰り返し予算（複数月にまたがる予算）を表すクラス。
    /// RecurringBudgets テーブルと対応する想定。
    /// </summary>
    public class RecurringBudgetRec
    {
        /// <summary>レコードID。</summary>
        public int Id { get; set; }

        /// <summary>ブックID。</summary>
        public int BookID { get; set; }

        /// <summary>カテゴリID。</summary>
        public int CategoryId { get; set; }

        /// <summary>開始年月（yyyyMM）。</summary>
        public int StartYearMonth { get; set; }

        /// <summary>
        /// 終了年月（yyyyMM）。
        /// null の場合は「終了なし（無期限の繰り返し）」を表す。
        /// </summary>
        public int? EndYearMonth { get; set; }

        /// <summary>上限金額。</summary>
        public decimal LimitAmount { get; set; }

        /// <summary>登録日時。</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>更新日時。</summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// デフォルトコンストラクタ。
        /// </summary>
        public RecurringBudgetRec()
        {
            this.CreatedAt = DateTime.Now;
            this.UpdatedAt = DateTime.Now;
        }

        /// <summary>
        /// このオブジェクトの内容をコピーした新しいインスタンスを生成する。
        /// </summary>
        /// <returns>同じ内容を持つ RecurringBudgetRec の新しいインスタンス。</returns>
        public RecurringBudgetRec Clone()
        {
            RecurringBudgetRec copy = new RecurringBudgetRec();
            copy.Id = this.Id;
            copy.BookID = this.BookID;
            copy.CategoryId = this.CategoryId;
            copy.StartYearMonth = this.StartYearMonth;
            copy.EndYearMonth = this.EndYearMonth;
            copy.LimitAmount = this.LimitAmount;
            copy.CreatedAt = this.CreatedAt;
            copy.UpdatedAt = this.UpdatedAt;
            return copy;
        }
    }
}