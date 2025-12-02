using Microsoft.Data.Sqlite;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 各データ種別（取引、予算、カテゴリなど）の
    /// 読み込み・保存処理を統一的に扱うためのインターフェース。
    /// </summary>
    public interface IDataHandler
    {
        /// <summary>
        /// 対象データを DB に保存します。
        /// 呼び出し側で開始したトランザクション内で実行されます。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="tran">現在有効なトランザクション。</param>
        void Save(SqliteConnection conn, SqliteTransaction tran);

        /// <summary>
        /// 指定されたブックIDに対するデータを DB から読み込み、
        /// AppData 内のモデルへ反映します。
        /// </summary>
        /// <param name="conn">オープン済みの SQLite 接続。</param>
        /// <param name="bookID">読み込み対象のブックID。</param>
        void Load(SqliteConnection conn, int bookID);
    }
}