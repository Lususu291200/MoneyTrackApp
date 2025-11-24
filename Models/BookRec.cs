using System;
using System.Collections.Generic;
using System.Linq;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 1つの家計簿（ブック）を表すクラス。
    /// 各月のデータ（MonthRec）と繰り返し予算を管理する。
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
        private readonly Dictionary<int, MonthRec> _months;

        /// <summary>
        /// このブックに設定されている繰り返し予算一覧。
        /// </summary>
        public List<RecurringBudgetRec> RecurringBudgets { get; private set; }

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public BookRec()
        {
            this._months = new Dictionary<int, MonthRec>();
            this.Name = string.Empty;
            this.RecurringBudgets = new List<RecurringBudgetRec>();
        }

        /// <summary>
        /// 指定した年月の MonthRec を取得します。
        /// 未ロードの場合は DB からロードし、存在しなければ新規作成します。
        /// 取得後、繰り返し予算を適用します。
        /// </summary>
        /// <param name="yearMonth">対象年月（例: 202511）</param>
        /// <returns>対象年月の MonthRec インスタンス</returns>
        public MonthRec GetOrLoadMonth(int yearMonth)
        {
            if (_months.TryGetValue(yearMonth, out var rec))
            {
                ApplyRecurringBudgetsToMonth(rec);
                return rec;
            }

            // DBからロード（現状は仮実装）
            rec = LoadMonthFromDatabase(yearMonth);

            if (rec == null)
            {
                rec = new MonthRec(yearMonth);
            }

            _months[yearMonth] = rec;

            // 繰り返し予算を適用
            ApplyRecurringBudgetsToMonth(rec);

            return rec;
        }

        /// <summary>
        /// すべての月データを取得します。
        /// </summary>
        /// <returns>すべての MonthRec の列挙</returns>
        public IEnumerable<MonthRec> GetAllMonths()
        {
            return this._months.Values;
        }

        /// <summary>
        /// すべての月に含まれるトランザクションを取得します。
        /// </summary>
        /// <returns>全トランザクションの列挙</returns>
        public IEnumerable<TransactionRec> GetAllTransactions()
        {
            return _months.Values.SelectMany(m => m.Transactions);
        }

        /// <summary>
        /// 現在存在するトランザクションID（負の値）の中で最小の値を取得し、
        /// それより小さい新しい負のIDを生成します。
        /// </summary>
        /// <returns>新しい一時トランザクションID（負の値）</returns>
        public int GenerateNewTemporaryTransactionID()
        {
            var allTransactions = GetAllTransactions();

            var negativeIds = allTransactions
                .Select(t => t.Id)
                .Where(id => id < 0)
                .ToList();

            int newId = -1;

            if (negativeIds.Any())
            {
                int minId = negativeIds.Min();
                newId = minId - 1;
            }

            return newId;
        }

        /// <summary>
        /// 指定された年月のデータを削除します。
        /// </summary>
        /// <param name="yearMonth">削除対象の年月</param>
        public void RemoveMonth(int yearMonth)
        {
            if (this._months.ContainsKey(yearMonth))
            {
                this._months.Remove(yearMonth);
            }
        }

        /// <summary>
        /// DB から指定月のデータをロードします。
        /// （現時点では仮実装。必要に応じて Repository に委譲する）
        /// </summary>
        /// <param name="yearMonth">対象年月</param>
        /// <returns>ロードされた MonthRec。存在しなければ null。</returns>
        private MonthRec LoadMonthFromDatabase(int yearMonth)
        {
            var month = new MonthRec(yearMonth);
            return month;
        }

        /// <summary>
        /// 取引IDから該当する TransactionRec を取得します。
        /// 全月のデータから検索します。
        /// </summary>
        /// <param name="id">トランザクションID</param>
        /// <returns>該当する TransactionRec。存在しない場合は null。</returns>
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
        /// <param name="transactionId">削除対象のトランザクションID</param>
        /// <returns>true: 削除成功 / false: 該当データなし</returns>
        public bool DeleteTransactionById(int transactionId)
        {
            foreach (var month in _months.Values)
            {
                int removed = month.Transactions.RemoveAll(t => t.Id == transactionId);
                if (removed > 0)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 指定した月に対して、繰り返し予算の定義から BudgetRec を生成・適用します。
        /// 単月予算が存在するカテゴリは優先し、繰り返し予算は上書きしません。
        /// </summary>
        /// <param name="month">対象月の MonthRec</param>
        public void ApplyRecurringBudgetsToMonth(MonthRec month)
        {
            if (month == null) return;

            int ym = month.YearMonth;

            foreach (var r in RecurringBudgets)
            {
                // 対象月に含まれるか判定
                if (r.StartYearMonth > ym) continue;
                if (r.EndYearMonth.HasValue && r.EndYearMonth.Value < ym) continue;

                // すでに単月予算があるカテゴリは優先（繰り返し予算は適用しない）
                bool hasDirectBudget =
                    month.Budgets.Exists(b => !b.IsRecurring && b.CategoryId == r.CategoryId);

                if (hasDirectBudget)
                {
                    // 単月予算優先のため、このカテゴリの繰返予算行は削除しておく
                    month.Budgets.RemoveAll(b => b.IsRecurring && b.CategoryId == r.CategoryId);
                    continue;
                }

                // 既存の繰返予算行は一旦削除してから再生成
                month.Budgets.RemoveAll(b => b.IsRecurring && b.CategoryId == r.CategoryId);

                var budget = new BudgetRec
                {
                    YearMonth = ym,
                    BookID = this.BookID,
                    CategoryId = r.CategoryId,
                    LimitAmount = r.LimitAmount,
                    UsedAmount = 0,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    IsRecurring = true,
                    RecurringId = r.Id
                };

                month.Budgets.Add(budget);
            }
        }

        /// <summary>
        /// すでにメモリ上に存在するすべての月に対して、
        /// 繰り返し予算を適用し直します。
        /// </summary>
        public void ApplyRecurringBudgetsToAllMonths()
        {
            foreach (var m in _months.Values)
            {
                ApplyRecurringBudgetsToMonth(m);
            }
        }

        /// <summary>
        /// すべての月から「単月予算（IsRecurring == false）」のみを削除します。
        /// 繰返予算由来の BudgetRec は残す。
        /// </summary>
        public void ClearAllNonRecurringBudgets()
        {
            foreach (var m in _months.Values)
            {
                m.Budgets.RemoveAll(b => !b.IsRecurring);
            }
        }

        /// <summary>
        /// YosanGrid で定義された単月予算定義（期間）をもとに、
        /// 各月の BudgetRec（IsRecurring == false）を生成する。
        /// 1行の定義につき StartYearMonth〜EndYearMonth の各月に1レコードずつ作成する。
        /// </summary>
        /// <param name="defs">単月予算定義一覧</param>
        public void ApplyNonRecurringBudgetDefinitions(List<RecurringBudgetRec> defs)
        {
            if (defs == null) return;

            foreach (var def in defs)
            {
                int startYm = def.StartYearMonth;
                int endYm = def.EndYearMonth ?? def.StartYearMonth;

                if (startYm <= 0 || endYm <= 0) continue;
                if (endYm < startYm) endYm = startYm;

                int currentYm = startYm;
                while (currentYm <= endYm)
                {
                    MonthRec month = GetOrLoadMonth(currentYm);

                    // 同じカテゴリの既存単月予算を削除
                    month.Budgets.RemoveAll(b => !b.IsRecurring && b.CategoryId == def.CategoryId);

                    // 同じカテゴリの繰返予算由来の行があれば削除（単月優先）
                    month.Budgets.RemoveAll(b => b.IsRecurring && b.CategoryId == def.CategoryId);

                    var budget = new BudgetRec
                    {
                        YearMonth = currentYm,
                        BookID = this.BookID,
                        CategoryId = def.CategoryId,
                        LimitAmount = def.LimitAmount,
                        UsedAmount = 0,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now,
                        IsRecurring = false,
                        RecurringId = null
                    };

                    month.Budgets.Add(budget);

                    currentYm = AddMonth(currentYm, 1);
                }
            }
        }

        /// <summary>
        /// yyyyMM 形式の年月に対して、月を加算する。
        /// </summary>
        private int AddMonth(int yearMonth, int add)
        {
            int year = yearMonth / 100;
            int month = yearMonth % 100;

            month += add;
            while (month > 12)
            {
                month -= 12;
                year++;
            }

            while (month < 1)
            {
                month += 12;
                year--;
            }

            return year * 100 + month;
        }

        /// <summary>
        /// 収入取引のみを全月から取得する。
        /// （IsDeleted = false のみ対象）
        /// </summary>
        public IEnumerable<TransactionRec> GetAllIncomes()
        {
            foreach (var month in _months.Values)
            {
                foreach (var t in month.Transactions)
                {
                    if (!t.IsDeleted &&
                        t.Type == TransactionRec.TransactionType.Income)
                    {
                        yield return t;
                    }
                }
            }
        }
    }
}