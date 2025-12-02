using System;
using Microsoft.Data.Sqlite;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 繰り返し予算（RecurringBudgets テーブル）の入出力を担当するハンドラ。
    /// BookRec.RecurringBudgets と DB を同期させる。
    /// </summary>
    public class RecurringBudgetDataHandler : IDataHandler
    {
        /// <summary>
        /// アプリ全体のメモリキャッシュ。
        /// </summary>
        private readonly AppData _appData;

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        /// <param name="appData">アプリ全体の状態を保持する AppData インスタンス。</param>
        public RecurringBudgetDataHandler(AppData appData)
        {
            _appData = appData ?? throw new ArgumentNullException(nameof(appData));
        }

        /// <summary>
        /// RecurringBudgets テーブルの内容を DB から読み込み、
        /// 各 BookRec の RecurringBudgets に反映します。
        /// 読み込み後、すでにロード済みの MonthRec に対して繰り返し予算を適用します。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="bookID">未使用（全ブックを対象に読み込み）。</param>
        public void Load(SqliteConnection conn, int bookID)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));

            const string sql = @"
                SELECT Id, BookID, CategoryId, LimitAmount, StartYearMonth, EndYearMonth,
                       CreatedAt, UpdatedAt
                  FROM RecurringBudgets;";

            using (var cmd = new SqliteCommand(sql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    int bId = reader.GetInt32(reader.GetOrdinal("BookID"));

                    var book = _appData.Books.Find(b => b.BookID == bId);
                    if (book == null)
                    {
                        // 対応する Book が存在しない場合はスキップ
                        continue;
                    }

                    var rec = new RecurringBudgetRec
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("Id")),
                        BookID = bId,
                        CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                        LimitAmount = reader.IsDBNull(reader.GetOrdinal("LimitAmount"))
                            ? 0
                            : Convert.ToDecimal(reader.GetDouble(reader.GetOrdinal("LimitAmount"))),
                        StartYearMonth = reader.GetInt32(reader.GetOrdinal("StartYearMonth")),
                        EndYearMonth = reader.IsDBNull(reader.GetOrdinal("EndYearMonth"))
                            ? (int?)null
                            : reader.GetInt32(reader.GetOrdinal("EndYearMonth")),
                        CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt"))),
                        UpdatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("UpdatedAt")))
                    };

                    book.RecurringBudgets.Add(rec);
                }
            }

            // すでにロード済みの月データがあれば、繰り返し予算を適用する
            foreach (var book in _appData.Books)
            {
                book.ApplyRecurringBudgetsToAllMonths();
            }
        }

        /// <summary>
        /// AppData 内のすべての RecurringBudgetRec を RecurringBudgets テーブルへ保存します。
        /// 単純化のため、いったん全削除してから再 INSERT します。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="tran">現在有効なトランザクション。</param>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (tran == null) throw new ArgumentNullException(nameof(tran));

            using (var cmd = new SqliteCommand("DELETE FROM RecurringBudgets;", conn, tran))
            {
                cmd.ExecuteNonQuery();
            }

            foreach (var book in _appData.Books)
            {
                foreach (var rec in book.RecurringBudgets)
                {
                    InsertRecurringBudget(conn, tran, rec);
                }
            }
        }

        /// <summary>
        /// RecurringBudgets テーブルへ 1 件分の繰り返し予算データを INSERT します。
        /// CreatedAt / UpdatedAt は DB 側で現在日時を設定します。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="tran">現在有効なトランザクション。</param>
        /// <param name="rec">INSERT 対象の繰り返し予算レコード。</param>
        private static void InsertRecurringBudget(SqliteConnection conn, SqliteTransaction tran, RecurringBudgetRec rec)
        {
            const string sql = @"
                INSERT INTO RecurringBudgets
                    (BookID, CategoryId, LimitAmount, StartYearMonth, EndYearMonth,
                     CreatedAt, UpdatedAt)
                VALUES
                    (@BookID, @CategoryId, @LimitAmount, @StartYearMonth, @EndYearMonth,
                     datetime('now','localtime'), datetime('now','localtime'));";

            using (var cmd = new SqliteCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@BookID", rec.BookID);
                cmd.Parameters.AddWithValue("@CategoryId", rec.CategoryId);
                cmd.Parameters.AddWithValue("@LimitAmount", rec.LimitAmount);
                cmd.Parameters.AddWithValue("@StartYearMonth", rec.StartYearMonth);

                if (rec.EndYearMonth.HasValue)
                {
                    cmd.Parameters.AddWithValue("@EndYearMonth", rec.EndYearMonth.Value);
                }
                else
                {
                    cmd.Parameters.AddWithValue("@EndYearMonth", DBNull.Value);
                }

                cmd.ExecuteNonQuery();
            }
        }
    }
}