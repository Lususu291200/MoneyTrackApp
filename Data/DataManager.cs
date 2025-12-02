using Microsoft.Data.Sqlite;
using MoneyTrack.Models;
using System;
using System.Collections.Generic;

namespace MoneyTrack.Data
{
    /// <summary>
    /// アプリ全体のデータ入出力を統括するクラス。
    /// 複数のデータハンドラ(IDataHandler)をまとめて制御し、トランザクション管理を行う。
    /// </summary>
    public class DataManager
    {
        #region フィールド

        /// <summary>
        /// SQLite への接続文字列。
        /// </summary>
        private readonly string _connectionString;

        /// <summary>
        /// 登録されているデータハンドラ一覧。
        /// 順番に Save / Load を呼び出す。
        /// </summary>
        private readonly List<IDataHandler> _handlers = new List<IDataHandler>();

        #endregion

        #region コンストラクタ

        /// <summary>
        /// DataManager クラスの新しいインスタンスを生成する。
        /// </summary>
        /// <param name="connectionString">SQLite の接続文字列。</param>
        public DataManager(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        #endregion

        #region パブリックメソッド

        /// <summary>
        /// データ入出力を担当するハンドラを追加登録する。
        /// 追加された順に SaveAll / LoadAll から呼び出される。
        /// </summary>
        /// <param name="handler">追加するデータハンドラインスタンス。</param>
        public void AddHandler(IDataHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            _handlers.Add(handler);
        }

        /// <summary>
        /// 登録されているすべてのハンドラに対して Save を呼び出し、
        /// 単一トランザクションで一括保存を行う。
        /// いずれかのハンドラで例外が発生した場合はロールバックする。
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
                        for (int i = 0; i < _handlers.Count; i++)
                        {
                            IDataHandler handler = _handlers[i];
                            handler.Save(conn, tran);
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
        }

        /// <summary>
        /// 登録されているすべてのハンドラに対して Load を呼び出し、
        /// 現在選択中のブック(AppData.Instance.CurrentBook)のデータを読み込む。
        /// </summary>
        public void LoadAll()
        {
            var currentBook = AppData.Instance.CurrentBook;
            if (currentBook == null)
            {
                // ブック未選択時はロード対象がないため何もしない。
                return;
            }

            int bookId = currentBook.BookID;

            using (var conn = new SqliteConnection(_connectionString))
            {
                conn.Open();

                for (int i = 0; i < _handlers.Count; i++)
                {
                    IDataHandler handler = _handlers[i];
                    handler.Load(conn, bookId);
                }
            }
        }

        #endregion
    }
}