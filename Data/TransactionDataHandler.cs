using Microsoft.Data.Sqlite;
using System;
using System.Linq;
using MoneyTrack.Models;
using System.Diagnostics;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 取引データ（TransactionRec）の入出力を担当するハンドラ。
    /// </summary>
    public class TransactionDataHandler : IDataHandler
    {
        private readonly AppData _appData;

        public TransactionDataHandler(AppData appData)
        {
            _appData = appData;
        }

        /// <summary>
        /// 取引データをデータベースへ保存します。
        /// 各取引の状態（新規、更新、削除）に応じて
        /// INSERT、UPDATE、DELETE を実行します。
        /// 新規登録時はデータベース側で採番されたIDを
        /// メモリ上の取引データへ反映します。
        /// 削除対象の取引データはキャッシュから削除します。
        /// </summary>
        /// <param name="conn">SQLite接続</param>
        /// <param name="tran">トランザクション</param>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            var allTransactions = _appData.CurrentBook.GetAllTransactions().ToList();

            foreach (var t in allTransactions)
            {
                // 削除対象の処理
                if (t.IsDeleted)
                {
                    DeleteTransaction(conn, tran, t);

                    // メモリ側キャッシュから削除
                    _appData.CurrentBook.DeleteTransactionById(t.Id);

                    continue;
                }

                // 新規登録（IDが負値）
                if (t.Id < 0)
                {
                    int newId = InsertTransaction(conn, tran, t);
                    t.Id = newId;          // 採番されたIDを反映
                    t.IsEdited = false;
                    continue;
                }

                // 更新処理
                if (t.IsEdited)
                {
                    UpdateTransaction(conn, tran, t);
                    t.IsEdited = false;
                }
            }
        }

        /// <summary>
        /// 指定されたBookIDの取引データを読み込む。
        /// </summary>
        public void Load(SqliteConnection conn, int bookID)
        {
            var book = _appData.CurrentBook;
            if (book == null || book.BookID != bookID) return;

            // 既存データクリア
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
                            CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                            PaymentMethod = reader.GetString(reader.GetOrdinal("PaymentMethod")),
                            Amount = Convert.ToDecimal(reader.GetDouble(reader.GetOrdinal("Amount"))),
                            Type = (TransactionRec.TransactionType)reader.GetInt32(reader.GetOrdinal("Type")),
                            CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt"))),
                            UpdatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("UpdatedAt")))
                        };

                        int ym = rec.Date.Year * 100 + rec.Date.Month;
                        var month = book.GetOrLoadMonth(ym);
                        month.AddTransaction(rec);
                        Debug.WriteLine(rec.CategoryId + " | TYPE = " + rec.CategoryId.GetType());
                    }
                }
            }
        }

        /// <summary>
        /// 取引データを新規登録します。
        /// データベースで採番されたIDを返します。
        /// </summary>
        /// <param name="conn">SQLite接続</param>
        /// <param name="tran">トランザクション</param>
        /// <param name="rec">登録対象の取引データ</param>
        /// <returns>採番されたID</returns>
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
                cmd.Parameters.AddWithValue("@CategoryId", rec.CategoryId);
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

        /// <summary>
        /// トランザクション付きUPDATE処理。
        /// </summary>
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
                cmd.Parameters.AddWithValue("@CategoryId", rec.CategoryId);
                cmd.Parameters.AddWithValue("@PaymentMethod", rec.PaymentMethod);
                cmd.Parameters.AddWithValue("@Amount", rec.Amount);
                cmd.Parameters.AddWithValue("@Type", (int)rec.Type);
                cmd.Parameters.AddWithValue("@UpdatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@Id", rec.Id);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// トランザクション付きDELETE処理。
        /// </summary>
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