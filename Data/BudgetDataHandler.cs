using System;
using Microsoft.Data.Sqlite;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 予算データ（Budgetsテーブル）の入出力を担当するハンドラ。
    /// MonthRec.Budgets と DB を同期させる。
    /// </summary>
    public class BudgetDataHandler : IDataHandler
    {
        /// <summary>
        /// アプリ全体のメモリキャッシュ。
        /// </summary>
        private readonly AppData _appData;

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        /// <param name="appData">AppDataインスタンス</param>
        public BudgetDataHandler(AppData appData)
        {
            _appData = appData ?? throw new ArgumentNullException(nameof(appData));
        }

        /// <summary>
        /// Budgetsテーブルの内容をDBから読み込み、AppDataの各BookRec, MonthRecへ反映する。
        /// </summary>
        public void Load(SqliteConnection conn, int BookID)
        {
            const string sql = @"
                SELECT Id, YearMonth, BookID, CategoryId, LimitAmount, UsedAmount, CreatedAt, UpdatedAt
                  FROM Budgets;";

            using (var cmd = new SqliteCommand(sql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    int bookId = reader.GetInt32(reader.GetOrdinal("BookID"));
                    int yearMonth = reader.GetInt32(reader.GetOrdinal("YearMonth"));

                    var book = _appData.Books.Find(b => b.BookID == bookId);
                    if (book == null)
                    {
                        continue;
                    }

                    var month = book.GetOrLoadMonth(yearMonth);

                    var rec = new BudgetRec
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("Id")),
                        YearMonth = yearMonth,
                        BookID = bookId,
                        CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                        LimitAmount = reader.IsDBNull(reader.GetOrdinal("LimitAmount"))
                            ? 0
                            : Convert.ToDecimal(reader.GetDouble(reader.GetOrdinal("LimitAmount"))),
                        UsedAmount = reader.IsDBNull(reader.GetOrdinal("UsedAmount"))
                            ? 0
                            : Convert.ToDecimal(reader.GetDouble(reader.GetOrdinal("UsedAmount"))),
                        CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt"))),
                        UpdatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("UpdatedAt"))),
                        IsRecurring = false,
                        RecurringId = null
                    };

                    month.AddBudget(rec);
                }
            }
        }

        /// <summary>
        /// AppData内の全てのBudgetRecをBudgetsテーブルへ保存する。
        /// 単純化のため、いったん全削除してから再INSERTする。
        /// 繰り返し予算から自動生成された行（IsRecurring == true）は DB に保存しない。
        /// </summary>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            using (var cmd = new SqliteCommand("DELETE FROM Budgets;", conn, tran))
            {
                cmd.ExecuteNonQuery();
            }

            foreach (var book in _appData.Books)
            {
                foreach (var month in book.GetAllMonths())
                {
                    foreach (var budget in month.Budgets)
                    {
                        // 繰り返し予算から自動生成された行は Budgets テーブルには保存しない
                        if (budget.IsRecurring)
                        {
                            continue;
                        }

                        InsertBudget(conn, tran, budget);
                    }
                }
            }
        }

        /// <summary>
        /// Budgetsテーブルへ1件分の予算データをINSERTする。
        /// </summary>
        private static void InsertBudget(SqliteConnection conn, SqliteTransaction tran, BudgetRec rec)
        {
            const string sql = @"
                INSERT INTO Budgets
                    (YearMonth, BookID, CategoryId, LimitAmount, UsedAmount, CreatedAt, UpdatedAt)
                VALUES
                    (@YearMonth, @BookID, @CategoryId, @LimitAmount, @UsedAmount,
                     datetime('now','localtime'), datetime('now','localtime'));";

            using (var cmd = new SqliteCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@YearMonth", rec.YearMonth);
                cmd.Parameters.AddWithValue("@BookID", rec.BookID);
                cmd.Parameters.AddWithValue("@CategoryId", rec.CategoryId);
                cmd.Parameters.AddWithValue("@LimitAmount", rec.LimitAmount);
                cmd.Parameters.AddWithValue("@UsedAmount", rec.UsedAmount);
                cmd.ExecuteNonQuery();
            }
        }
    }
}