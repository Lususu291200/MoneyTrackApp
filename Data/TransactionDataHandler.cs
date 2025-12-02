using Microsoft.Data.Sqlite;
using System;
using System.Linq;
using System.Diagnostics;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 取引データ（TransactionRec）の入出力を担当するハンドラ。
    /// CategoryId = 0 の場合は DB では NULL として保存し、
    /// DB で CategoryId = NULL の場合は読み込み時に 0（未確定）として扱う。
    /// </summary>
    public class TransactionDataHandler : IDataHandler
    {
        /// <summary>
        /// アプリ全体のメモリキャッシュ。
        /// </summary>
        private readonly AppData _appData;

        /// <summary>
        /// コンストラクタ。
        /// </summary>
        /// <param name="appData">アプリ全体の状態を保持する AppData インスタンス。</param>
        public TransactionDataHandler(AppData appData)
        {
            _appData = appData ?? throw new ArgumentNullException(nameof(appData));
        }

        /// <summary>
        /// AppData.CurrentBook に保持されている全取引を DB と同期する。
        /// ・Id &lt; 0 の行は INSERT
        /// ・IsEdited = true の行は UPDATE
        /// ・IsDeleted = true の行は DELETE
        /// 保存後、編集フラグをリセットする。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="tran">現在有効なトランザクション。</param>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (tran == null) throw new ArgumentNullException(nameof(tran));

            var book = _appData.CurrentBook;
            if (book == null)
            {
                return;
            }

            // 現在のブックに属する全ての取引を一括で取得
            var allTransactions = book.GetAllTransactions().ToList();

            foreach (var t in allTransactions)
            {
                if (t.IsDeleted)
                {
                    // 削除フラグ付きは DB から削除し、Book 側のコレクションからも除去
                    DeleteTransaction(conn, tran, t);
                    book.DeleteTransactionById(t.Id);
                    continue;
                }

                if (t.Id < 0)
                {
                    // 一時 ID を持つ行は新規 INSERT
                    int newId = InsertTransaction(conn, tran, t);
                    t.Id = newId;
                    t.IsEdited = false;
                    continue;
                }

                if (t.IsEdited)
                {
                    // 既存行で編集済みのものは UPDATE
                    UpdateTransaction(conn, tran, t);
                    t.IsEdited = false;
                }
            }
        }

        /// <summary>
        /// 指定ブックの取引を DB から読み込み、BookRec 内の各 MonthRec に展開する。
        /// 読み込み前に、対象ブックの全 MonthRec をクリアする。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="bookID">読み込み対象の BookID。</param>
        public void Load(SqliteConnection conn, int bookID)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));

            var book = _appData.CurrentBook;
            if (book == null || book.BookID != bookID)
            {
                return;
            }

            // 既存の月別取引をクリア
            foreach (var m in book.GetAllMonths())
            {
                m.Clear();
            }

            const string sql = @"
                SELECT *
                  FROM Transactions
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

                            // CategoryId が NULL の場合は 0（未確定）として扱う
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

                        // デバッグ用ログ（カテゴリIDの読み込み結果確認）
                        Debug.WriteLine($"LOAD Transaction: Id={rec.Id}, CategoryId={rec.CategoryId}");
                    }
                }
            }
        }

        /// <summary>
        /// 新規取引を Transactions テーブルへ INSERT し、採番された Id を返す。
        /// CategoryId が 0 の場合は DB 上では NULL として保存する。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="tran">現在有効なトランザクション。</param>
        /// <param name="rec">登録対象の取引レコード。</param>
        /// <returns>INSERT 後に採番された Id。</returns>
        private int InsertTransaction(SqliteConnection conn, SqliteTransaction tran, TransactionRec rec)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (tran == null) throw new ArgumentNullException(nameof(tran));
            if (rec == null) throw new ArgumentNullException(nameof(rec));

            const string sql = @"
                INSERT INTO Transactions
                    (BookID, Date, ItemName, CategoryId, PaymentMethod, Amount, Type, CreatedAt, UpdatedAt)
                VALUES
                    (@BookID, @Date, @ItemName, @CategoryId, @PaymentMethod, @Amount, @Type, @CreatedAt, @UpdatedAt);
                SELECT last_insert_rowid();
            ";

            using (var cmd = new SqliteCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@BookID", rec.BookID);
                cmd.Parameters.AddWithValue("@Date", rec.Date.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@ItemName", rec.ItemName);

                // CategoryId = 0 のときは DB では NULL として保存する
                cmd.Parameters.AddWithValue(
                    "@CategoryId",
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

        /// <summary>
        /// 既存取引を Transactions テーブル上で UPDATE する。
        /// CategoryId が 0 の場合は DB 上では NULL として保存する。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="tran">現在有効なトランザクション。</param>
        /// <param name="rec">更新対象の取引レコード。</param>
        private void UpdateTransaction(SqliteConnection conn, SqliteTransaction tran, TransactionRec rec)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (tran == null) throw new ArgumentNullException(nameof(tran));
            if (rec == null) throw new ArgumentNullException(nameof(rec));

            const string sql = @"
                UPDATE Transactions
                   SET Date         = @Date,
                       ItemName     = @ItemName,
                       CategoryId   = @CategoryId,
                       PaymentMethod= @PaymentMethod,
                       Amount       = @Amount,
                       Type         = @Type,
                       UpdatedAt    = @UpdatedAt
                 WHERE Id = @Id;
            ";

            using (var cmd = new SqliteCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Date", rec.Date.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@ItemName", rec.ItemName);

                // CategoryId = 0 のときは DB では NULL として保存する
                cmd.Parameters.AddWithValue(
                    "@CategoryId",
                    rec.CategoryId == 0 ? (object)DBNull.Value : rec.CategoryId);

                cmd.Parameters.AddWithValue("@PaymentMethod", rec.PaymentMethod);
                cmd.Parameters.AddWithValue("@Amount", rec.Amount);
                cmd.Parameters.AddWithValue("@Type", (int)rec.Type);
                cmd.Parameters.AddWithValue("@UpdatedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@Id", rec.Id);

                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 指定された取引を Transactions テーブルから削除する。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="tran">現在有効なトランザクション。</param>
        /// <param name="rec">削除対象の取引レコード。</param>
        private void DeleteTransaction(SqliteConnection conn, SqliteTransaction tran, TransactionRec rec)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (tran == null) throw new ArgumentNullException(nameof(tran));
            if (rec == null) throw new ArgumentNullException(nameof(rec));

            const string sql = "DELETE FROM Transactions WHERE Id = @Id;";

            using (var cmd = new SqliteCommand(sql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@Id", rec.Id);
                cmd.ExecuteNonQuery();
            }
        }
    }
}