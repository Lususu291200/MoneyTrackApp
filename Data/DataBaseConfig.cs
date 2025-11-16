namespace MoneyTrack.Data
{
    /// <summary>
    /// アプリ全体で使用するSQLite接続情報を管理する静的クラス。
    /// </summary>
    public static class DatabaseConfig
    {
        /// <summary>
        /// SQLiteデータベースの接続文字列を返します。
        /// </summary>
        public static string GetConnectionString()
        {
            string dbPath = @"D:\MoneyTrackApp\MoneyTrack\Data\MoneyTrackData.db";
            return $"Data Source={dbPath};";
        }
    }
}