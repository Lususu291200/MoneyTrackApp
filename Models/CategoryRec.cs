using static MoneyTrack.Models.TransactionRec;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 家計簿で使用するカテゴリ情報を表すクラス。
    /// 各カテゴリのID、名称、種別（Expense／Income）などを保持する。
    /// </summary>
    public class CategoryRec
    {
        /// <summary>
        /// カテゴリID。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// カテゴリ名。
        /// 例：「Food」「Salary」「Utilities」など。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// カテゴリ種別（Expense／Income）。
        /// TransactionType列挙型を使用。
        /// </summary>
        public TransactionType Type { get; set; }

        /// <summary>
        /// BookID
        /// </summary>
        public int BookID { get; set; }

        /// <summary>
        /// デフォルトコンストラクタ。
        /// </summary>
        public CategoryRec()
        {
            this.Name = string.Empty;
            this.Type = TransactionType.Expense;
        }
    }
}
