using System;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 固定金額（毎月同じ金額の取引）を定義するクラス。
    /// 開始年月～終了年月の期間において、
    /// 毎月同じ日付・カテゴリ・金額で取引を自動生成する。
    /// </summary>
    public class FixedAmountRec
    {
        #region プロパティ

        /// <summary>
        /// 固定金額ID（DB保存時に発番される）。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 対象ブックID。
        /// </summary>
        public int BookID { get; set; }

        /// <summary>
        /// 開始年月（yyyyMM、例: 202511）。
        /// </summary>
        public int StartYearMonth { get; set; }

        /// <summary>
        /// 終了年月（yyyyMM）。
        /// null の場合は StartYearMonth と同じ扱い。
        /// </summary>
        public int? EndYearMonth { get; set; }

        /// <summary>
        /// 毎月の発生日（1～31）。
        /// 実際の月に存在しない日付はスキップされる。
        /// </summary>
        public int DayOfMonth { get; set; }

        /// <summary>
        /// カテゴリID。
        /// 収入カテゴリなら収入取引、支出カテゴリなら支出取引が生成される。
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// 取引名（品目名）。
        /// 生成される取引の ItemName に反映される。
        /// </summary>
        public string ItemName { get; set; }

        /// <summary>
        /// 金額。
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// 支払方法。
        /// 未設定の場合は現金扱い（AppText.PaymentMethod_Cash）となる。
        /// </summary>
        public string PaymentMethod { get; set; }

        /// <summary>
        /// 作成日時。
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 更新日時。
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        #endregion

        #region コンストラクタ

        /// <summary>
        /// デフォルトコンストラクタ。
        /// 文字列プロパティを空文字で初期化する。
        /// </summary>
        public FixedAmountRec()
        {
            this.ItemName = string.Empty;
            this.PaymentMethod = string.Empty;
        }

        #endregion

        #region メソッド

        /// <summary>
        /// このインスタンスの内容をコピーした新しい FixedAmountRec を生成する。
        /// </summary>
        /// <returns>同じ値を持つ新しいインスタンス。</returns>
        public FixedAmountRec Clone()
        {
            FixedAmountRec copy = new FixedAmountRec();
            copy.Id = this.Id;
            copy.BookID = this.BookID;
            copy.StartYearMonth = this.StartYearMonth;
            copy.EndYearMonth = this.EndYearMonth;
            copy.DayOfMonth = this.DayOfMonth;
            copy.CategoryId = this.CategoryId;
            copy.ItemName = this.ItemName;
            copy.Amount = this.Amount;
            copy.PaymentMethod = this.PaymentMethod;
            copy.CreatedAt = this.CreatedAt;
            copy.UpdatedAt = this.UpdatedAt;
            return copy;
        }

        #endregion
    }
}