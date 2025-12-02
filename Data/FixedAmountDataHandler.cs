using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 固定金額(FixedAmountRec)のDB入出力を担当するハンドラ。
    /// BookRec.FixedAmounts と FixedAmounts テーブルを同期させる。
    /// </summary>
    public class FixedAmountDataHandler : IDataHandler
    {
        /// <summary>
        /// アプリ全体のメモリキャッシュ。
        /// </summary>
        private readonly AppData _appData;

        /// <summary>
        /// FixedAmountDataHandler クラスの新しいインスタンスを生成する。
        /// </summary>
        /// <param name="appData">アプリ全体のメモリキャッシュ(AppData)。</param>
        public FixedAmountDataHandler(AppData appData)
        {
            _appData = appData ?? throw new ArgumentNullException(nameof(appData));
        }

        /// <summary>
        /// 現在のブックに紐づく固定金額定義を FixedAmounts テーブルへ保存する。
        /// 既存レコードとの差分を取り、削除・INSERT・UPDATE をまとめて実行する。
        /// Transaction データ自体の保存は TransactionDataHandler が別途担当する。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="tran">実行中のトランザクション。</param>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (tran == null) throw new ArgumentNullException(nameof(tran));

            BookRec book = _appData.CurrentBook;
            if (book == null)
            {
                // ブック未選択の場合は処理対象なし
                return;
            }

            // 現存 ID 一覧を取得
            List<int> existingIds = new List<int>();
            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.Transaction = tran;
                cmd.CommandText = "SELECT Id FROM FixedAmounts WHERE BookID = @BookID";
                cmd.Parameters.AddWithValue("@BookID", book.BookID);

                using (SqliteDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        existingIds.Add(reader.GetInt32(0));
                    }
                }
            }

            // 現在の FixedAmounts に存在する ID 一覧（保持すべき ID）
            HashSet<int> keepIds = new HashSet<int>();
            foreach (FixedAmountRec r in book.FixedAmounts)
            {
                if (r.Id > 0)
                {
                    keepIds.Add(r.Id);
                }
            }

            // 不要レコード削除
            foreach (int id in existingIds)
            {
                if (!keepIds.Contains(id))
                {
                    using (SqliteCommand cmdDel = conn.CreateCommand())
                    {
                        cmdDel.Transaction = tran;
                        cmdDel.CommandText = "DELETE FROM FixedAmounts WHERE Id = @Id";
                        cmdDel.Parameters.AddWithValue("@Id", id);
                        cmdDel.ExecuteNonQuery();
                    }
                }
            }

            // 追加・更新
            foreach (FixedAmountRec r in book.FixedAmounts)
            {
                if (r.Id <= 0)
                {
                    // INSERT
                    using (SqliteCommand cmdIns = conn.CreateCommand())
                    {
                        cmdIns.Transaction = tran;
                        cmdIns.CommandText =
                            "INSERT INTO FixedAmounts " +
                            "(BookID, StartYearMonth, EndYearMonth, DayOfMonth, ItemName, CategoryId, Amount, PaymentMethod, CreatedAt, UpdatedAt) " +
                            "VALUES (@BookID, @StartYearMonth, @EndYearMonth, @DayOfMonth, @ItemName, @CategoryId, @Amount, @PaymentMethod, @CreatedAt, @UpdatedAt); " +
                            "SELECT last_insert_rowid();";

                        DateTime now = DateTime.Now;

                        cmdIns.Parameters.AddWithValue("@BookID", book.BookID);
                        cmdIns.Parameters.AddWithValue("@StartYearMonth", r.StartYearMonth);
                        cmdIns.Parameters.AddWithValue("@EndYearMonth", (object)r.EndYearMonth ?? DBNull.Value);
                        cmdIns.Parameters.AddWithValue("@DayOfMonth", r.DayOfMonth);
                        cmdIns.Parameters.AddWithValue("@ItemName", r.ItemName);
                        cmdIns.Parameters.AddWithValue("@CategoryId", r.CategoryId);
                        cmdIns.Parameters.AddWithValue("@Amount", r.Amount);

                        string payment = string.IsNullOrEmpty(r.PaymentMethod)
                            ? string.Empty
                            : r.PaymentMethod;

                        cmdIns.Parameters.AddWithValue("@PaymentMethod", payment);
                        cmdIns.Parameters.AddWithValue("@CreatedAt", now.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmdIns.Parameters.AddWithValue("@UpdatedAt", now.ToString("yyyy-MM-dd HH:mm:ss"));

                        long newId = (long)cmdIns.ExecuteScalar();
                        r.Id = (int)newId;
                        r.CreatedAt = now;
                        r.UpdatedAt = now;
                    }
                }
                else
                {
                    // UPDATE
                    using (SqliteCommand cmdUpd = conn.CreateCommand())
                    {
                        cmdUpd.Transaction = tran;
                        cmdUpd.CommandText =
                            "UPDATE FixedAmounts " +
                            "SET StartYearMonth = @StartYearMonth, " +
                            "    EndYearMonth = @EndYearMonth, " +
                            "    DayOfMonth = @DayOfMonth, " +
                            "    ItemName = @ItemName, " +
                            "    CategoryId = @CategoryId, " +
                            "    Amount = @Amount, " +
                            "    PaymentMethod = @PaymentMethod, " +
                            "    UpdatedAt = @UpdatedAt " +
                            "WHERE Id = @Id";

                        DateTime now = DateTime.Now;

                        cmdUpd.Parameters.AddWithValue("@StartYearMonth", r.StartYearMonth);
                        cmdUpd.Parameters.AddWithValue("@EndYearMonth", (object)r.EndYearMonth ?? DBNull.Value);
                        cmdUpd.Parameters.AddWithValue("@DayOfMonth", r.DayOfMonth);
                        cmdUpd.Parameters.AddWithValue("@ItemName", r.ItemName);
                        cmdUpd.Parameters.AddWithValue("@CategoryId", r.CategoryId);
                        cmdUpd.Parameters.AddWithValue("@Amount", r.Amount);

                        string payment = string.IsNullOrEmpty(r.PaymentMethod)
                            ? string.Empty
                            : r.PaymentMethod;

                        cmdUpd.Parameters.AddWithValue("@PaymentMethod", payment);
                        cmdUpd.Parameters.AddWithValue("@UpdatedAt", now.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmdUpd.Parameters.AddWithValue("@Id", r.Id);

                        cmdUpd.ExecuteNonQuery();
                        r.UpdatedAt = now;
                    }
                }
            }
        }

        /// <summary>
        /// 指定されたブックの固定金額定義を FixedAmounts テーブルから読み込み、
        /// 該当 BookRec.FixedAmounts に展開する。
        /// 読み込み後、定義に基づき取引の IsFromFixedAmount フラグを再設定する。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="bookID">読み込み対象のブックID。</param>
        public void Load(SqliteConnection conn, int bookID)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));

            BookRec book = null;

            for (int i = 0; i < _appData.Books.Count; i++)
            {
                BookRec b = _appData.Books[i];
                if (b.BookID == bookID)
                {
                    book = b;
                    break;
                }
            }

            if (book == null)
            {
                // 対象ブックが存在しない場合は何もしない
                return;
            }

            book.FixedAmounts.Clear();

            using (SqliteCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT Id, BookID, StartYearMonth, EndYearMonth, DayOfMonth, ItemName, CategoryId, Amount, PaymentMethod, CreatedAt, UpdatedAt " +
                    "FROM FixedAmounts " +
                    "WHERE BookID = @BookID";

                cmd.Parameters.AddWithValue("@BookID", bookID);

                using (SqliteDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        FixedAmountRec r = new FixedAmountRec
                        {
                            Id = reader.GetInt32(0),
                            BookID = reader.GetInt32(1),
                            StartYearMonth = reader.GetInt32(2),
                            EndYearMonth = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
                            DayOfMonth = reader.GetInt32(4),
                            ItemName = reader.GetString(5),
                            CategoryId = reader.GetInt32(6),
                            Amount = (decimal)reader.GetDouble(7),
                            PaymentMethod = reader.IsDBNull(8) ? string.Empty : reader.GetString(8)
                        };

                        string created = reader.IsDBNull(9) ? null : reader.GetString(9);
                        string updated = reader.IsDBNull(10) ? null : reader.GetString(10);

                        DateTime dt;
                        if (!string.IsNullOrEmpty(created) && DateTime.TryParse(created, out dt))
                        {
                            r.CreatedAt = dt;
                        }
                        if (!string.IsNullOrEmpty(updated) && DateTime.TryParse(updated, out dt))
                        {
                            r.UpdatedAt = dt;
                        }

                        book.FixedAmounts.Add(r);
                    }
                }
            }

            // 固定金額定義に基づいて、各月の取引へ IsFromFixedAmount を再設定する
            book.MarkFixedAmountTransactionsFromDefinitions();
        }
    }
}