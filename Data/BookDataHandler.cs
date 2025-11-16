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

        public void DeleteBook(int id)
        {
            using (var conn = new SqliteConnection(ConnectionString))
            {
                conn.Open();

                const string sql = @"DELETE FROM Books WHERE Id = @Id;";

                using (var cmd = new SqliteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
