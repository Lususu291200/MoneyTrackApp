using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 固定金額(FixedAmountRec)のDB入出力を担当するハンドラ。
    /// </summary>
    public class FixedAmountDataHandler : IDataHandler
    {
        private readonly AppData _appData;

        public FixedAmountDataHandler(AppData appData)
        {
            _appData = appData;
        }

        /// <summary>
        /// 固定金額定義を保存する。
        /// Transaction は別ハンドラ(TransactionDataHandler)で保存される。
        /// </summary>
        /// <summary>
        /// 固定金額定義を保存する。
        /// Transaction は別ハンドラ(TransactionDataHandler)で保存される。
        /// </summary>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            BookRec book = _appData.CurrentBook;
            if (book == null)
            {
                return;
            }

            // --- ① 現存ID一覧を取得 ---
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

            // --- ② 現在の固定金額のIDリスト ---
            HashSet<int> keepIds = new HashSet<int>();
            foreach (FixedAmountRec r in book.FixedAmounts)
            {
                if (r.Id > 0)
                {
                    keepIds.Add(r.Id);
                }
            }

            // --- ③ 不要レコード削除 ---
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

            // --- ④ 追加・更新 ---
            foreach (FixedAmountRec r in book.FixedAmounts)
            {
                if (r.Id <= 0)
                {
                    // --- INSERT ---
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
                    // --- UPDATE ---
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
        /// 固定金額定義を読み込む。
        /// 読み込み後、取引の IsFromFixedAmount を付与する。
        /// </summary>
        public void Load(SqliteConnection conn, int bookID)
        {
            BookRec book = null;

            foreach (BookRec b in _appData.Books)
            {
                if (b.BookID == bookID)
                {
                    book = b;
                    break;
                }
            }

            if (book == null)
            {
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
                        FixedAmountRec r = new FixedAmountRec();
                        r.Id = reader.GetInt32(0);
                        r.BookID = reader.GetInt32(1);
                        r.StartYearMonth = reader.GetInt32(2);
                        r.EndYearMonth = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3);
                        r.DayOfMonth = reader.GetInt32(4);
                        r.ItemName = reader.GetString(5);
                        r.CategoryId = reader.GetInt32(6);
                        r.Amount = (decimal)reader.GetDouble(7);
                        r.PaymentMethod = reader.IsDBNull(8) ? string.Empty : reader.GetString(8);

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

            book.MarkFixedAmountTransactionsFromDefinitions();
        }
    }
}