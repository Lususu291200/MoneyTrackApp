using System;
using System.Collections.Generic;

namespace MoneyTrack.Models
{
    /// <summary>
    /// 1ヶ月分の家計データを表すクラス。
    /// 取引（Transaction）と予算（Budget）を保持する。
    /// </summary>
    public class MonthRec
    {
        /// <summary>
        /// 年月（例: 202511）。
        /// </summary>
        public int YearMonth { get; private set; }

        /// <summary>
        /// 当月の取引一覧。
        /// </summary>
        public List<TransactionRec> Transactions { get; private set; }

        /// <summary>
        /// 当月の予算一覧。
        /// </summary>
        public List<BudgetRec> Budgets { get; private set; }

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        public MonthRec(int yearMonth)
        {
            this.YearMonth = yearMonth;
            this.Transactions = new List<TransactionRec>();
            this.Budgets = new List<BudgetRec>();
        }

        /// <summary>
        /// データを初期化する。
        /// </summary>
        public void Clear()
        {
            this.Transactions.Clear();
            this.Budgets.Clear();
        }

        /// <summary>
        /// 取引を追加する。
        /// </summary>
        public void AddTransaction(TransactionRec rec)
        {
            this.Transactions.Add(rec);
        }

        /// <summary>
        /// 予算を追加する。
        /// </summary>
        public void AddBudget(BudgetRec rec)
        {
            this.Budgets.Add(rec);
        }

        /// <summary>
        /// 指定したIDの取引を削除する。
        /// </summary>
        public void RemoveTransaction(int transactionId)
        {
            this.Transactions.RemoveAll(t => t.Id == transactionId);
        }

        /// <summary>
        /// 指定したIDの予算を削除する。
        /// </summary>
        public void RemoveBudget(int budgetId)
        {
            this.Budgets.RemoveAll(b => b.Id == budgetId);
        }
    }
}
