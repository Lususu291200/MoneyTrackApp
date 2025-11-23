using Microsoft.Data.Sqlite;
using System;
using System.Linq;
using MoneyTrack.Models;
using System.Diagnostics;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 取引データ（TransactionRec）の入出力を担当するハンドラ。
    /// CategoryId = 0 → DBでは NULL として保存する。
    /// DBで CategoryId = NULL → 読み込み時は 0 (未確定) として扱う。
    /// </summary>
    public class TransactionDataHandler : IDataHandler
    {
        private readonly AppData _appData;

        public TransactionDataHandler(AppData appData)
        {
            _appData = appData;
        }

        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            var allTransactions = _appData.CurrentBook.GetAllTransactions().ToList();

            foreach (var t in allTransactions)
            {
                if (t.IsDeleted)
                {
                    DeleteTransaction(conn, tran, t);
                    _appData.CurrentBook.DeleteTransactionById(t.Id);
                    continue;
                }

                if (t.Id < 0)
                {
                    int newId = InsertTransaction(conn, tran, t);
                    t.Id = newId;
                    t.IsEdited = false;
                    continue;
                }

                if (t.IsEdited)
                {
                    UpdateTransaction(conn, tran, t);
                    t.IsEdited = false;
                }
            }
        }

        public void Load(SqliteConnection conn, int bookID)
        {
            var book = _appData.CurrentBook;
            if (book == null || book.BookID != bookID) return;

            foreach (var m in book.GetAllMonths())
            {
                m.Clear();
            }

            const string sql = @"
                SELECT * FROM Transactions
                WHERE BookID = @BookID
                ORDER BY Date;
            ";

            using (var cmd = new SqliteCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@BookID", bookID);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var rec = new TransactionRec
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("Id")),
                            BookID = reader.GetInt32(reader.GetOrdinal("BookID")),
                            Date = DateTime.Parse(reader.GetString(reader.GetOrdinal("Date"))),
                            ItemName = reader.GetString(reader.GetOrdinal("ItemName")),

                            // NULL → 0 (未確定)
                            CategoryId = reader.IsDBNull(reader.GetOrdinal("CategoryId"))
                                            ? 0
                                            : reader.GetInt32(reader.GetOrdinal("CategoryId")),

                            PaymentMethod = reader.GetString(reader.GetOrdinal("PaymentMethod")),
                            Amount = Convert.ToDecimal(reader.GetDouble(reader.GetOrdinal("Amount"))),
                            Type = (TransactionRec.TransactionType)reader.GetInt32(reader.GetOrdinal("Type")),
                            CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt"))),
                            UpdatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("UpdatedAt")))
                        };

                        int ym = rec.Date.Year * 100 + rec.Date.Month;
                        var month = book.GetOrLoadMonth(ym);
                        month.AddTransaction(rec);

                        Debug.WriteLine($"LOAD: CategoryId={rec.CategoryId}, DB={rec.CategoryId.GetType()}");
                    }
                }
            }
        }

        private int InsertTransaction(SqliteConnection conn, SqliteTransaction tran, TransactionRec rec)
        {
            const string sql = @"
                  INSERT INTO Transactions
                  (BookID, Date, ItemName, CategoryId, PaymentMethod, Amount, Type, CreatedAt, UpdatedAt)
                  VALUES
                  (@BookID, @Date, @ItemName, @CategoryId, @PaymentMethod, @Amount, @Type, @CreatedAt, @UpdatedAt);
                  SELECT last_insert_rowid();";

            using (var cmd = new SqliteCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@BookID", rec.BookID);
                cmd.Parameters.AddWithValue("@Date", rec.Date.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@ItemName", rec.ItemName);

                // 0 → NULL
                cmd.Parameters.AddWithValue("@CategoryId",
                    rec.CategoryId == 0 ? (object)DBNull.Value : rec.CategoryId);

                cmd.Parameters.AddWithValue("@PaymentMethod", rec.PaymentMethod);
                cmd.Parameters.AddWithValue("@Amount", rec.Amount);
                cmd.Parameters.AddWithValue("@Type", (int)rec.Type);

                string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                cmd.Parameters.AddWithValue("@CreatedAt", now);
                cmd.Parameters.AddWithValue("@UpdatedAt", now);

                object result = cmd.ExecuteScalar();
                return Convert.ToInt32(result);
            }
        }

        private void UpdateTransaction(SqliteConnection conn, SqliteTransaction tran, TransactionRec rec)
        {
            const string sql = @"
                UPDATE Transactions
                SET Date = @Date,
                    ItemName = @ItemName,
                    CategoryId = @CategoryId,
                    PaymentMethod = @PaymentMethod,
                    Amount = @Amount,
                    Type = @Type,
                    UpdatedAt = @UpdatedAt
                WHERE Id = @Id;
            ";

            using (var cmd = new SqliteCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Date", rec.Date.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@ItemName", rec.ItemName);

                // 0 → NULL
                cmd.Parameters.AddWithValue("@CategoryId",
                    rec.CategoryId == 0 ? (object)DBNull.Value : rec.CategoryId);

                cmd.Parameters.AddWithValue("@PaymentMethod", rec.PaymentMethod);
                cmd.Parameters.AddWithValue("@Amount", rec.Amount);
                cmd.Parameters.AddWithValue("@Type", (int)rec.Type);
                cmd.Parameters.AddWithValue("@UpdatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@Id", rec.Id);

                cmd.ExecuteNonQuery();
            }
        }

        private void DeleteTransaction(SqliteConnection conn, SqliteTransaction tran, TransactionRec rec)
        {
            const string sql = "DELETE FROM Transactions WHERE Id = @Id;";

            using (var cmd = new SqliteCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", rec.Id);
                cmd.ExecuteNonQuery();
            }
        }
    }
}