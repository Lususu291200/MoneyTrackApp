using Microsoft.Data.Sqlite;
using MoneyTrack.Models;
using System;
using System.Collections.Generic;

namespace MoneyTrack.Data
{
    /// <summary>
    /// アプリ全体のデータ入出力を統括するクラス。
    /// 各データハンドラ(IDataHandler)を一括で制御する。
    /// </summary>
    public class DataManager
    {
        private readonly string _connectionString;
        private readonly List<IDataHandler> _handlers = new List<IDataHandler>();


        public DataManager(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void AddHandler(IDataHandler handler)
        {
            _handlers.Add(handler);
        }

        /// <summary>
        /// すべてのハンドラのデータを保存する。
        /// </summary>
        public void SaveAll()
        {
            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();

                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var handler in _handlers)
                        {
                            // トランザクションを各ハンドラに渡す
                            handler.Save(conn, tran);
                        }

                        // 正常に完了したらコミット
                        tran.Commit();
                    }
                    catch
                    {
                        // 失敗した場合はロールバック
                        tran.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// すべてのハンドラのデータを読み込む。
        /// </summary>
        public void LoadAll()
        {
            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();

                foreach (var handler in _handlers)
                {
                    handler.Load(conn, AppData.Instance.CurrentBook.BookID);
                }
            }
        }
    }
}