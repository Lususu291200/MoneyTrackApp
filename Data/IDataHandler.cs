using Microsoft.Data.Sqlite;

namespace MoneyTrack.Data
{
    /// <summary>
    /// 全データ種別（取引、予算、カテゴリなど）を統一的に扱うためのインターフェース。
    /// </summary>
    public interface IDataHandler
    {
        void Save(SqliteConnection conn, SqliteTransaction tran);
        void Load(SqliteConnection conn, int bookID);
    }
}