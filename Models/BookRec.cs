using System;
using System.Collections.Generic;
using System.Linq;
using MoneyTrack.AppResources;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 1つの家計簿（ブック）を表すクラス。
    /// 各月のデータ、予算、固定金額をまとめて管理する。
    /// </summary>
    public class BookRec
    {
        #region プロパティ・フィールド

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
        /// このブックに設定されている固定金額一覧。
        /// </summary>
        public List<FixedAmountRec> FixedAmounts { get; private set; }

        #endregion

        #region コンストラクタ

        /// <summary>
        /// コンストラクタ。
        /// 月データと予算・固定金額リストを初期化する。
        /// </summary>
        public BookRec()
        {
            this._months = new Dictionary<int, MonthRec>();
            this.Name = string.Empty;
            this.RecurringBudgets = new List<RecurringBudgetRec>();
            this.FixedAmounts = new List<FixedAmountRec>();
        }

        #endregion

        #region 月データの取得・管理

        /// <summary>
        /// 指定年月の MonthRec を取得する。
        /// 未ロードなら DB からロードし、なければ新規作成して登録する。
        /// 取得後に繰り返し予算を適用する。
        /// </summary>
        /// <param name="yearMonth">対象年月（例: 202511）。</param>
        public MonthRec GetOrLoadMonth(int yearMonth)
        {
            MonthRec rec;
            if (_months.TryGetValue(yearMonth, out rec))
            {
                // すでにメモリ上にある月にも、毎回繰り返し予算を適用する
                ApplyRecurringBudgetsToMonth(rec);
                return rec;
            }

            // DBからロード（現状は仮実装）
            rec = LoadMonthFromDatabase(yearMonth);

            if (rec == null)
            {
                // DBに存在しなければ新規の MonthRec を作成
                rec = new MonthRec(yearMonth);
            }

            _months[yearMonth] = rec;

            // 新規ロードした月にも繰り返し予算を適用
            ApplyRecurringBudgetsToMonth(rec);

            return rec;
        }

        /// <summary>
        /// すべての月データを列挙する。
        /// </summary>
        public IEnumerable<MonthRec> GetAllMonths()
        {
            return this._months.Values;
        }

        /// <summary>
        /// 指定された年月の月データを削除する。
        /// </summary>
        /// <param name="yearMonth">削除対象の年月。</param>
        public void RemoveMonth(int yearMonth)
        {
            if (this._months.ContainsKey(yearMonth))
            {
                this._months.Remove(yearMonth);
            }
        }

        /// <summary>
        /// DB から指定月のデータをロードする。
        /// （現時点では仮実装。必要に応じて Repository に委譲する。） 
        /// </summary>
        private MonthRec LoadMonthFromDatabase(int yearMonth)
        {
            // ここではダミーで空の MonthRec を返す
            MonthRec month = new MonthRec(yearMonth);
            return month;
        }

        /// <summary>
        /// yyyyMM 形式の年月に対して、指定分の月を加算する。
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

        #endregion

        #region 取引アクセス系

        /// <summary>
        /// すべての月に含まれるトランザクションを列挙する。
        /// </summary>
        public IEnumerable<TransactionRec> GetAllTransactions()
        {
            return _months.Values.SelectMany(m => m.Transactions);
        }

        /// <summary>
        /// 既存の負のトランザクションIDの中で最小値を調べ、
        /// それより小さい新しい負の一時IDを発行する。
        /// </summary>
        public int GenerateNewTemporaryTransactionID()
        {
            IEnumerable<TransactionRec> allTransactions = GetAllTransactions();

            List<int> negativeIds = allTransactions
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
        /// トランザクションIDから該当レコードを検索する。
        /// 全月のデータを対象に検索する。
        /// </summary>
        public TransactionRec GetTransactionById(int id)
        {
            foreach (MonthRec month in _months.Values)
            {
                TransactionRec rec = month.Transactions.Find(t => t.Id == id);
                if (rec != null)
                {
                    return rec;
                }
            }
            return null;
        }

        /// <summary>
        /// 指定トランザクションIDのレコードを削除する。
        /// 対応する月を探し、該当データのみ Remove する。
        /// </summary>
        /// <returns>true: 削除成功 / false: 該当なし。</returns>
        public bool DeleteTransactionById(int transactionId)
        {
            foreach (MonthRec month in _months.Values)
            {
                int removed = month.Transactions.RemoveAll(t => t.Id == transactionId);
                if (removed > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 収入取引のみを全月から列挙する。
        /// IsDeleted = false のものだけを対象とする。
        /// </summary>
        public IEnumerable<TransactionRec> GetAllIncomes()
        {
            foreach (MonthRec month in _months.Values)
            {
                foreach (TransactionRec t in month.Transactions)
                {
                    if (!t.IsDeleted &&
                        t.Type == TransactionRec.TransactionType.Income)
                    {
                        yield return t;
                    }
                }
            }
        }

        #endregion

        #region 繰り返し予算／単月予算

        /// <summary>
        /// 1つの月に対して繰り返し予算を適用する。
        /// 単月予算が存在するカテゴリは優先し、繰り返し予算は上書きしない。
        /// </summary>
        public void ApplyRecurringBudgetsToMonth(MonthRec month)
        {
            if (month == null)
            {
                return;
            }

            int ym = month.YearMonth;

            foreach (RecurringBudgetRec r in RecurringBudgets)
            {
                // 開始月より前ならスキップ
                if (r.StartYearMonth > ym)
                {
                    continue;
                }

                // 終了月があり、かつ対象月より前ならスキップ
                if (r.EndYearMonth.HasValue && r.EndYearMonth.Value < ym)
                {
                    continue;
                }

                // 単月予算がすでにあればそれを優先する
                bool hasDirectBudget =
                    month.Budgets.Exists(b => !b.IsRecurring && b.CategoryId == r.CategoryId);

                if (hasDirectBudget)
                {
                    // 既存の繰り返し予算だけを一旦クリアしてから、単月予算を残す
                    month.Budgets.RemoveAll(b => b.IsRecurring && b.CategoryId == r.CategoryId);
                    continue;
                }

                // 同じカテゴリの既存繰り返し予算を削除して差し替える
                month.Budgets.RemoveAll(b => b.IsRecurring && b.CategoryId == r.CategoryId);

                BudgetRec budget = new BudgetRec();
                budget.YearMonth = ym;
                budget.BookID = this.BookID;
                budget.CategoryId = r.CategoryId;
                budget.LimitAmount = r.LimitAmount;
                budget.UsedAmount = 0;
                budget.CreatedAt = DateTime.Now;
                budget.UpdatedAt = DateTime.Now;
                budget.IsRecurring = true;
                budget.RecurringId = r.Id;

                month.Budgets.Add(budget);
            }
        }

        /// <summary>
        /// メモリ上に存在する全ての月に対して、
        /// 繰り返し予算の適用し直しを行う。
        /// </summary>
        public void ApplyRecurringBudgetsToAllMonths()
        {
            foreach (MonthRec m in _months.Values)
            {
                ApplyRecurringBudgetsToMonth(m);
            }
        }

        /// <summary>
        /// 全ての月から「単月予算（IsRecurring == false）」のみ削除する。
        /// 繰り返し予算由来の BudgetRec は残す。
        /// </summary>
        public void ClearAllNonRecurringBudgets()
        {
            foreach (MonthRec m in _months.Values)
            {
                m.Budgets.RemoveAll(b => !b.IsRecurring);
            }
        }

        /// <summary>
        /// 単月予算定義（期間付き）をもとに、
        /// 各月の BudgetRec（IsRecurring == false）を生成する。
        /// 1定義につき、期間内の各月に1レコードずつ作成する。
        /// </summary>
        public void ApplyNonRecurringBudgetDefinitions(List<RecurringBudgetRec> defs)
        {
            if (defs == null)
            {
                return;
            }

            foreach (RecurringBudgetRec def in defs)
            {
                int startYm = def.StartYearMonth;
                int endYm = def.EndYearMonth ?? def.StartYearMonth;

                // 年月が不正ならスキップ
                if (startYm <= 0 || endYm <= 0)
                {
                    continue;
                }

                // 終了年月が開始年月より小さい場合は開始年月に揃える
                if (endYm < startYm)
                {
                    endYm = startYm;
                }

                int currentYm = startYm;
                while (currentYm <= endYm)
                {
                    // 対象月を取得または作成
                    MonthRec month = GetOrLoadMonth(currentYm);

                    // 既存の単月予算・繰り返し予算は一旦クリアして差し替える
                    month.Budgets.RemoveAll(b => !b.IsRecurring && b.CategoryId == def.CategoryId);
                    month.Budgets.RemoveAll(b => b.IsRecurring && b.CategoryId == def.CategoryId);

                    BudgetRec budget = new BudgetRec();
                    budget.YearMonth = currentYm;
                    budget.BookID = this.BookID;
                    budget.CategoryId = def.CategoryId;
                    budget.LimitAmount = def.LimitAmount;
                    budget.UsedAmount = 0;
                    budget.CreatedAt = DateTime.Now;
                    budget.UpdatedAt = DateTime.Now;
                    budget.IsRecurring = false;
                    budget.RecurringId = null;

                    month.Budgets.Add(budget);

                    // 次の月へ
                    currentYm = AddMonth(currentYm, 1);
                }
            }
        }

        #endregion

        #region 固定金額と対応する取引の再構成

        /// <summary>
        /// 固定金額定義の変更をもとに、対応する取引を
        /// 「全削除してから全て再生成」する。
        /// oldDefs が前回の定義、newDefs が今回の定義。
        /// </summary>
        public void RebuildFixedAmountTransactions(
            List<FixedAmountRec> oldDefs,
            List<FixedAmountRec> newDefs)
        {
            DateTime now = DateTime.Now;

            // 旧定義に対応する取引を削除（IsDeleted = true）にする
            if (oldDefs != null)
            {
                foreach (FixedAmountRec def in oldDefs)
                {
                    int startYm = def.StartYearMonth;
                    int endYm = def.EndYearMonth ?? def.StartYearMonth;

                    if (startYm <= 0 || endYm <= 0)
                    {
                        continue;
                    }

                    int ym = startYm;
                    while (ym <= endYm)
                    {
                        int year = ym / 100;
                        int month = ym % 100;
                        int day = def.DayOfMonth;

                        // 存在する日付のみ処理
                        if (day >= 1 && day <= DateTime.DaysInMonth(year, month))
                        {
                            DateTime date = new DateTime(year, month, day);

                            MonthRec m;
                            if (_months.TryGetValue(ym, out m))
                            {
                                // 後ろから順にチェックして、条件に合致する取引を論理削除
                                for (int i = m.Transactions.Count - 1; i >= 0; i--)
                                {
                                    TransactionRec t = m.Transactions[i];

                                    if (t.IsDeleted)
                                    {
                                        continue;
                                    }

                                    if (t.Date.Date == date.Date &&
                                        t.ItemName == def.ItemName &&
                                        t.CategoryId == def.CategoryId &&
                                        t.Amount == def.Amount &&
                                        (t.PaymentMethod ?? string.Empty) == (def.PaymentMethod ?? string.Empty))
                                    {
                                        t.IsDeleted = true;
                                        t.IsEdited = true;
                                        t.IsFromFixedAmount = false;
                                        t.UpdatedAt = now;
                                    }
                                }
                            }
                        }

                        ym = AddMonth(ym, 1);
                    }
                }
            }

            // 新定義に基づき取引を再生成する
            if (newDefs != null)
            {
                foreach (FixedAmountRec def in newDefs)
                {
                    int startYm = def.StartYearMonth;
                    int endYm = def.EndYearMonth ?? def.StartYearMonth;

                    if (startYm <= 0 || endYm <= 0)
                    {
                        continue;
                    }

                    int ym = startYm;
                    while (ym <= endYm)
                    {
                        int year = ym / 100;
                        int month = ym % 100;
                        int day = def.DayOfMonth;

                        // 存在する日付のみ生成
                        if (day >= 1 && day <= DateTime.DaysInMonth(year, month))
                        {
                            DateTime date = new DateTime(year, month, day);

                            MonthRec m = GetOrLoadMonth(ym);

                            TransactionRec rec = new TransactionRec();
                            rec.Id = GenerateNewTemporaryTransactionID();
                            rec.BookID = this.BookID;
                            rec.Date = date;
                            rec.ItemName = def.ItemName;
                            rec.CategoryId = def.CategoryId;
                            rec.Amount = def.Amount;

                            // 支払方法が未設定なら現金扱い
                            string payment = def.PaymentMethod;
                            if (string.IsNullOrEmpty(payment))
                            {
                                payment = AppText.PaymentMethod_Cash;
                            }

                            // カテゴリ種別に応じて収入／支出を判定
                            TransactionRec.TransactionType tType = TransactionRec.TransactionType.Expense;

                            foreach (CategoryRec c in AppData.Instance.Categories.Values)
                            {
                                if (c.Id == def.CategoryId)
                                {
                                    if (c.Type == TransactionRec.TransactionType.Income)
                                    {
                                        // 収入カテゴリの場合、支払方法は常に現金扱い
                                        tType = TransactionRec.TransactionType.Income;
                                        payment = AppText.PaymentMethod_Cash;
                                    }
                                    else
                                    {
                                        tType = TransactionRec.TransactionType.Expense;
                                    }
                                    break;
                                }
                            }

                            rec.PaymentMethod = payment;
                            rec.Type = tType;
                            rec.CreatedAt = now;
                            rec.UpdatedAt = now;
                            rec.IsDeleted = false;
                            rec.IsEdited = true;
                            rec.IsFromFixedAmount = true;

                            m.Transactions.Add(rec);
                        }

                        ym = AddMonth(ym, 1);
                    }
                }
            }
        }

        /// <summary>
        /// 現在の FixedAmounts の内容から、該当する取引に
        /// IsFromFixedAmount フラグを付与する。
        /// DBロード直後に呼び出すことを想定。
        /// </summary>
        public void MarkFixedAmountTransactionsFromDefinitions()
        {
            foreach (FixedAmountRec def in FixedAmounts)
            {
                int startYm = def.StartYearMonth;
                int endYm = def.EndYearMonth ?? def.StartYearMonth;

                if (startYm <= 0 || endYm <= 0)
                {
                    continue;
                }

                int ym = startYm;
                while (ym <= endYm)
                {
                    int year = ym / 100;
                    int month = ym % 100;
                    int day = def.DayOfMonth;

                    // 実在する日付のみ対象
                    if (day >= 1 && day <= DateTime.DaysInMonth(year, month))
                    {
                        DateTime date = new DateTime(year, month, day);

                        MonthRec m;
                        if (_months.TryGetValue(ym, out m))
                        {
                            // 同じ日付・カテゴリ・金額の取引にフラグを付与
                            for (int i = 0; i < m.Transactions.Count; i++)
                            {
                                TransactionRec t = m.Transactions[i];

                                if (t.IsDeleted)
                                {
                                    continue;
                                }

                                if (t.Date.Date == date.Date &&
                                    t.ItemName == def.ItemName &&
                                    t.CategoryId == def.CategoryId &&
                                    t.Amount == def.Amount)
                                {
                                    t.IsFromFixedAmount = true;
                                }
                            }
                        }
                    }

                    ym = AddMonth(ym, 1);
                }
            }
        }

        #endregion
    }
}