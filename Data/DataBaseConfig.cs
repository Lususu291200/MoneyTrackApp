using System;
using System.IO;

namespace MoneyTrack.Data
{
    /// <summary>
    /// アプリ全体で使用するSQLite接続情報を管理する静的クラス。
    /// </summary>
    public static class DatabaseConfig
    {
        /// <summary>
        /// DBファイル名（拡張子含む）。
        /// </summary>
        private const string DbFileName = "MoneyTrackData.db";

        /// <summary>
        /// Dataフォルダ名。
        /// </summary>
        private const string DataFolderName = "Data";

        /// <summary>
        /// SQLiteデータベースの接続文字列を返します。
        /// 開発環境では、bin配下のコピーDBではなく、
        /// プロジェクト直下の「Data\MoneyTrackData.db」を優先して参照します。
        /// </summary>
        public static string GetConnectionString()
        {
            string dbPath = ResolveDbPathPreferProjectData();
            return "Data Source=" + dbPath + ";";
        }

        /// <summary>
        /// DBファイルのパスを解決します（プロジェクト直下を優先）。
        /// 処理方針：
        /// ・実行ディレクトリから親ディレクトリへ遡り、
        ///   「Data\MoneyTrackData.db」を探索します
        /// ・bin配下で見つかったDBは優先せず、最後の手段として保持します
        /// ・プロジェクト直下のDBが見つかれば即それを使用します
        /// </summary>
        private static string ResolveDbPathPreferProjectData()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            DirectoryInfo dir = new DirectoryInfo(baseDir);

            string fallbackBinDb = null;

            for (int i = 0; i < 10 && dir != null; i++)
            {
                string candidate = Path.Combine(dir.FullName, DataFolderName, DbFileName);

                if (File.Exists(candidate))
                {
                    string fullPath = Path.GetFullPath(candidate);

                    // bin配下のDBはコピーDBの可能性があるため優先しない
                    if (IsUnderBinFolder(fullPath))
                    {
                        if (fallbackBinDb == null)
                        {
                            fallbackBinDb = fullPath;
                        }
                    }
                    else
                    {
                        // 期待するパス例：
                        // D:\MoneyTrackApp\MoneyTrack\Data\MoneyTrackData.db
                        return fullPath;
                    }
                }

                dir = dir.Parent;
            }

            // プロジェクト直下が見つからず、bin配下のみ存在する場合のフォールバック
            if (!string.IsNullOrEmpty(fallbackBinDb))
            {
                return fallbackBinDb;
            }

            throw new FileNotFoundException(
                "SQLite DBファイルが見つかりません。\r\n" +
                "プロジェクト直下の Data フォルダに MoneyTrackData.db が存在するか確認してください。\r\n" +
                "探索開始ディレクトリ: " + baseDir
            );
        }

        /// <summary>
        /// 指定したパスが bin フォルダ配下かどうかを判定します。
        /// </summary>
        private static bool IsUnderBinFolder(string fullPath)
        {
            string normalized = fullPath.Replace('/', '\\').ToLower();
            return normalized.IndexOf("\\bin\\") >= 0;
        }
    }
}