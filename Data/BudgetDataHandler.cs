using System;
using Microsoft.Data.Sqlite;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 予算データ（Budgets テーブル）の入出力を担当するハンドラ。
    /// MonthRec.Budgets と DB の内容を同期させる。
    /// </summary>
    public class BudgetDataHandler : IDataHandler
    {
        #region フィールド

        /// <summary>
        /// アプリ全体のメモリキャッシュ。
        /// 読み込んだ BudgetRec を BookRec／MonthRec に展開する際に利用する。
        /// </summary>
        private readonly AppData _appData;

        #endregion

        #region コンストラクタ

        /// <summary>
        /// BudgetDataHandler クラスの新しいインスタンスを生成する。
        /// </summary>
        /// <param name="appData">アプリ全体のデータを保持する AppData インスタンス。</param>
        public BudgetDataHandler(AppData appData)
        {
            _appData = appData ?? throw new ArgumentNullException(nameof(appData));
        }

        #endregion

        #region IDataHandler 実装

        /// <summary>
        /// Budgets テーブルの内容を DB から読み込み、
        /// AppData の各 BookRec / MonthRec へ BudgetRec を展開する。
        /// IDataHandler の仕様上 BookID を受け取るが、本ハンドラでは全件読み込みのため使用しない。
        /// </summary>
        /// <param name="conn">Open 済みの SQLite 接続。</param>
        /// <param name="BookID">未使用の BookID 引数（全ブック分を読み込むため）。</param>
        public void Load(SqliteConnection conn, int BookID)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));

            const string sql = @"
                SELECT Id, YearMonth, BookID, CategoryId, LimitAmount, UsedAmount, CreatedAt, UpdatedAt
                  FROM Budgets;";

            using (var cmd = new SqliteCommand(sql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    // 対象ブックと年月を特定
                    int bookId = reader.GetInt32(reader.GetOrdinal("BookID"));
                    int yearMonth = reader.GetInt32(reader.GetOrdinal("YearMonth"));

                    var book = _appData.Books.Find(b => b.BookID == bookId);
                    if (book == null)
                    {
                        // AppData に存在しない BookID のレコードは無視する
                        continue;
                    }

                    // 対象月の MonthRec を取得（なければ作成）
                    var month = book.GetOrLoadMonth(yearMonth);

                    // DB の 1 レコード分を BudgetRec に詰め替え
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

                    // 月別の予算リストへ追加
                    month.AddBudget(rec);
                }
            }
        }

        /// <summary>
        /// AppData 内の全ての BudgetRec を Budgets テーブルへ保存する。
        /// 単純化のため、Budgets を全削除した後に非 IsRecurring 行のみを再 INSERT する。
        /// 繰り返し予算から自動生成された行（IsRecurring == true）は DB には保存しない。
        /// </summary>
        /// <param name="conn">トランザクション開始済みの SQLite 接続。</param>
        /// <param name="tran">使用中のトランザクション。</param>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (tran == null) throw new ArgumentNullException(nameof(tran));

            // 既存の Budgets を一旦すべて削除
            using (var cmd = new SqliteCommand("DELETE FROM Budgets;", conn, tran))
            {
                cmd.ExecuteNonQuery();
            }

            // AppData 上の全 Book / Month / Budget を走査し、非 IsRecurring のみ INSERT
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

        #endregion

        #region プライベートヘルパー

        /// <summary>
        /// Budgets テーブルへ 1 件分の予算データを INSERT する。
        /// </summary>
        /// <param name="conn">トランザクション開始済みの SQLite 接続。</param>
        /// <param name="tran">使用中のトランザクション。</param>
        /// <param name="rec">INSERT 対象の BudgetRec。</param>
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

        #endregion
    }
}