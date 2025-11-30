using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// Booksテーブルの入出力を担当するハンドラ。
    /// Book一覧はBookIDに依存しないため、bookIDは無視する。
    /// </summary>
    public class BookDataHandler : IDataHandler
    {
        private readonly AppData _appData;
        public string ConnectionString { get; }

        public BookDataHandler(AppData appData, string connectionString)
        {
            _appData = appData;
            ConnectionString = connectionString;
        }

        /// <summary>
        /// Booksテーブルから全ブックを読み込み、AppData.Booksへ格納する。
        /// bookIDは無視される。
        /// </summary>
        public void Load(SqliteConnection conn, int bookID)
        {
            _appData.Books.Clear();

            const string sql = @"
                SELECT Id, Name, CreatedAt, UpdatedAt
                FROM Books
                ORDER BY Id;";

            using (var cmd = new SqliteCommand(sql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var book = new BookRec
                    {
                        BookID = reader.GetInt32(0),
                        Name = reader.GetString(1)
                    };

                    _appData.Books.Add(book);
                }
            }
        }

        /// <summary>
        /// Booksテーブルに全ブックを保存する。
        /// 今回はブック一覧は保存操作しないため、空実装。
        /// </summary>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            // BooksはBooksForm側で個別にINSERT/DELETEされるためここでは何もしない。
        }

        /// <summary>
        /// UI用に全ブックを返すヘルパー。
        /// これは BooksForm が使う。
        /// </summary>
        public List<BookRec> LoadAllBooksForUi()
        {
            var list = new List<BookRec>();

            using (var conn = new SqliteConnection(ConnectionString))
            {
                conn.Open();

                const string sql = @"
                    SELECT Id, Name, CreatedAt, UpdatedAt
                    FROM Books
                    ORDER BY Id;";

                using (var cmd = new SqliteCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var b = new BookRec
                        {
                            BookID = reader.GetInt32(0),
                            Name = reader.GetString(1)
                        };

                        list.Add(b);
                    }
                }
            }

            return list;
        }

        public void CreateBook(string name)
        {
            using (var conn = new SqliteConnection(ConnectionString))
            {
                conn.Open();

                const string sql = @"
                    INSERT INTO Books (Name, CreatedAt, UpdatedAt)
                    VALUES (@Name, datetime('now','localtime'), datetime('now','localtime'));
                ";

                using (var cmd = new SqliteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", name);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteBook(int bookId)
        {
            using (var conn = new SqliteConnection(ConnectionString))
            {
                conn.Open();

                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Transactions
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM Transactions WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 2. Budgets
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM Budgets WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 3. RecurringBudgets
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM RecurringBudgets WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 4. FixedAmounts
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM FixedAmounts WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 5. Categories ← PHẢI XÓA SAU CÙNG TRONG BẢNG CON
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM Categories WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 6. Cuối cùng mới xóa Book
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM Books WHERE Id = @Id;";
                            cmd.Parameters.AddWithValue("@Id", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }

            // Xóa trong AppData
            AppData.Instance.Books.RemoveAll(b => b.BookID == bookId);
            if (AppData.Instance.CurrentBook?.BookID == bookId)
            {
                AppData.Instance.CurrentBook = null;
            }
        }
    }
}
