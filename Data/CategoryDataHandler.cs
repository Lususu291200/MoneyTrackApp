using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using MoneyTrack.Models;

namespace MoneyTrack.Data
{
    /// <summary>
    /// カテゴリ情報の読み込み・保存を担当するデータハンドラ。
    /// AppData.Categories と Categories テーブルの内容を同期させる。
    /// </summary>
    public sealed class CategoryDataHandler : IDataHandler
    {
        #region フィールド

        /// <summary>
        /// アプリ全体のデータキャッシュ。
        /// DB から読み込んだカテゴリを保持し、UI からの編集結果もここに反映する。
        /// </summary>
        private readonly AppData _appData;

        #endregion

        #region コンストラクタ

        /// <summary>
        /// CategoryDataHandler クラスの新しいインスタンスを生成する。
        /// </summary>
        /// <param name="appData">カテゴリ情報を保持する AppData インスタンス。</param>
        public CategoryDataHandler(AppData appData)
        {
            _appData = appData ?? throw new ArgumentNullException(nameof(appData));
        }

        #endregion

        #region IDataHandler 実装

        /// <summary>
        /// 指定ブックのカテゴリ情報を DB から読み込み、AppData.Categories を更新する。
        /// 既存の同一 BookID のカテゴリは一旦削除したうえで、DB の内容で置き換える。
        /// </summary>
        /// <param name="conn">Open 済みの SQLite 接続。</param>
        /// <param name="bookID">読み込み対象の BookID。</param>
        public void Load(SqliteConnection conn, int bookID)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));

            // 対象ブックのカテゴリを AppData から一旦削除
            var removeIds = _appData.Categories.Values
                .Where(c => c.BookID == bookID)
                .Select(c => c.Id)
                .ToList();

            for (int i = 0; i < removeIds.Count; i++)
            {
                int id = removeIds[i];
                _appData.Categories.Remove(id);
            }

            // DB から対象 BookID のカテゴリを読み込む
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT Id, Name, Type, BookID
                    FROM Categories
                    WHERE BookID = @BookID
                    ORDER BY Name;
                ";
                cmd.Parameters.AddWithValue("@BookID", bookID);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var rec = new CategoryRec
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Type = (TransactionRec.TransactionType)reader.GetInt32(2),
                            BookID = reader.GetInt32(3)
                        };

                        // Id をキーに AppData 側へ登録
                        _appData.Categories[rec.Id] = rec;
                    }
                }
            }
        }

        /// <summary>
        /// AppData.Categories の内容を DB の Categories テーブルと同期する。
        /// 対象は現在選択中のブック（AppData.CurrentBook）に属するカテゴリのみ。
        /// </summary>
        /// <param name="conn">トランザクション開始済みの SQLite 接続。</param>
        /// <param name="tran">使用中のトランザクション。</param>
        public void Save(SqliteConnection conn, SqliteTransaction tran)
        {
            if (conn == null) throw new ArgumentNullException(nameof(conn));
            if (tran == null) throw new ArgumentNullException(nameof(tran));

            var currentBook = _appData.CurrentBook;
            if (currentBook == null)
            {
                // ブック未選択時は何もしない
                return;
            }

            int bookID = currentBook.BookID;

            // AppData 上の対象ブックのカテゴリ一覧を取得
            var categories = _appData.Categories.Values
                .Where(c => c.BookID == bookID)
                .ToList();

            // DB 上の現存 Id 一覧を取得
            var existingIds = new HashSet<int>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tran;
                cmd.CommandText = @"
                    SELECT Id
                    FROM Categories
                    WHERE BookID = @BookID;
                ";
                cmd.Parameters.AddWithValue("@BookID", bookID);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        existingIds.Add(reader.GetInt32(0));
                    }
                }
            }

            // AppData 上で現在有効なカテゴリ Id（既存レコードのみ）
            var currentIds = new HashSet<int>(
                categories.Where(c => c.Id > 0).Select(c => c.Id));

            // 削除：DB に存在するが AppData に存在しないカテゴリを削除
            foreach (int id in existingIds)
            {
                if (!currentIds.Contains(id))
                {
                    using (var cmdDel = conn.CreateCommand())
                    {
                        cmdDel.Transaction = tran;
                        cmdDel.CommandText = "DELETE FROM Categories WHERE Id = @Id;";
                        cmdDel.Parameters.AddWithValue("@Id", id);
                        cmdDel.ExecuteNonQuery();
                    }
                }
            }

            // 追加：Id が 0 以下（仮 Id）のカテゴリを INSERT
            foreach (var rec in categories.Where(c => c.Id <= 0))
            {
                using (var cmdIns = conn.CreateCommand())
                {
                    cmdIns.Transaction = tran;
                    cmdIns.CommandText = @"
                        INSERT INTO Categories (Name, Type, BookID)
                        VALUES (@Name, @Type, @BookID);
                    ";
                    cmdIns.Parameters.AddWithValue("@Name", rec.Name);
                    cmdIns.Parameters.AddWithValue("@Type", (int)rec.Type);
                    cmdIns.Parameters.AddWithValue("@BookID", rec.BookID);
                    cmdIns.ExecuteNonQuery();

                    // 新規に採番された Id を取得
                    cmdIns.CommandText = "SELECT last_insert_rowid();";
                    cmdIns.Parameters.Clear();
                    int newId = Convert.ToInt32(cmdIns.ExecuteScalar());

                    // AppData 側のキーとレコードを更新
                    int oldId = rec.Id;
                    rec.Id = newId;

                    if (_appData.Categories.ContainsKey(oldId))
                    {
                        _appData.Categories.Remove(oldId);
                    }
                    _appData.Categories[newId] = rec;
                }
            }

            // 更新：既存 Id (> 0) を UPDATE
            foreach (var rec in categories.Where(c => c.Id > 0))
            {
                using (var cmdUpd = conn.CreateCommand())
                {
                    cmdUpd.Transaction = tran;
                    cmdUpd.CommandText = @"
                        UPDATE Categories
                        SET Name = @Name,
                            Type = @Type
                        WHERE Id = @Id;
                    ";
                    cmdUpd.Parameters.AddWithValue("@Name", rec.Name);
                    cmdUpd.Parameters.AddWithValue("@Type", (int)rec.Type);
                    cmdUpd.Parameters.AddWithValue("@Id", rec.Id);
                    cmdUpd.ExecuteNonQuery();
                }
            }
        }

        #endregion
    }
}