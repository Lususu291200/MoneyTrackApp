using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// Books テーブルの入出力を担当するハンドラ。
    /// ブック一覧は BookID に依存しないため、IDataHandler 経由の bookID 引数は無視する。
    /// </summary>
    public class BookDataHandler : IDataHandler
    {
        #region フィールド・プロパティ

        /// <summary>
        /// アプリ全体のデータを保持する AppData への参照。
        /// 読み込んだ Book 情報を格納する。
        /// </summary>
        private readonly AppData _appData;

        /// <summary>
        /// SQLite への接続文字列。
        /// LoadAllBooksForUi や CreateBook、DeleteBook で使用する。
        /// </summary>
        public string ConnectionString { get; }

        #endregion

        #region コンストラクタ

        /// <summary>
        /// BookDataHandler クラスの新しいインスタンスを生成する。
        /// </summary>
        /// <param name="appData">読み込み結果を格納する AppData インスタンス。</param>
        /// <param name="connectionString">SQLite 接続文字列。</param>
        public BookDataHandler(AppData appData, string connectionString)
        {
            _appData = appData ?? throw new ArgumentNullException(nameof(appData));
            ConnectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        #endregion

        #region IDataHandler 実装

        /// <summary>
        /// Books テーブルから全ブックを読み込み、AppData.Books へ格納する。
        /// IDataHandler のインターフェース上 bookID を受け取るが、本ハンドラでは使用しない。
        /// </summary>
        /// <param name="conn">既に Open 済みの SQLite 接続。</param>
        /// <param name="bookID">未使用。常に全ブックを読み込む。</param>
        public void Load(SqliteConnection conn, int bookID)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));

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
        /// Books テーブルへの保存処理を行う。
        /// ブックの追加・削除は BooksForm 側で個別に実施するため、ここでは何もしない。
        /// </summary>
        /// <param name="conn">トランザクション開始済みの SQLite 接続。</param>
        /// <param name="tran">使用中のトランザクション。</param>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            // Books は BooksForm 側で INSERT / DELETE を行うため、ここでは処理を行わない。
        }

        #endregion

        #region UI 用読み込みヘルパー

        /// <summary>
        /// UI 表示用に Books テーブルから全ブックを読み込む。
        /// AppData には反映せず、新しいリストを生成して返す。
        /// </summary>
        /// <returns>Books テーブルから取得した BookRec の一覧。</returns>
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

        #endregion

        #region ブック作成・削除

        /// <summary>
        /// 指定された名前で新しいブックを Books テーブルに登録する。
        /// </summary>
        /// <param name="name">作成するブック名。</param>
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

        /// <summary>
        /// 指定されたブックIDに紐づくデータを全て削除し、最後に Books テーブルからブック自体を削除する。
        /// 関連テーブルを外部キー制約の順序に従って削除する。
        /// 削除後は AppData からも該当ブックを削除する。
        /// </summary>
        /// <param name="bookId">削除対象のブックID。</param>
        public void DeleteBook(int bookId)
        {
            using (var conn = new SqliteConnection(ConnectionString))
            {
                conn.Open();

                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        // 取引データを削除
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM Transactions WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 単月予算データを削除
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM Budgets WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 繰返予算定義を削除
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM RecurringBudgets WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 固定金額設定を削除
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM FixedAmounts WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 最後にカテゴリを削除（子テーブル側のデータを削除し終わってから実施）
                        using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tran;
                            cmd.CommandText = @"DELETE FROM Categories WHERE BookID = @BookID;";
                            cmd.Parameters.AddWithValue("@BookID", bookId);
                            cmd.ExecuteNonQuery();
                        }

                        // 最終的に Books テーブルからブック本体を削除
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

            // AppData 側のキャッシュも削除する
            AppData.Instance.Books.RemoveAll(b => b.BookID == bookId);

            if (AppData.Instance.CurrentBook?.BookID == bookId)
            {
                AppData.Instance.CurrentBook = null;
            }
        }

        #endregion
    }
}