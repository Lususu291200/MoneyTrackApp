using System;
using System.Collections.Generic;
using System.Linq;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 1つの家計簿（ブック）を表すクラス。
    /// 各月のデータ（MonthDoc）を管理する。
    /// </summary>
    public class BookRec
    {
        /// <summary>
        /// ブックID。
        /// </summary>
        public int BookID { get; set; }

        /// <summary>
        /// ブック名。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 月ごとのデータを保持するディクショナリ。
        /// キーは年月（例: 202511）。
        /// </summary>
        private Dictionary<int, MonthRec> _months;

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public BookRec()
        {
            this._months = new Dictionary<int, MonthRec>();
            this.Name = string.Empty;
        }

        /// <summary>
        /// 指定した年月のMonthDocを取得。
        /// 未ロードの場合はDBからロードし、存在しなければ新規作成する。
        /// </summary>
        public MonthRec GetOrLoadMonth(int yearMonth)
        {
            // メモリ上に存在するならそのまま返す
            if (_months.TryGetValue(yearMonth, out var rec))
            {
                return rec;
            }

            // DBからロード
            rec = LoadMonthFromDatabase(yearMonth);

            // DBに存在しない場合は新規作成
            if (rec == null)
            {
                rec = new MonthRec(yearMonth);
            }

            // メモリに登録
            _months[yearMonth] = rec;

            return rec;
        }

        /// <summary>
        /// すべての月データを取得。
        /// </summary>
        public IEnumerable<MonthRec> GetAllMonths()
        {
            return this._months.Values;
        }

        /// <summary>
        /// すべての月に含まれるトランザクションを取得する。
        /// </summary>
        public IEnumerable<TransactionRec> GetAllTransactions()
        {
            return _months.Values.SelectMany(m => m.Transactions);
        }

        /// <summary>
        /// 現在存在するトランザクションID（負の値）の中で最小の値を取得し、
        /// それより小さい新しい負のIDを生成する。
        /// </summary>
        public int GenerateNewTemporaryTransactionID()
        {
            // すべてのトランザクションを取得
            var allTransactions = GetAllTransactions();

            // 既存の負のIDを取得
            var negativeIds = allTransactions
                .Select(t => t.Id)
                .Where(id => id < 0)
                .ToList();

            // 一つも負のIDがない場合は -1 から始める
            int newId = -1;

            if (negativeIds.Any())
            {
                // 負のIDの中で最小値（例: -3, -5, -10 → -10）
                int minId = negativeIds.Min();
                newId = minId - 1; // さらに小さいIDを生成（例: -10 → -11）
            }

            return newId;
        }

        /// <summary>
        /// 指定された年月のデータを削除。
        /// </summary>
        public void RemoveMonth(int yearMonth)
        {
            if (this._months.ContainsKey(yearMonth))
            {
                this._months.Remove(yearMonth);
            }
        }

        /// <summary>
        /// DBから指定月のデータをロードする。
        /// （実際のDB処理はRepositoryに委譲する想定）
        /// </summary>
        private MonthRec LoadMonthFromDatabase(int yearMonth)
        {
            // 仮実装：実際は MonthRepository からロードする
            var month = new MonthRec(yearMonth);
            // ここで TransactionRepository / BudgetRepository からデータを読み込む処理を追加予定。
            return month;
        }

        /// <summary>
        /// 取引IDから該当するTransactionRecを取得します。
        /// 全月のデータから検索します。
        /// </summary>
        public TransactionRec GetTransactionById(int id)
        {
            foreach (var month in _months.Values)
            {
                var rec = month.Transactions.Find(t => t.Id == id);
                if (rec != null)
                    return rec;
            }
            return null;
        }

        /// <summary>
        /// 指定した取引IDのレコードを削除します。
        /// 対応する月を検索し、該当データのみを削除します。
        /// </summary>
        public bool DeleteTransactionById(int transactionId)
        {
            foreach (var month in _months.Values)
            {
                int removed = month.Transactions.RemoveAll(t => t.Id == transactionId);
                if (removed > 0)
                    return true; // 削除成功
            }

            return false; // 該当データなし
        }
    }
}
